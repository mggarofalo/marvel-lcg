using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Session;

namespace Marvel.Server.Tests.Ledger;

/// <summary>
/// The one fixed scenario the ledger conformance traces run in. Each seat
/// controls four supports whose scripted Actions realize every unit the
/// trace model can open. The scripts replace the cards' printed text: they
/// are test fixtures, not card behaviour.
/// </summary>
/// <remarks>
/// None costs anything or exhausts, so each stays available in any order and
/// any number of times. Only a draw exposes information, so a unit exposes
/// exactly when the trace says it does, wherever a reorder moves it.
/// </remarks>
internal sealed class LedgerScenarioFactory(IDurableGameFactory inner) : IDurableGameFactory
{
    private const string Trigger = """{"event":"WhenActionTriggered","timing":"Action","subject":"game"}""";
    private const string Quiet = """{"dealDamage":{"cards":"you","amount":1}}""";
    private const string Draw = """{"draw":{"player":"you","count":1}}""";
    private const string Ask = $$$"""{"choose":{"options":[{{{Quiet}}},{{{Draw}}}]}}""";

    /// <summary>The supports, keyed by what their unit does.</summary>
    public static readonly IReadOnlyDictionary<LedgerUnitKind, string> Codes = new Dictionary<LedgerUnitKind, string>
    {
        [new(Exposes: false, Complete: true)] = "01006",
        [new(Exposes: true, Complete: true)] = "01015",
        [new(Exposes: false, Complete: false)] = "01026",
        [new(Exposes: true, Complete: false)] = "01033",
    };

    private static readonly AbilityBook Book = AbilityCatalog.Parse($$"""
        {"cards":[
          {{Card("01006", Quiet)}},
          {{Card("01015", Draw)}},
          {{Card("01026", Ask)}},
          {{Card("01033", $$"""{"seq":[{{Draw}},{{Ask}}]}""")}}
        ]}
        """);

    /// <summary>The order the supports are created in, which fixes their object ids.</summary>
    private static readonly string[] CreationOrder = ["01006", "01015", "01026", "01033"];

    private readonly Dictionary<(int Seat, string Code), int> sources = [];

    public SessionCompatibility Compatibility => inner.Compatibility;

    /// <summary>The object id of a seat's support; the same in every replay.</summary>
    public int Source(int seat, LedgerUnitKind kind) => sources[(seat, Codes[kind])];

    public OpenedGame Create(GameSpecification specification)
    {
        OpenedGame opened = inner.Create(specification);
        World world = opened.Game.State;
        for (int seat = 0; seat < world.Seats.Count; seat++)
        {
            Area supports = world.AreaOf(DeckType.SupportsArea, PlayArea.Of(seat), cardOwner: seat);
            foreach (string code in CreationOrder)
                sources[(seat, code)] = world.CreateCard(code, supports).ObjectId;
        }

        return opened with { Game = Game.Begin(world, world.Facts, new AbilityRunner(Book)) };
    }

    private static string Card(string code, string effect) =>
        $$$"""{"card":"{{{code}}}","abilities":[{"trigger":{{{Trigger}}},"effect":{{{effect}}}}]}""";
}
