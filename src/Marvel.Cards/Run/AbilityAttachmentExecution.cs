using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityCardActionTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>Attaches cards: to the one card an ability names, or each where its own row's <c>attachTo</c> says.</summary>
/// <remarks>
/// <para>
/// rr:attach-to.3.1: "If an ability attaches a card to a specific game element, ignore the
/// attached card's 'attach to' instruction, if any." With no card named, each card resolves its
/// own phrase for the resolving player, as rr:permanent.5 has a permanent attachment do; an
/// encounter card's ability with no resolving player resolves it for the first player
/// (rr:first-player.2). rr:attach-to.3: a card whose check does not pass "is not able to be
/// attached, so it remains in its prior state or game area."
/// </para>
/// <para>
/// A card in play moves to its new host without leaving play. A card out of play enters play
/// attached through the entry procedure and is not revealed (rr:when-revealed-abilities.2).
/// </para>
/// </remarks>
internal static class AbilityAttachmentExecution
{
    internal static TargetLegality Target(AbilityEffect.Attach effect, AbilityAdmissionScope context) =>
        CardsLegality(Pairs(effect, Reading.Of(context), raise: false).Select(pair => pair.Card));

    /// <summary>Whether at least one of the cards selected can be attached.</summary>
    internal static bool AttachesAny(AbilityEffect.Attach effect, AbilityAdmissionScope context) =>
        Pairs(effect, Reading.Of(context), raise: false).Count > 0;

    internal static AbilityDeckAndRevealResult Run(AbilityEffect.Attach effect, AbilityDeckAndRevealContext context)
    {
        var selection = new AbilitySelectorEvaluation(context.Expressions.Bindings);
        var reading = new Reading(context.World, context.Program, context.Player, selection.Find, selection.Every);
        var pairs = Pairs(effect, reading, raise: true);
        foreach (var observation in selection.Result(pairs).Information) context.World.RecordInformation(observation);
        foreach (var (card, host) in pairs)
        {
            // An attachment already in play moves onto its host without leaving play.
            if (DeckTypes.IsInPlay(card.Area.Type))
            {
                AttachmentTransfer.Move(context.World, card, host, context.Expressions.Source.FaceId, context.Events);
                continue;
            }
            Reveal.Resolve(context.World, context.World.Facts, card, effect.To is null ? reading.Seat : context.World.FirstPlayer,
                context.Events, placement: new CardEntryPlacement(host.ObjectId, Verb: "Attach"));
        }
        return AbilityDeckAndRevealResult.Handled;
    }

    // What one reading of the board answers: the card a reference names and the cards a selection keeps.
    private sealed record Reading(
        World World, AbilityProgram Program, int Player,
        Func<AbilityCardSelection, Card?> Find, Func<AbilityCardSelection, IReadOnlyList<Card>> Every)
    {
        // The player a card's own phrase is resolved for.
        internal int Seat => Player >= 0 ? Player : World.FirstPlayer;

        internal static Reading Of(AbilityAdmissionScope context) => new(
            context.World, context.Context.Program, context.Context.Query.Player,
            selection => AbilityInitiationPrimitives.Find(selection, context),
            selection => AbilityInitiationPrimitives.Every(selection, context));
    }

    // Each card that can be attached, with the card it is attached to. What cannot be decided
    // raises when the effect resolves and is passed by when admission asks.
    private static List<(Card Card, Card Host)> Pairs(AbilityEffect.Attach effect, Reading reading, bool raise)
    {
        var named = effect.To is { } to ? reading.Find(to) : null;
        if (effect.To is not null && (named is null || !DeckTypes.IsInPlay(named.Area.Type))) return [];
        var pairs = new List<(Card, Card)>();
        foreach (var card in reading.Every(effect.Cards))
        {
            if (!Attaches(card, reading.World, raise)) continue;
            if ((named ?? Printed(card, reading, raise)) is { } host && Eligible(card, host, reading.World)) pairs.Add((card, host));
        }
        return pairs;
    }

    // rr:upgrade.3 lets an upgrade be attached; the engine has no path that attaches one by an effect.
    private static bool Attaches(Card card, World world, bool raise)
    {
        var kind = EffectiveCards.Kind(card, world.Facts);
        if (raise && kind == CardKind.Upgrade)
            throw new RulesNotImplementedException($"attaching the upgrade '{card.FaceId}' by an effect is not implemented (rr:upgrade.3)");
        return kind == CardKind.Attachment;
    }

    // The one card the attachment's own phrase allows. rr:first-player.1 gives a choice among
    // several to the first player, which only a reveal asks.
    private static Card? Printed(Card card, Reading reading, bool raise)
    {
        var targets = AbilityProgramQueries.AttachmentTargets(reading.World, reading.Program, card, reading.Seat);
        if (targets is null)
            return raise ? throw new RulesNotImplementedException(
                $"'{card.FaceId}' is attached where its text says, and its row has no 'attachTo'") : null;
        if (raise && targets.Count > 1)
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' can attach to {targets.Count} equally eligible cards. rr:first-player.1 gives that choice "
                + "to the first player, and attaching by an effect has no target prompt yet");
        return targets.Count == 0 ? null : reading.World.Cards[targets[0]];
    }

    private static bool Eligible(Card card, Card host, World world) => card != host
        && card.Area.Host != host.ObjectId && AttachmentTransfer.CanUnattach(world, card);
}
