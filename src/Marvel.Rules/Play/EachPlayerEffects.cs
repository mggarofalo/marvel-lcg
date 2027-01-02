using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Saveable orchestration for card text that resolves for each player.</summary>
public static class EachPlayerEffects
{
    /// <summary>Schedule frames from an opaque continuation template built by Cards.</summary>
    public static void Schedule(World world, PhaseStep template, int? onlyPlayer = null, bool inPlayerOrder = false)
    {
        ArgumentNullException.ThrowIfNull(world);
        var players = Players(world, Source(world, template))
            .Where(player => onlyPlayer is null || player == onlyPlayer).ToList();
        if (players.Count == 0) return;
        // rr:each-player.1 permits the first player to choose only when card
        // text does not specify an order; rr:in-player-order starts at first player.
        if (players.Count == 1 || inPlayerOrder)
        {
            ScheduleNext(world, template, players);
            return;
        }
        world.Agenda.Then(template with
        {
            Operation = template.Require<AbilityContinuationAgendaOperation>() with { Stage = AbilityContinuationStage.OrderPlayers },
            Round = world.Agenda.Current?.Round ?? 0,
            Number = 2,
            Seat = world.FirstPlayer,
            Plan = true,
        });
    }

    /// <summary>The players in the game this card's "each player" means, in player order.</summary>
    /// <remarks>
    /// Ruling 4799b99ecc0e5dea (<c>pack:mc11:rules-clarifications</c>): "'Each
    /// player' refers to each player in the same game area." <see cref="Places.EachPlayer"/>
    /// owns that partition; <see cref="World.PlayerOrder"/> supplies the order and
    /// leaves out eliminated players (<c>rr:player-elimination.6</c>). In an
    /// ordinary game every player shares the source's game area.
    /// </remarks>
    public static IReadOnlyList<int> Players(World world, Card source)
    {
        ArgumentNullException.ThrowIfNull(world);
        var reached = Places.EachPlayer(world, source);
        return [.. world.PlayerOrder.Where(reached.Contains)];
    }

    internal static Prompt Ordering(World world, PhaseStep step)
    {
        var source = Source(world, step);
        var identities = Players(world, source)
            .Select(seat => world.Seats[seat].IdentityCard.ObjectId)
            .ToList();

        return new Prompt(
            Player: world.FirstPlayer,
            Asking: Question.Order,
            When: TimingPriority.Untimed,
            Trigger: Steps.OrderEachPlayer,
            Label: $"order the players for {source.FaceId}",
            Cancellable: false,
            Affordances:
            [
                new Affordance(
                    source.ObjectId,
                    "Order",
                    source.ObjectId,
                    world.FirstPlayer,
                    "each player",
                    new TargetRequest(
                        identities,
                        identities.Count,
                        identities.Count,
                        Rule: "rr:each-player.1")),
            ]);
    }

    internal static void Ordered(World world, PhaseStep step, Decision input)
    {
        var source = Source(world, step);
        var candidates = Players(world, source)
            .ToDictionary(
                seat => world.Seats[seat].IdentityCard.ObjectId,
                seat => seat);
        var request = new TargetRequest(
            [.. candidates.Keys],
            candidates.Count,
            candidates.Count,
            Rule: "rr:each-player.1");

        if (input.IsDecline
            || input.Affordance != source.ObjectId
            || !request.Allows(input.Targets))
        {
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' needs an exact ordering of every player in the game");
        }

        var invocation = step.ExecutionOwner;
        if (invocation is not null) world.Agenda.Executions.Resume(invocation);
        ScheduleNext(world, step, input.Targets.Select(identity => candidates[identity]).ToList());
        if (invocation is not null) world.Agenda.Executions.Suspend(invocation);
    }

    internal static IReadOnlyList<GameEvent> Resolve(
        World world, ICardContinuationAbilities abilities, PhaseStep step)
    {
        var source = Source(world, step);
        var remaining = step.Require<AbilityContinuationAgendaOperation>().RemainingPlayers;
        if (Ignored(world, step.Seat) && remaining.Count > 0)
        {
            // `rr:player-elimination.6`: "Effects that refer to the players in the game ignore
            // eliminated players". A player can be eliminated after the first player chose the
            // order but before their frame, which then only hands on to the next player's.
            if (step.ExecutionOwner is { } invocation)
            {
                world.Agenda.Executions.Resume(invocation);
                ScheduleNext(world, step, remaining);
                world.Agenda.Executions.Suspend(invocation);
            }
            else ScheduleNext(world, step, remaining);
            return [];
        }

        // The last frame goes to the interpreter even for an eliminated player: it skips that
        // player's part and resolves what the ability says after the loop
        // (`rr:player-elimination.5`: "resolve the entire ability").
        return abilities.ResolveEachPlayer(world, step);
    }

    /// <summary>Whether an each-player effect passes over this seat.</summary>
    public static bool Ignored(World world, int seat)
    {
        ArgumentNullException.ThrowIfNull(world);
        return seat < 0 || seat >= world.Seats.Count || world.Seats[seat].Eliminated;
    }

    /// <summary>Schedule the frame of the first of these players; it carries the rest.</summary>
    /// <remarks>
    /// The caller is whoever ends a player's part: the interpreter when the part's text has
    /// finished, or <see cref="Resolve"/> when the seat was eliminated before its frame.
    /// </remarks>
    public static void ScheduleNext(World world, PhaseStep template, IReadOnlyList<int> players)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(players);
        world.Agenda.Then(template with
        {
            Operation = template.Require<AbilityContinuationAgendaOperation>() with
            { Stage = AbilityContinuationStage.ResolvePlayer, RemainingPlayers = [.. players.Skip(1)] },
            Round = world.Agenda.Current?.Round ?? 0,
            Number = 2,
            Seat = players[0],
            Plan = true,
        });
    }

    private static Card Source(World world, PhaseStep step) =>
        step.Subject >= 0 && step.Subject < world.Cards.Count
            ? world.Cards[step.Subject]
            : throw new RulesNotImplementedException(
                $"each-player frame has no card at object id {step.Subject}");
}
