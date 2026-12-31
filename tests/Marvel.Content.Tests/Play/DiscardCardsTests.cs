using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary><c>discard</c> with <c>cards</c>: every selected card in play is discarded.</summary>
public sealed class DiscardCardsTests
{
    private const string Attachments = "{\"select\":{\"playArea\":\"villain\",\"kind\":\"attachment\"}}";

    [Fact]
    public void CardsLowersToThePluralInstructionAndAnyOtherFormToTheOneCardInstruction()
    {
        Assert.Equal(AbilityCardInstruction.DiscardEach, Lowered("{\"discard\":{\"cards\":" + Attachments + "}}").Instruction);
        Assert.Equal(AbilityCardInstruction.Discard, Lowered("{\"discard\":" + Attachments + "}").Instruction);
        Assert.Equal(AbilityCardInstruction.Discard, Lowered("{\"discard\":{\"card\":" + Attachments + "}}").Instruction);
        Assert.Equal([CardKind.Attachment],
            Assert.IsType<AbilityCardSelection.Filtered>(Lowered("{\"discard\":{\"cards\":" + Attachments + "}}").Selection).Filter.Kinds);
    }

    [Theory]
    [InlineData("{\"discardEach\":" + Attachments + "}", "discardEach")]
    [InlineData("{\"discard\":{\"cards\":" + Attachments + ",\"card\":\"this\"}}", "discard")]
    [InlineData("{\"delayUntil\":{\"condition\":\"WhenRoundEnds\",\"effect\":{\"discard\":{\"cards\":" + Attachments + "}}}}", "a delayed discard names one card")]
    public void TheRetiredWordAndAMixedOrDelayedPluralAreRefusedAtLoad(string effect, string message)
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains(message, failure.Message, StringComparison.Ordinal);
    }

    [Rule("rr:discard.3")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EverySelectedCardInPlayIsDiscardedAndTheOneCardFormRaisesOverSeveral(bool plural)
    {
        // "If multiple cards are discarded from a player's hand or from play by a singular
        // effect, place those cards in the appropriate discard pile in any order."
        var world = NebulaBoards.Board();
        string discard = plural ? "{\"discard\":{\"cards\":" + Attachments + "}}" : "{\"discard\":" + Attachments + "}";
        world.Abilities = new AbilityRunner(AbilityCatalog.Parse(
            "{\"cards\":[{\"card\":\"16142\",\"abilities\":[{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
            + "\"effect\":" + discard + "}]}]}"));
        var milano = ShipCommandBoards.PutMilano(world);
        var first = NebulaBoards.Technique(world, NebulaBoards.WideStance);
        var second = NebulaBoards.Technique(world, NebulaBoards.WeaponMastery);
        void Act() => ((AbilityRunner)world.Abilities).ExecuteAction(
            world, new PlayerAction(Assert.Single(ShipCommandBoards.ActionsOn(world, milano, 0)), [], []));

        if (!plural)
        {
            // "names one card and 2 cards match": the one-card form asks nobody which.
            Assert.Throws<RulesNotImplementedException>(Act);
            return;
        }
        Act();

        var pile = world.AreaOf(DeckType.EncounterDiscardPile);
        Assert.All(new[] { first, second }, card => Assert.Same(pile, card.Area));
    }

    private static AbilityEffect.CardAction Lowered(string effect) =>
        (AbilityEffect.CardAction)SoundnessBook.Program(effect).On(SoundnessBook.Mover).Single().Effect;
}
