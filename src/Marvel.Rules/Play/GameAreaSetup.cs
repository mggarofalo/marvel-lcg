using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Creates a player's own game area and puts a villain into it.</summary>
/// <remarks>
/// <c>pack:mc11:areas</c>: a stage tells its player to "create your own game area
/// and place this scheme in it. To do this, place your stage 3A on the table
/// directly in front of your play area. Then, resolve the rest of your stage 3A's
/// 'When Revealed' effect by adding the specified version of Kang (II) to your
/// game area". Game areas are flat: the rules give no game area inside another.
/// </remarks>
public static class GameAreaSetup
{
    /// <summary>Moves the player's play area into a new game area and places the scheme in front of it.</summary>
    /// <remarks>
    /// The scheme is the one card the rule names, so a scheme in play, or a card
    /// that is not a main scheme, raises rather than guesses where it would go.
    /// The verb "Place" on the move event is ours.
    /// </remarks>
    public static void Create(World world, int player, Card scheme, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(scheme);
        if (EffectiveCards.Kind(scheme, world.Facts) != CardKind.MainScheme || DeckTypes.IsInPlay(scheme.Area.Type))
            throw new RulesNotImplementedException(
                $"creating a game area places a main scheme that is out of play, not '{scheme.FaceId}' in {scheme.Area.Type}");
        world.Join(PlayArea.Of(player), world.CreateGameArea(), trigger, events);
        Place(scheme, world.AreaOf(DeckType.MainSchemesArea, PlayArea.Of(player)), trigger, "Place", events);
    }

    /// <summary>Puts an out-of-play villain into play in the player's game area.</summary>
    /// <remarks>
    /// The villain goes to the villain area of the player's own play area, which
    /// is in their game area (<c>pack:mc11:areas</c>: "adding the specified version
    /// of Kang (II) to your game area"), and then enters play (<c>rr:enters-play</c>).
    /// Only a villain has that one place; another kind raises.
    /// </remarks>
    public static void AddVillain(World world, int player, Card villain, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(villain);
        if (!CardKinds.IsVillain(EffectiveCards.Kind(villain, world.Facts)) || DeckTypes.IsInPlay(villain.Area.Type))
            throw new RulesNotImplementedException(
                $"only an out-of-play villain is added to a game area, not '{villain.FaceId}' in {villain.Area.Type}");
        Place(villain, world.AreaOf(DeckType.VillainArea, PlayArea.Of(player)), trigger, "Put_Into_Play", events);
        Reveal.EnterPlay(world, world.Facts, villain, events);
    }

    private static void Place(Card card, Area into, string trigger, string verb, List<GameEvent> events)
    {
        var from = card.Area;
        World.MoveToTop(card, into);
        card.TurnFaceUp();
        events.Add(new CardsMoved(Places.Reference(from), Places.Reference(into),
            [new Landing(card.ObjectId, into.Cards.Count - 1)]) { Trigger = trigger, Verb = verb });
    }
}
