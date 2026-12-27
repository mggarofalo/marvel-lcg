using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>attachedTo</c> criterion of <c>select</c>: the cards attached to a bound card.</summary>
public sealed class AttachedToCriterionTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static AbilityCardSelection.Filtered AttachedTo(AbilityCardBinding host, params CardKind[] kinds) =>
        new(new AbilityCardFilter([.. kinds]) { AttachedTo = new AbilityCardSelection.Bound(host) });

    [Fact]
    [Rule("rr:attach-to.1")]
    [Rule("rr:in-play-and-out-of-play.10")]
    public void TheBoardKeepsOnlyCardsInPlayAttachedToTheNamedCard()
    {
        // rr:attach-to.1: "Once a card is attached, it remains in play". The criterion keeps the
        // cards in play whose host is the named card: not a card on another host, not a card stored
        // beneath it (rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are
        // out of play"), and not the boost card an enemy holds.
        var (world, context, source) = Board();
        var upgrade = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId));
        var attachment = world.CreateCard("01098", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId));
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var onVillain = world.CreateCard("01098", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, villain.ObjectId));
        world.CreateCard("01101", world.AreaOf(DeckType.BoostCardsDeck, PlayArea.Of(0), source.ObjectId));
        BeneathCards.Place(world, world.CreateCard("01067", world.Seats[0].Hand), source, false, "test", []);
        var evaluation = new AbilitySelectorEvaluation(context.Query);

        Assert.Equal([upgrade, attachment], evaluation.Every(AttachedTo(AbilityCardBinding.This)));
        Assert.Equal([upgrade], evaluation.Every(AttachedTo(AbilityCardBinding.This, CardKind.Upgrade)));
        Assert.Equal([attachment], evaluation.Every(AttachedTo(AbilityCardBinding.This, CardKind.Attachment)));
        Assert.Equal([onVillain], evaluation.Every(new AbilityCardSelection.Filtered(
            new AbilityCardFilter([]) { AttachedTo = new AbilityCardSelection.Query(AbilityCardQuery.Villain) })));
    }

    [Fact]
    [Rule("rr:attach-to.1")]
    public void ACardOutOfPlayHasNothingAttached()
    {
        // rr:attach-to.1: an attached card stays in play "until ... the element it is attached to
        // leaves play". A reference to a card outside play therefore names no host.
        var (world, context, source) = Board();
        var hosted = world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId);
        world.CreateCard("01074", hosted);
        World.MoveToTop(source, world.Seats[0].Hand);

        Assert.Empty(new AbilitySelectorEvaluation(context.Query).Every(AttachedTo(AbilityCardBinding.This)));
    }

    [Fact]
    [Rule("rr:attach-to.1")]
    public void AProjectedBoardFollowsTheHostsItHolds()
    {
        // rr:attach-to.1: when "the element it is attached to leaves play ... the attached card is
        // discarded". A projection that moves a card to another host, or takes the host out of
        // play, answers for the board it holds.
        var (world, context, source) = Board();
        var hosted = world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId);
        var first = world.CreateCard("01074", hosted);
        var second = world.CreateCard("01074", hosted);
        var elsewhere = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), world.Seats[0].IdentityCard.ObjectId));
        var selection = AttachedTo(AbilityCardBinding.This);

        var state = new AreaProjectionState(context);
        Assert.Equal([first, second], AbilityProjectedStateQueries.ProjectedEvery(selection, state, context));
        state.Hosts[first.ObjectId] = world.Seats[0].IdentityCard.ObjectId;
        state.Hosts[elsewhere.ObjectId] = source.ObjectId;
        Assert.Equal([second, elsewhere], AbilityProjectedStateQueries.ProjectedEvery(selection, state, context)
            .OrderBy(card => card.ObjectId));

        var departed = new AreaProjectionState(context);
        departed.Departed.Add(source.ObjectId);
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(selection, departed, context));
    }

    [Fact]
    [Rule("rr:villain-defeat.3.2")]
    public void TheVillainsAttachmentsCarryToTheStageAProjectedOrTracedDefeatReveals()
    {
        // rr:villain-defeat.3.2: "Attachments, upgrades, status cards, counters, and non-damage tokens
        // on a villain carry over to the new stage." After a projected or traced defeat "the villain" is the next
        // stage, and the cards attached to it are those the board still holds on the stage defeated.
        var (world, context, _) = Board();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var next = world.CreateCard("01095", world.AreaOf(DeckType.VillainDeck));
        var attachment = world.CreateCard("01098", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, villain.ObjectId));
        var selection = new AbilityCardSelection.Filtered(
            new AbilityCardFilter([]) { AttachedTo = new AbilityCardSelection.Query(AbilityCardQuery.Villain) });

        var state = new AreaProjectionState(context) { ActiveVillain = next.ObjectId };
        state.Departed.Add(villain.ObjectId);
        state.Entered.Add(next.ObjectId);
        state.Hosts[attachment.ObjectId] = next.ObjectId;
        Assert.Equal([attachment], AbilityProjectedStateQueries.ProjectedEvery(selection, state, context));

        var trace = new AbilitySelectorTraceContext(next.ObjectId, new AbilityAdmission.AbilityAdmissionScope(context, []), [villain.ObjectId], [], [], []);
        Assert.Equal(attachment.ObjectId, AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, attachment.ObjectId, trace));
        // With no next stage the villain is gone, and nothing is attached to it.
        var defeated = new AbilitySelectorTraceContext(-1, new AbilityAdmission.AbilityAdmissionScope(context, []), [villain.ObjectId], [], [], []);
        Assert.Null(AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, attachment.ObjectId, defeated));
    }

    [Fact]
    [Rule("rr:attach-to.1")]
    public void ATraceReadsTheBoardsHostsLessAHostItDiscarded()
    {
        var (world, context, source) = Board();
        var upgrade = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId));
        var other = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), world.Seats[0].IdentityCard.ObjectId));
        var selection = AttachedTo(AbilityCardBinding.This);
        var trace = new AbilitySelectorTraceContext(-1, new AbilityAdmission.AbilityAdmissionScope(context, []), [], [], [], []);

        Assert.Equal(upgrade.ObjectId, AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, upgrade.ObjectId, trace));
        Assert.Null(AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, other.ObjectId, trace));
        trace.Discarded.Add(source.ObjectId);
        Assert.Null(AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, upgrade.ObjectId, trace));
    }

    [Theory]
    [InlineData("""{"attachCards":{"cards":{"select":{"in":"yourHand"}},"host":"this"}}""", true)]
    [InlineData("""{"moveCard":{"cards":{"select":{"in":"yourHand"}},"to":{"attachedTo":"this"}}}""", true)]
    [InlineData("""{"putIntoPlay":{"card":{"select":{"in":"yourHand"}},"where":"yourPlayArea"}}""", true)]
    [InlineData("""{"reveal":{"select":{"in":"encounterDiscardPile"}}}""", true)]
    [InlineData("""{"exhaust":"this"}""", false)]
    public void ATraceRefusesToSayWhatIsAttachedAfterAStepThatMayAttachACard(string prior, bool attaches)
    {
        // The trace carries no hosts. Once an earlier step may have attached a card the board no
        // longer says what is attached, and the engine raises rather than guess.
        var (world, context, source) = Board();
        var upgrade = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId));
        var step = SoundnessBook.Program(prior).On(SoundnessBook.Mover).Single().Effect;
        var after = context.WithReachability(context.Reachability with { PriorSteps = [step] });
        var trace = new AbilitySelectorTraceContext(-1, new AbilityAdmission.AbilityAdmissionScope(after, []), [], [], [], []);
        var selection = AttachedTo(AbilityCardBinding.This);

        if (attaches)
        {
            var refused = Assert.Throws<RulesNotImplementedException>(
                () => AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, upgrade.ObjectId, trace));
            Assert.Contains("after a step that may attach one", refused.Message, StringComparison.Ordinal);
        }
        else Assert.Equal(upgrade.ObjectId, AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(selection, upgrade.ObjectId, trace));
    }

    [Theory]
    [InlineData("""{"select":{"attachedTo":{"select":{"kind":"ally"}}}}""", "expected a card binding")]
    [InlineData("""{"select":{"in":"yourDiscardPile","attachedTo":"this"}}""", "only a card in play, or one stored beneath a card, is attached to another")]
    [InlineData("""{"select":{"in":"beneath"}}""", "'beneath' needs attachedTo")]
    [InlineData("""{"select":{"in":["beneath","yourDiscardPile"],"attachedTo":"this"}}""", "the cards beneath a card are selected alone")]
    public void TheCriterionLoadsOnlyWithOneNamedCardInPlay(string cards, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(
            """{"moveCard":{"cards":CARDS,"to":"ownerDiscardPile"}}""".Replace("CARDS", cards, StringComparison.Ordinal)));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:in-play-and-out-of-play.10")]
    public void TheCardsBeneathACardAreSelectedOutsidePlayByTheCardTheyAreBeneath()
    {
        // "Facedown cards attached to in-play cards are out of play." They are selected by `in:
        // beneath` with the card they are beneath, in stored order, and never by a selection in play.
        var (world, context, source) = Board();
        var attached = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId));
        var first = world.CreateCard("01067", world.Seats[0].Hand);
        var second = world.CreateCard("01074", world.Seats[0].Hand);
        BeneathCards.Place(world, first, source, false, "test", []);
        BeneathCards.Place(world, second, source, true, "test", []);
        var elsewhere = world.CreateCard("01067", world.Seats[0].Hand);
        BeneathCards.Place(world, elsewhere, world.Seats[0].IdentityCard, false, "test", []);
        var beneath = new AbilityCardSelection.Filtered(new AbilityCardFilter([])
        {
            Areas = [AbilitySearchArea.Beneath],
            AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.This),
        });
        var evaluation = new AbilitySelectorEvaluation(context.Query);

        Assert.Equal(new[] { first, second }.OrderBy(card => card.ObjectId), evaluation.Every(beneath).OrderBy(card => card.ObjectId));
        Assert.Equal([attached], evaluation.Every(AttachedTo(AbilityCardBinding.This)));
        Assert.Equal("all cards beneath this card", AbilitySelectionPhrase.Of(beneath));

        var state = new AreaProjectionState(context);
        Assert.Equal(evaluation.Every(beneath), AbilityProjectedStateQueries.ProjectedEvery(beneath, state, context));
        state.Departed.Add(source.ObjectId);
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(beneath, state, context));
    }

    [Theory]
    [InlineData("""{"storeBeneath":{"cards":{"select":{"in":"yourHand"}},"host":"this","faceUp":"false"}}""", true)]
    [InlineData("""{"releaseBeneath":{}}""", true)]
    [InlineData("""{"exhaust":"this"}""", false)]
    public void WhatIsBeneathACardIsNotReadAfterAStepThatMayChangeIt(string prior, bool changes)
    {
        // No projection or trace follows a card stored beneath another, so the engine raises
        // rather than answer from a board the earlier step has changed.
        var (world, context, source) = Board();
        var stored = world.CreateCard("01067", world.Seats[0].Hand);
        BeneathCards.Place(world, stored, source, false, "test", []);
        var step = SoundnessBook.Program(prior).On(SoundnessBook.Mover).Single().Effect;
        var after = context.WithReachability(context.Reachability with { PriorSteps = [step] });
        var beneath = new AbilityCardSelection.Filtered(new AbilityCardFilter([])
        {
            Areas = [AbilitySearchArea.Beneath],
            AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.This),
        });
        var trace = new AbilitySelectorTraceContext(-1, new AbilityAdmission.AbilityAdmissionScope(after, []), [], [], [], []);

        if (changes)
        {
            Assert.Contains("after a step that may store or release one", Assert.Throws<RulesNotImplementedException>(
                () => AbilityProjectedStateQueries.ProjectedEvery(beneath, new AreaProjectionState(after), after)).Message, StringComparison.Ordinal);
            Assert.Throws<RulesNotImplementedException>(
                () => AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(beneath, stored.ObjectId, trace));
        }
        else
        {
            Assert.Equal([stored], AbilityProjectedStateQueries.ProjectedEvery(beneath, new AreaProjectionState(after), after));
            Assert.Equal(stored.ObjectId, AbilityRepeatedSelectorTrace.TraceSelectorIncludesCard(beneath, stored.ObjectId, trace));
        }
    }

    [Fact]
    public void ThePhraseNamesTheHost()
    {
        Assert.Equal("all upgrades attached to this card", AbilitySelectionPhrase.Of(AttachedTo(AbilityCardBinding.This, CardKind.Upgrade)));
    }

    private static (World World, AbilityAdmissionContext Context, Card Source) Board()
    {
        var world = new World(Cards, players: 1);
        var seat = world.CreateSeat("p0");
        seat.IdentityCard = world.CreateCard("01001a", seat.Hero);
        world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        var source = world.CreateCard("12013", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0)));
        var program = AbilityLowering.Book(AbilityCatalog.Parse("""{"cards":[]}"""));
        var query = new AbilityQueryContext(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);
        var context = new AbilityAdmissionContext(program, world.ResourceAbilities,
            new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null);
        return (world, context, source);
    }
}
