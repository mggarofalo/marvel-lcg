using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>One place a support or an upgrade put into play can enter: who controls it, and the card it attaches to.</summary>
/// <param name="Controller">The player whose play area the card enters.</param>
/// <param name="Host">The card an upgrade attaches to; none for a support.</param>
/// <param name="Names">The card a prompt shows for this place: the host, or the controller's identity.</param>
internal sealed record PlayerCardPlacement(int Controller, int? Host, int Names)
{
    /// <summary>Every place the card can enter when the named player puts it into play.</summary>
    /// <remarks>
    /// <para>
    /// rr:play-put-into-play.5: "Unless otherwise stated by the 'put into play' effect, cards that
    /// are put into play must do so in a play area or state that matches the rules of playing the
    /// card." The rules of playing the card are its row's placement: the identities a "Play under
    /// any player's control" card names, or the cards an "attach to" upgrade names
    /// (rr:attach-to). ruling:bd57adbe1f58a44a: "you'd put the card found by Build Support into
    /// play in a play area/state matching the rules of the card, which in the case of Boot Camp
    /// can include under the control of another player." ruling:511f6990df80c9ef answers the
    /// same question the other way ("places Team Training under its owner's control") and is the
    /// one not followed: the owner chose between the two.
    /// </para>
    /// <para>
    /// A card that prints no placement enters under its owner's control
    /// (rr:ownership-and-control.2: "Cards enter play under their owner's control"), an upgrade
    /// on that player's identity (rr:upgrade.2: "Most upgrade cards enter play near a player's
    /// identity card"). That an effect naming a player states otherwise, and so fixes the
    /// controller, is ours.
    /// </para>
    /// <para>
    /// rr:max-maximum.3: "'Max 1 per player' ... restricts the number of copies of that card
    /// that each player may control in play at a given time", and .4 restricts the copies "that
    /// can be attached to each indicated game element". Neither is a restriction on playing, so
    /// neither is bypassed. rr:unique-icon.4.1: a matching player card "cannot be played or put
    /// into play".
    /// </para>
    /// </remarks>
    internal static IReadOnlyList<PlayerCardPlacement> Candidates(World world, Card card, int entrySeat, int? stated)
    {
        var facts = world.Facts;
        bool upgrade = EffectiveCards.Kind(card, facts) == CardKind.Upgrade;
        int unstated = stated ?? card.Owner;
        IEnumerable<PlayerCardPlacement> places = world.CardPlayAbilities.AttachmentTargets(world, card, entrySeat) is { } printed
            ? printed.Select(target => Printed(world, target, upgrade, unstated)).OfType<PlayerCardPlacement>()
                .Where(place => stated is null || place.Controller == stated)
            : [Unprinted(world, upgrade, unstated)];
        return [.. places.Where(place => WithinMaximum(world, card, place)
            && !Uniqueness.IsBlocked(world, facts, card, PlayArea.Of(place.Controller))).Distinct()];
    }

    private static PlayerCardPlacement Unprinted(World world, bool upgrade, int controller)
    {
        int identity = world.Seats[controller].IdentityCard.ObjectId;
        return new(controller, upgrade ? identity : null, identity);
    }

    // rr:ownership-and-control.2.1: the player who controls the card an upgrade is attached to
    // controls the upgrade. A support's placement names an identity only to name its player.
    private static PlayerCardPlacement? Printed(World world, int target, bool upgrade, int unstated)
    {
        var area = world.Cards[target].Area.PlayArea;
        if (!upgrade && !area.IsPlayers) return null;
        return new(area.IsPlayers ? area.Player : unstated, upgrade ? target : null, target);
    }

    private static bool WithinMaximum(World world, Card card, PlayerCardPlacement place)
    {
        var facts = world.Facts;
        long maximum = facts.PrintedValue(card.FaceId, "MaxPerUnit", world.Players);
        if (maximum <= 0) return true;
        // A maximum that names no unit is per player, as CardPlayLegality reads it.
        bool perPlayer = string.Equals(facts.Attributes(card.FaceId).GetValueOrDefault("MaxPerUnitKind", "player"),
            "player", StringComparison.Ordinal);
        if (perPlayer) return CardPlayLegality.CountControlled(world, facts, card, place.Controller) < maximum;
        return place.Host is not { } host || CardPlayLegality.CountAttached(world, facts, card, host) < maximum;
    }

    /// <summary>The area the card lies in once it has entered this place.</summary>
    internal Area Into(World world, Card card) => Host is { } host
        ? world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(Controller), host, cardOwner: card.Owner)
        : world.AreaOf(DeckType.SupportsArea, PlayArea.Of(Controller), cardOwner: card.Owner);
}
