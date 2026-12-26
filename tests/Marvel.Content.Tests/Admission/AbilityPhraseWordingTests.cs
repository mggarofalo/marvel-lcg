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
    // A choice guarded by a test that it has a candidate, with a step taken either way.
    [InlineData("01041", 0, "Choose an upgrade in your deck, if there is one: add the chosen card to your hand; either way, shuffle your deck.")]
    // A repeat counted by a receipt names one unit of it.
    [InlineData("03017", 0, "Draw 1 card for each card exhausted this way.")]
    // A power with a counted set of targets names the count before what it does.
    [InlineData("03006", 0, "Attack one enemy for each card discarded this way: deal 4 attack damage to all targets of this power.")]
    // A divided total names no count of its own.
    [InlineData("13006", 0, "Attack: deal 1 attack damage to all targets of this power, divided as you choose.")]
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
    [InlineData("10005", 0, "Choose up to 3 different recipients among all enemies and deal 3 damage to each; choosing none deals no damage.")]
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
    [InlineData("16019", "WhenHeroBasicAttackInitiated", "Add 3 ATK for this basic attack only; give this basic attack overkill.")]
    [InlineData("16011", "WhenHeroBasicUseInitiated", null)]
    public void ABasicUseBonusIsNamedByThePowerItsTriggerAnswers(string card, string trigger, string? expected)
    {
        var effect = AuthoredCards.Program.Abilities.Single(found => found.Card == card && found.Address.Ability == 0
            && found.Address.Path == "effect").Effect;

        Assert.Equal(expected, AbilityBasicUseDescription.Summary(effect, trigger));
    }

    private static string? Sentence(AbilityEffect effect) => AbilityEffectPhrase.Sentence(effect);
}
