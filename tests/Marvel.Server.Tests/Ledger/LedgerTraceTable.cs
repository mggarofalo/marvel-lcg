using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Session;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// One public <see cref="EngineHost"/> on a <see cref="MemorySessionStore"/>,
/// playing <see cref="LedgerScenarioFactory"/> with two seats, that turns
/// each trace request into an engine request and reads the save back in the
/// trace model's terms.
/// </summary>
/// <remarks>
/// The mapping is our choice. Model seat s is engine seat s - 1. The setup
/// leaves one mulligan unit per seat, neither exposing, so model unit u is
/// save unit u + 1 (counting from 0), a model cursor c is c + 2, and a model
/// frontier f is f + 2 when a unit has exposed and 0 before.
/// </remarks>
internal sealed class LedgerTraceTable
{
    private const string GameId = "ledger-trace";
    private const int SetupUnits = 2;
    private readonly MemorySessionStore store = new();
    private readonly LedgerScenarioFactory factory;
    private readonly EngineHost host;
    private readonly string[] capabilities;
    private readonly long setupRevision;
    private int requests;

    public LedgerTraceTable(IDurableGameFactory core)
    {
        factory = new LedgerScenarioFactory(core);
        host = new EngineHost(factory, visibility: new RestrictedVisibilityPolicy(0), store: store);
        var specification = new GameSpecification("rhino", ["captain_marvel", "spider_man"], [], Seed: 7);
        EngineResponse opened = Accepted(host.Exchange(EngineRequest.OpenGame("open", GameId, specification)));
        EngineResponse attached = Accepted(host.Exchange(
            EngineRequest.AttachGame("attach", GameId, Assert.Single(opened.Invitations!).Invitation)));
        capabilities = [Assert.IsType<string>(opened.Capability), Assert.IsType<string>(attached.Capability)];
        for (int seat = 0; seat < capabilities.Length; seat++)
        {
            EngineResponse menu = Sync(seat);
            Decision keep = new(Assert.Single(Assert.IsType<Prompt>(menu.Prompt).Affordances).Id, []);
            Accepted(host.Exchange(EngineRequest.ResolveGame($"mulligan-{seat}", GameId, capabilities[seat], keep, menu.Revision)));
        }

        SessionSave setup = Save();
        Assert.Equal(SetupUnits, setup.Cursor);
        Assert.Equal(SetupUnits, setup.Units.Count);
        Assert.Equal(0, setup.EditFrontier);
        setupRevision = setup.Revision;
    }

    /// <summary>Sends one trace request and observes the save after it.</summary>
    public LedgerObservation Send(LedgerTraceStep step)
    {
        long revision = Save().Revision;
        long expected = step.Fresh ? revision : revision - 1;
        int seat = step.Seat - 1;
        string id = $"request-{++requests}";
        EngineRequest request = step.Op switch
        {
            "resolve" => EngineRequest.ResolveGame(id, GameId, capabilities[seat], Decide(step, seat), expected),
            "undo" => EngineRequest.UndoGame(id, GameId, capabilities[seat], Required(step.Cursor) + SetupUnits, expected),
            "redo" => EngineRequest.RedoGame(id, GameId, capabilities[seat], Required(step.Cursor) + SetupUnits, expected),
            "reorder" => EngineRequest.ReorderGame(id, GameId, capabilities[seat],
                [.. Required(step.Order).Select(unit => unit + SetupUnits - 1)], expected),
            _ => throw new InvalidDataException($"the trace names an unknown operation '{step.Op}'"),
        };
        return Observe(step.Op, host.Exchange(request).Error?.Code);
    }

    /// <summary>
    /// The decision a resolve names: an affordance the prompt does not offer,
    /// the dependent choice that exposes or not, or the Action that opens the
    /// unit the trace describes.
    /// </summary>
    private Decision Decide(LedgerTraceStep step, int seat)
    {
        const int Unoffered = int.MaxValue;
        if (!step.Fresh || step.Offered == false) return new Decision(Unoffered, []);
        bool exposes = Required(step.Exposes);
        Prompt prompt = Assert.IsType<Prompt>(Sync(seat).Prompt);
        Affordance chosen = Save().Units[^1].Status == JournalUnitStatus.Open
            ? Assert.Single(prompt.Affordances, option => option.Label == (exposes ? "draw" : "dealDamage"))
            : Assert.Single(prompt.Affordances, option =>
                option.AnchorId == factory.Source(seat, new LedgerUnitKind(exposes, Required(step.Complete))));
        return new Decision(chosen.Id, []);
    }

    private LedgerObservation Observe(string op, string? code)
    {
        SessionSave save = Save();
        return new LedgerObservation(
            Outcome(op, code),
            save.Revision - setupRevision,
            save.Cursor - SetupUnits,
            Frontier(save.EditFrontier),
            [.. save.Units.Skip(SetupUnits).Select(unit =>
                unit.Status == JournalUnitStatus.Open ? "open" : "complete")]);
    }

    /// <summary>
    /// The model's frontier. A setup unit never exposes, so a frontier inside
    /// the setup has no model value and reads as negative.
    /// </summary>
    private static int Frontier(int frontier) => frontier switch
    {
        0 => 0,
        <= SetupUnits => -frontier,
        _ => frontier - SetupUnits,
    };

    /// <summary>
    /// The model's outcome for an engine error code. The model calls every
    /// wrong revision stale_history and every refusal from the game failed;
    /// a resolve names those stale_decision and invalid_decision.
    /// </summary>
    private static string Outcome(string op, string? code) => (op, code) switch
    {
        (_, null) => "ok",
        ("resolve", "stale_decision") => "stale_history",
        ("resolve", "invalid_decision") => "failed",
        _ => code,
    };

    private EngineResponse Sync(int seat) =>
        Accepted(host.Exchange(EngineRequest.SyncGame($"sync-{++requests}", GameId, capabilities[seat])));

    private SessionSave Save() => Assert.Single(store.Load()).Save;

    private static EngineResponse Accepted(EngineResponse response)
    {
        Assert.Null(response.Error);
        return response;
    }

    private static T Required<T>(T? value) where T : class =>
        value ?? throw new InvalidDataException("the trace step lacks a field its operation needs");

    private static T Required<T>(T? value) where T : struct =>
        value ?? throw new InvalidDataException("the trace step lacks a field its operation needs");
}
