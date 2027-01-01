using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards a printed title refers to, for the card whose ability names it.</summary>
/// <remarks>
/// <para>
/// rr:referential-ability: "If an ability refers to a title shared by multiple cards in the game,
/// that ability refers only to the card(s) that match the criteria highest in this list": the card
/// the ability is printed on, then "cards associated with the same identity", then player cards
/// for a player card's ability and encounter cards for an encounter card's. A title one card
/// holds needs no list. This is the one place the list is applied.
/// </para>
/// <para>
/// A card holds every title printed on it (rr:identity.2: an identity's two faces are one card),
/// so a higher criterion still decides when the face showing is another: the reference then names
/// no card and does not fall to a lower criterion. The set-name normalization is the engine's
/// mapping from the vendored dataset to "associated with the same identity".
/// </para>
/// <para>
/// The <c>title</c> criterion of a selection that reads play is such a reference. The cards
/// referred to are worked out once, before any candidate, from every card in play holding the
/// title; the filter's other criteria then apply to them. The first criterion applies to a source
/// in play, since only a card in play is a candidate. A selection outside play, a trigger role
/// and a test of one card compare the title alone: those choices are ours.
/// </para>
/// </remarks>
internal static class AbilityTitleReferences
{
    /// <summary>The cards the <c>titled</c> reference names: its source where that holds the title, else those in play the list gives that show it.</summary>
    internal static List<Card> Titled(string title, AbilityQueryContext cast)
    {
        var facts = cast.World.Facts;
        // A self-reference continues to name its source after a cost moves
        // that card out of play; rr:initiating-abilities.3 lets it finish.
        if (Prints(cast.Source, title, facts)) return [cast.Source];
        var holders = InPlay(cast.World).Where(card => !EffectiveCards.HasProfile(card) && Prints(card, title, facts)).ToList();
        return [.. Highest(holders, cast.Source, facts).Where(card => card.FaceUp
            && string.Equals(facts.Title(card.FaceId), title, StringComparison.Ordinal))];
    }

    /// <summary>The test the filter's title makes of a card on the live board.</summary>
    internal static Func<Card, bool> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        Test(filter, context.Source, context.World, InPlay(context.World));

    /// <summary>The test on a projected board: the cards in play are the board's less what left, with what entered.</summary>
    internal static Func<Card, bool> Projected(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context) =>
        Test(filter, context.Source, context.World, InPlay(context.World)
            .Concat(state.Entered.Select(id => context.World.Cards[id]))
            .Where(card => !state.Departed.Contains(card.ObjectId)).DistinctBy(card => card.ObjectId));

    /// <summary>The test on a board whose cards in play the caller names, as a trace does.</summary>
    internal static Func<Card, bool> Among(AbilityCardFilter filter, Card source, World world, IEnumerable<Card> inPlay) =>
        Test(filter, source, world, inPlay);

    private static Func<Card, bool> Test(AbilityCardFilter filter, Card source, World world, IEnumerable<Card> inPlay)
    {
        // Only the readings of play ask: a selection outside play never reaches here.
        if (filter.Title is not { } title) return static _ => true;
        var holders = inPlay.Where(card => Holds(card, title, world.Facts)).ToList();
        // A card given a profile holds that profile's title and hides its own set, so no rule
        // says which criterion of the list it meets.
        if (holders.Count > 1 && holders.Any(EffectiveCards.HasProfile))
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' refers to the title '{title}', which a card with a profile shares with another card in play");
        var referred = Highest(holders, source, world.Facts).Select(card => card.ObjectId).ToHashSet();
        return card => referred.Contains(card.ObjectId);
    }

    // The holders the highest criterion of rr:referential-ability keeps.
    private static List<Card> Highest(List<Card> holders, Card source, ICardFacts facts)
    {
        if (holders.Count <= 1) return holders;
        if (holders.Contains(source)) return [source];
        string associated = IdentityAssociation(facts.EncounterSet(source.FaceId));
        if (associated.Length > 0)
        {
            var sameIdentity = holders.Where(card => string.Equals(
                IdentityAssociation(facts.EncounterSet(card.FaceId)), associated, StringComparison.Ordinal)).ToList();
            if (sameIdentity.Count > 0) return sameIdentity;
        }

        bool playerCard = CardControl.IsPlayerCard(facts, source);
        return [.. holders.Where(card => CardControl.IsPlayerCard(facts, card) == playerCard)];
    }

    private static IEnumerable<Card> InPlay(World world) =>
        world.Areas.Where(area => DeckTypes.IsInPlay(area.Type)).SelectMany(area => area.Cards);

    private static bool Holds(Card card, string title, ICardFacts facts) => card.InstanceState.Profile is { } profile
        ? string.Equals(profile.Title, title, StringComparison.Ordinal) : Prints(card, title, facts);

    private static bool Prints(Card card, string title, ICardFacts facts) =>
        card.Faces.Any(face => string.Equals(facts.Title(face), title, StringComparison.Ordinal));

    private static string IdentityAssociation(string set)
    {
        string[] suffixes =
        [
            "_nemesis",
            "_sense_deck",
            "_invocation_deck",
            "_gift_deck",
            "_labor_deck",
            "_weather_deck",
        ];
        foreach (string suffix in suffixes)
        {
            if (set.EndsWith(suffix, StringComparison.Ordinal))
            {
                return set[..^suffix.Length];
            }
        }
        return set;
    }
}
