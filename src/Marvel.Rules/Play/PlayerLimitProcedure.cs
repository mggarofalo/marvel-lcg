using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>A read-only projection of a forced would-be-defeated interrupt.</summary>

internal static class PlayerLimitProcedure
{
    internal static Prompt? ChooseAlly(World world, ICardFacts facts, int player)
    {
        var allies = ControlledAllies(world, player);
        long limit = StateFields.Modified(
            world, world.Seats[player].IdentityCard, "ally_limit", facts, world.Players);
        if (CountedAllies(world, player).Count <= limit)
        {
            // rr:ally-limit requires a discard only while the live count exceeds
            // the limit. A queued plan may become obsolete before it applies;
            // returning no prompt lets the agenda complete this frame normally.
            return null;
        }

        return new Prompt(
            player,
            Question.Element,
            TimingPriority.Untimed,
            Steps.ChooseAllyForLimit,
            $"{world.Seats[player].Name} chooses an ally to discard",
            false,
            [.. allies.Select(ally => new Affordance(
                ally.ObjectId,
                "Discard",
                ally.ObjectId,
                player,
                facts.Title(ally.FaceId)))]);
    }

    internal static void DiscardAlly(
        World world, ICardFacts facts, int player, Decision input, List<GameEvent> events)
    {
        var ally = ControlledAllies(world, player)
            .FirstOrDefault(card => card.ObjectId == input.Affordance)
            ?? throw new RulesNotImplementedException(
                $"card {input.Affordance} was not offered for the ally limit");
        var again = new PhaseStep(
            new PlayerLimitOperation(PlayerLimitKind.ChooseAllyForLimit),
            world.Agenda.Current?.Round ?? 0,
            0,
            Seat: player,
            Plan: true
        );
        // A discard that waits for its window is followed by the same question,
        // which asks nothing once the count is within the limit.
        if (CardDiscarding.DiscardOrWait(world, ally, Steps.ChooseAllyForLimit, events, again)) return;

        long limit = StateFields.Modified(
            world, world.Seats[player].IdentityCard, "ally_limit", facts, world.Players);
        if (CountedAllies(world, player).Count > limit)
        {
            world.Agenda.Then(again);
        }
    }

    internal static List<Card> CountedAllies(World world, int player)
    {
        var effects = world.Effects.Active();
        return [.. ControlledAllies(world, player).Where(card => !effects.Any(effect =>
            effect.Kind == AllyLimitExclusion.Modifier && effect.AppliesTo(world, card)))];
    }

    private static List<Card> ControlledAllies(World world, int player) =>
    [
        .. world.Areas
            .Where(area => area.Type == DeckType.AlliesArea
                && area.PlayArea == PlayArea.Of(player))
            .SelectMany(area => area.Cards)
            .OrderBy(card => card.ObjectId),
    ];

    internal static Prompt? ChooseRestricted(World world, ICardFacts facts, int player)
    {
        var restricted = RestrictedCards(world, facts, player);
        if (restricted.Count <= StateFieldCatalog.RestrictedLimit)
        {
            // As for the ally limit: a queued question may be obsolete by the time
            // it applies, when an interrupt to the waiting discard took another
            // Restricted card out of play. No prompt completes the frame.
            return null;
        }

        return new Prompt(
            player,
            Question.Element,
            TimingPriority.Untimed,
            Steps.ChooseRestrictedCard,
            $"{world.Seats[player].Name} chooses a restricted card to discard",
            false,
            [.. restricted.Select(card => new Affordance(
                card.ObjectId,
                "Discard",
                card.ObjectId,
                player,
                facts.Title(card.FaceId)))]);
    }

    internal static void DiscardRestricted(
        World world, ICardFacts facts, PhaseStep step, Decision input,
        List<GameEvent> events)
    {
        var offered = step.Require<PlayerLimitOperation>().Candidates ?? [];
        var card = RestrictedCards(world, facts, step.Seat)
            .FirstOrDefault(candidate => candidate.ObjectId == input.Affordance
                && offered.Contains(candidate.ObjectId))
            ?? throw new RulesNotImplementedException(
                $"card {input.Affordance} was not offered for the restricted-card limit");

        // The chosen card leaves play whether it is discarded or an interrupt to
        // its discard moves it, so what remains is known before a waiting discard.
        var remaining = RestrictedCards(world, facts, step.Seat).Where(candidate => candidate != card).ToList();
        PhaseStep? again = remaining.Count > StateFieldCatalog.RestrictedLimit
            ? step with
            {
                Operation = step.Require<PlayerLimitOperation>() with
                {
                    Candidates = [.. remaining.Select(candidate => candidate.ObjectId)]
                },
                OccurrenceId = null,
                Plan = true,
            }
            : null;
        if (CardDiscarding.DiscardOrWait(world, card, Steps.ChooseRestrictedCard, events, again)) return;

        remaining = RestrictedCards(world, facts, step.Seat);
        if (remaining.Count > StateFieldCatalog.RestrictedLimit)
        {
            DefeatProcedure.ScheduleProcedureChoice(world, step with
            {
                Operation = step.Require<PlayerLimitOperation>() with
                {
                    Candidates = [.. remaining.Select(candidate => candidate.ObjectId)]
                },
                OccurrenceId = null
            });
        }
    }

    private static List<Card> RestrictedCards(World world, ICardFacts facts, int player) =>
    [
        .. world.Areas
            .Where(area => DeckTypes.IsInPlay(area.Type))
            .SelectMany(area => area.Cards)
            .Where(card => CardControl.ControllerOf(world, card) == player
                && StateFields.Modified(
                    world, card, "restricted", facts, world.Players) > 0)
            .OrderBy(card => card.ObjectId),
    ];

}
