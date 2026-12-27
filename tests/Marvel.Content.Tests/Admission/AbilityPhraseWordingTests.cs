using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>A record's phrase says what the shipped cards print, for any program that holds the record.</summary>
/// <remarks>
/// Each case reads a shipped ability, so the sentence is the one an offer of
/// that card shows. The wording is ours; what each case holds is that the
/// sentence keeps the printed cost and consequence.
/// </remarks>
public sealed class AbilityPhraseWordingTests
{
    [Theory]
    // One card of a set is named in the singular with its article, and the chosen card by what it was chosen among.
    [InlineData("01080", 0, "Choose a friendly character in play: heal 2 damage from the chosen friendly character.")]
    [InlineData("01091", 0, "Choose a player: the chosen player draws 1 card.")]
    // Kinds that together are a rule's group take its name: rr:identity, rr:friendly, rr:character.
    [InlineData("01086", 0, "Choose a character in play: heal 2 damage from the chosen character.")]
    [InlineData("01154", 0, "Deal 1 damage to all friendly characters." + Note)]
    [InlineData("11022", 0, "Give all identities +1 obligation alter ego action prohibited.")]
    [InlineData("01103", 0, "Deal 1 damage to all heroes." + Note)]
    [InlineData("01188", 0, "If there is an upgrade or support you control that can be discarded, choose an upgrade or support you control that can be discarded: discard the chosen upgrade or support; otherwise, gain surge 1 time.")]
    // A power that deals or removes its own amount reads as the power done to its target for that amount.
    [InlineData("01005", 0, "Choose an enemy that can be attacked: attack the chosen enemy for 8 damage." + Note)]
    [InlineData("01060", 0, "Choose a scheme that can be thwarted: thwart the chosen scheme for 4 threat if a mental resource was spent, otherwise 3." + Note)]
    // A statistic is named as printed, with its own amount.
    [InlineData("01070", 0, "Choose a player: each character the chosen player controls gets +1 THW and +1 ATK until the end of the player phase.")]
    // A search, the card it finds named "it", and the shuffle that follows whatever it finds.
    [InlineData("01041", 0, "Search your deck for an upgrade: add it to your hand; either way, shuffle your deck.")]
    // A repeat counted by a receipt names one unit of it.
    [InlineData("03017", 0, "Draw 1 card for each card exhausted this way.")]
    // A power with a counted set of targets names the count before what it does.
    [InlineData("03006", 0, "Attack one enemy for each card discarded this way for 4 damage each." + Note)]
    // A divided total names no count of its own.
    [InlineData("13006", 0, "Attack, dividing 4 instances of 1 damage among enemies." + Note)]
    // A modifier of a played event names the quantity and how long it lasts.
    [InlineData("05010", 0, "Increase each damage instance of this event by 2 until this play finishes.")]
    [InlineData("05011", 0, "Increase each threat removal instance of this event by 2 until this play finishes.")]
    // A cost reduction keeps its printed filter.
    [InlineData("04021", 1, "The next AVENGER ally any player plays costs 1 less, until the end of the player phase.")]
    // Blanking printed text is named as blanking, not as a field.
    [InlineData("05028", 1, "Blank the printed text box of this card until the end of the phase.")]
    // A basic-use bonus is for that use only.
    [InlineData("06015", 0, "Add 3 to this basic use only.")]
    [InlineData("06032", 0, "Add the exhausted ally's matching modified power to this basic use only, with no ally consequential damage.")]
    [InlineData("04139", 1, "Use ATK instead of THW for this thwart, including ally consequential damage.")]
    // Choosing several recipients says they differ and that none may be chosen.
    [InlineData("10005", 0, "Choose up to 3 different recipients among all enemies and deal 3 damage to each; choosing none deals no damage." + Note)]
    public void AShippedAbilityIsDescribedByItsRecordsPhrases(string card, int ability, string expected)
    {
        var effect = AuthoredCards.Program.Abilities.Single(found => found.Card == card && found.Address.Ability == ability
            && found.Address.Path == "effect").Effect;

        Assert.Equal(expected, AbilityEffectPhrase.Sentence(effect));
    }

    [Fact]
    public void AStepTakenEitherWayIsSaidOnceAndAnUnguardedChoiceKeepsItsTest()
    {
        var discard = new AbilityEffect.CardAction(AbilityCardInstruction.Discard, new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var ready = new AbilityEffect.CardAction(AbilityCardInstruction.Ready, new AbilityCardSelection.Bound(AbilityCardBinding.You));
        var test = new AbilityCondition.Exists(new AbilityCardSelection.Bound(AbilityCardBinding.TriggerActor));

        Assert.Equal("If there is the card that acted, discard this card; either way, ready your identity.",
            Sentence(new AbilityEffect.Conditional(test, new AbilityEffect.Sequence([discard, ready]), ready)));
        Assert.Equal("If there is the card that acted, discard this card; otherwise, ready your identity.",
            Sentence(new AbilityEffect.Conditional(test, discard, ready)));
    }

    [Theory]
    [InlineData("16011", "WhenHeroBasicAttackInitiated", "Add 2 ATK for this basic attack only.")]
    [InlineData("16008", "WhenHeroBasicThwartInitiated", "Add 2 THW for this basic thwart only.")]
    [InlineData("16019", "WhenAllyBasicAttackInitiated", "Add 3 ATK for this basic attack only; give this basic attack overkill.")]
    [InlineData("16011", "WhenHeroBasicUseInitiated", null)]
    public void ABasicUseBonusIsNamedByThePowerItsTriggerAnswers(string card, string trigger, string? expected)
    {
        var effect = AuthoredCards.Program.Abilities.Single(found => found.Card == card && found.Address.Ability == 0
            && found.Address.Path == "effect").Effect;

        Assert.Equal(expected, AbilityBasicUseDescription.Summary(effect, trigger));
    }

    private const string Note = " " + AbilityEffectPhrase.CanChange;

    private static string? Sentence(AbilityEffect effect) => AbilityEffectPhrase.Sentence(effect);
}
