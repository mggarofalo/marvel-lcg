using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilitySelectionPhrase;
using static Marvel.Cards.Run.AbilityValuePhrase;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the records that move cards between areas, draw, deal, search and put cards into play.</summary>
/// <remarks>
/// A card from a hidden area is named by where it comes from; which card it
/// will be is never named. The wording is ours; a move's verb and destination
/// are <see cref="AbilityMoveDescription"/>'s, so every consumer names a move alike.
/// </remarks>
internal static class AbilityCardPhrases
{
    internal static string MoveCard(AbilityEffect.MoveCard move)
    {
        string phrase = AbilityMoveDescription.Instruction(move, Of(move.Cards));
        return char.ToLowerInvariant(phrase[0]) + phrase[1..];
    }

    internal static string CardAction(AbilityEffect.CardAction action) =>
        AbilityInstructionPhrases.Card(action.Instruction, Of(action.Selection));

    // The resolving player is told what to do, as printed text tells them.
    internal static string Draw(AbilityEffect.Draw draw) => (draw.Players is AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You }
        ? "draw" : $"{Players(draw.Players)} draws") + $" {Count(draw.Count, "card")}";

    internal static string DrawToHandSize(AbilityEffect.DrawToHandSize draw) => (draw.Player == AbilityPlayer.You
        ? "draw" : $"{Player(draw.Player)} draws") + $" up to {(draw.Printed ? "the printed" : "the")} hand size";

    internal static string Shuffle(AbilityEffect.Shuffle shuffle) => $"shuffle {Area(shuffle.Area)}";

    internal static string Search(AbilityEffect.Search search) =>
        $"search {string.Join(" then ", search.Areas.Select(Area))} for the card it names and reveal it";

    internal static string DealEncounterCard(AbilityEffect.DealEncounterCard deal) =>
        $"deal {Of(deal.Card)} to {Player(deal.Player)}";

    internal static string DealEncounterCards(AbilityEffect.DealEncounterCards deal) =>
        $"deal {Count(deal.Count, "facedown encounter card")} to {(deal.Players is AbilityPlayerSelection.AllPlayers ? "each player" : Players(deal.Players))}";

    internal static string EngageTopAsMinion(AbilityEffect.EngageTopAsMinion engage) =>
        $"{Players(engage.Players)} {Verb(engage.Players, "engage")} the top {Count(engage.Count, "card")} of {(engage.Players is AbilityPlayerSelection.AllPlayers ? "their" : Possessive(Single(engage.Players)))} deck as {engage.Profile} minions";

    internal static string DiscardTop(AbilityEffect.DiscardTop discard) =>
        $"discard the top {Count(discard.Count, "card")} of {Area(discard.From)}"
        + (discard.Players is { } players ? $" for {Players(players)}" : "");

    internal static string DiscardUntil(AbilityEffect.DiscardUntil discard) =>
        $"discard cards from {Area(discard.From)} until {AbilityConditionPhrase.Article(Kinded(discard.Kind, discard.Trait))}"
        + (discard.Set is { } set ? $" from the {Trait(set)} set" : "") + $" is discarded, then {Result(discard.Result)}";

    internal static string RecruitDiscarded(AbilityEffect.RecruitDiscarded recruit) =>
        $"put a discarded {(recruit.Trait is { } trait ? Trait(trait) + " " : "")}minion into play engaged with you";

    internal static string PutIntoPlay(AbilityEffect.PutIntoPlay put) => $"put {Of(put.Card)} into play {Destination(put.Where)}";

    internal static string ChooseTopForHand(AbilityEffect.ChooseTopForHand choose) =>
        $"look at the top {Count(choose.Count, "card")} of your deck, add 1 to your hand and "
        + (choose.RestToBottom ? "place the rest on the bottom of your deck in any order" : "discard the rest");

    internal static string InspectEncounterTop(AbilityEffect.InspectEncounterTop inspect) =>
        $"look at the top {Count(inspect.Count, "card")} of the encounter deck";

    internal static string InspectDiscardOrderEncounterTop(AbilityEffect.InspectDiscardOrderEncounterTop inspect) =>
        $"look at the top {Count(inspect.Count, "card")} of the encounter deck, discard 1 and return the rest in any order";

    internal static string ChooseCardsToHand(AbilityEffect.ChooseCardsToHand choose) =>
        $"choose up to {choose.Maximum} of {Of(choose.From)} and add them to your hand";

    internal static string ExhaustAnyNumber(AbilityEffect.ExhaustAnyNumber exhaust) =>
        $"exhaust any number of {Of(exhaust.From)}";

    internal static string ChooseDiscardToShuffle(AbilityEffect.ChooseDiscardToShuffle choose) =>
        $"choose {choose.Minimum} to {choose.Maximum} cards{(choose.DifferentTitles ? " with different titles" : "")} from your discard pile and shuffle them into your deck";

    internal static string DiscardResourceIcons(AbilityEffect.DiscardResourceIcons discard) =>
        $"discard cards from your hand with {Amount(discard.Count)} resource icons";

    internal static string DiscardHandCards(AbilityEffect.DiscardHandCards discard) =>
        $"discard {Count(discard.Count, "card")} from your hand";

    internal static string DiscardHandWithResource(AbilityEffect.DiscardHandWithResource discard) =>
        $"discard each card in your hand with a printed {AbilityBasicUseDescription.Resource(discard.Resource)} resource";

    internal static string DiscardHandOfKind(AbilityEffect.DiscardHandOfKind discard) =>
        $"discard each {Kind(discard.Kind)} in your hand";

    internal static string RecoverDiscardedByResource(AbilityEffect.RecoverDiscardedByResource recover) =>
        $"return the cards discarded this way with a printed {AbilityBasicUseDescription.Resource(recover.Resource)} resource to your hand";

    internal static string AttachCards(AbilityEffect.AttachCards attach) => $"attach {Of(attach.Cards)} to {Of(attach.Host)}";

    internal static string StoreBeneath(AbilityEffect.StoreBeneath store) =>
        $"place {(store.RandomCount is { } random ? $"{random} at random of " : "")}{Of(store.Cards)} {(store.FaceUp ? "faceup" : "facedown")} beneath {Of(store.Host)}";

    internal static string ReleaseBeneath(AbilityEffect.ReleaseBeneath release) =>
        (release.InvocationDeck ? "shuffle the cards beneath this card into their Invocation deck"
            : "return the cards beneath this card to their owners") + (release.RemoveHost ? ", then remove this card from the game" : "");

    internal static string InitializeAuxiliaryDeck(AbilityEffect.InitializeAuxiliaryDeck deck) =>
        $"shuffle {Of(deck.Cards)} into {Deck(new AbilityDeck.Auxiliary(deck.Deck))}";

    internal static string CreateGameArea(AbilityGameAreaEffect.CreateGameArea area) =>
        $"create {Possessive(area.Player)} own game area and place {Of(area.Scheme)} in it";

    internal static string DelayedDiscard(AbilityEffect.DelayedDiscard discard) =>
        $"discard {Of(discard.Card)} {Words(discard.Condition)}";

    private static AbilityPlayer Single(AbilityPlayerSelection players) => ((AbilityPlayerSelection.OnePlayer)players).Player;

    private static string Destination(AbilityPlayDestination where) => where switch
    {
        AbilityPlayDestination.PrintedDestination => "where it is printed to go",
        AbilityPlayDestination.EngagedWithYou => "engaged with you",
        AbilityPlayDestination.EngagedWithFirstPlayer => "engaged with the first player",
        AbilityPlayDestination.YourPlayArea => "under your control",
        AbilityPlayDestination.YourGameArea => "in your game area",
        _ => throw new InvalidOperationException($"play destination '{where}' has no phrase"),
    };

    private static string Result(AbilityDiscardUntilResult result) => result switch
    {
        AbilityDiscardUntilResult.Reveal => "reveal it",
        AbilityDiscardUntilResult.AddToHand => "add it to its owner's hand",
        AbilityDiscardUntilResult.PutIntoPlayFirstPlayer => "put it into play engaged with the first player",
        AbilityDiscardUntilResult.AttachToThis => "attach it to this card",
        AbilityDiscardUntilResult.PutIntoPlay => "put it into play",
        AbilityDiscardUntilResult.PutIntoPlayEngaged => "put it into play engaged with that player",
        _ => throw new InvalidOperationException($"discard result '{result}' has no phrase"),
    };
}
