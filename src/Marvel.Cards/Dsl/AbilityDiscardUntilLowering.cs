using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>discardUntil</c>: the deck, the criteria <c>for</c> the card that ends the discard, and what is then done with it.</summary>
/// <remarks>
/// rr:encounter-deck.2 and rr:player-deck.3 name the procedure: discard "until a card with
/// specific criteria is discarded". <c>for</c> is the general selector's filter, so a criterion
/// means here what it means in a selection or a search, a relation to referenced cards included.
/// The spelling is ours.
/// </remarks>
internal static class AbilityDiscardUntilLowering
{
    internal static AbilityEffect.DiscardUntil Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "for", "then", "player", "revealStatus");
        var deck = Required(fields, "from", location);
        var from = SearchArea(deck, location.Child("from"));
        if (from is not (AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck))
            throw location.Error("discardUntil requires an encounter or player deck");
        if (from == AbilitySearchArea.YourDeck && fields.ContainsKey("revealStatus"))
            throw location.Child("revealStatus").Error("revealStatus requires an encounter-deck reveal");
        var criteria = Criteria(deck, location.Child("from"), Required(fields, "for", location), location.Child("for"));
        var result = from == AbilitySearchArea.YourDeck ? PlayerResult(fields, location) : EncounterResult(fields, criteria, location);
        return new(criteria, result)
        {
            From = from,
            Player = fields.TryGetValue("player", out var player) ? Player(player, location.Child("player")) : AbilityPlayer.You,
            RevealStatus = RevealStatus(fields, location, result),
        };
    }

    // "Until a card with specific criteria is discarded": a discard with no criterion would end
    // at the first card, which is discardTop. The references are read once, before the first
    // discard, and the discard fills a discard pile card by card, so a reference that reads a
    // discard pile would mean a different set of cards at each card. No printed text compares
    // with one, so it is refused; both refusals are ours.
    private static AbilityCardFilter Criteria(
        AbilityValue deck, AbilityLocation deckLocation, AbilityValue value, AbilityLocation location)
    {
        var criteria = AbilityCardFilterLowering.Discarded(deck, deckLocation, value, location);
        if ((criteria with { Areas = [] }).KeepsEveryCard)
            throw location.Error("expected at least one criterion of the card that ends the discard");
        return criteria.Relations.Any(relation => relation.Reference is AbilityCardSelection.Filtered { Filter.Areas: var read }
                && read.Any(area => area is AbilitySearchArea.YourDiscardPile or AbilitySearchArea.EncounterDiscardPile))
            ? throw location.Error("a discardUntil compares with cards in play or beneath a card; the discard itself changes a discard pile")
            : criteria;
    }

    private static AbilityDiscardUntilResult EncounterResult(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityCardFilter criteria, AbilityLocation location)
    {
        var result = Text(Required(fields, "then", location), location.Child("then")) switch
        {
            "reveal" => AbilityDiscardUntilResult.Reveal,
            "putIntoPlayFirstPlayer" => AbilityDiscardUntilResult.PutIntoPlayFirstPlayer,
            "attachToThis" => AbilityDiscardUntilResult.AttachToThis,
            "putIntoPlay" => AbilityDiscardUntilResult.PutIntoPlay,
            "putIntoPlayEngaged" when fields.ContainsKey("player") => AbilityDiscardUntilResult.PutIntoPlayEngaged,
            "putIntoPlayEngaged" => throw location.Error("putIntoPlayEngaged requires the engaged 'player'"),
            var name => throw location.Child("then").Error($"'{name}' is not a supported discard-until result"),
        };
        // rr:engage: "When a minion enters play in a player's play area, it engages
        // that player." Only a minion engages, so any other kind is refused.
        if (result == AbilityDiscardUntilResult.PutIntoPlayEngaged && criteria.Kinds is not [CardKind.Minion])
            throw location.Child("for").Error("putIntoPlayEngaged requires kind 'minion'");
        // A card that enters play or is attached is placed by its kind; only a reveal takes a
        // card of any kind. Requiring the kind for the others is ours.
        if (result != AbilityDiscardUntilResult.Reveal && criteria.Kinds.IsEmpty)
            throw location.Child("for").Error("only a reveal takes a card of any kind; expected a kind");
        return result;
    }

    // A player-deck match goes to the hand of the player who revealed it.
    private static AbilityDiscardUntilResult PlayerResult(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        FixedWord(Required(fields, "then", location), location.Child("then"), "yourHand");
        return AbilityDiscardUntilResult.AddToHand;
    }

    // Engine spelling: "revealStatus" names the status a revealing sentence gives its match.
    private static string? RevealStatus(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location, AbilityDiscardUntilResult result)
    {
        if (!fields.TryGetValue("revealStatus", out var value)) return null;
        if (result != AbilityDiscardUntilResult.Reveal)
            throw location.Child("revealStatus").Error("revealStatus requires reveal");
        string status = Text(value, location.Child("revealStatus"));
        return status is Statuses.Tough or Statuses.Stunned or Statuses.Confused ? status
            : throw location.Child("revealStatus").Error($"'{status}' is not a status");
    }
}
