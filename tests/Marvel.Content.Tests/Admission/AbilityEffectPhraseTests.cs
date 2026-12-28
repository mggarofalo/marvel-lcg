using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record has a phrase rule, none by default, and a frame's phrase is its children's.</summary>
public sealed class AbilityEffectPhraseTests
{
    private static readonly AbilityEffect Damage = new AbilityEffect.Damage(
        new AbilityCardSelection.Bound(AbilityCardBinding.This), new AbilityNumber.Constant(1), AttackVerb: false);

    private static readonly AbilityEffect Heal = new AbilityEffect.Heal(
        new AbilityCardSelection.Bound(AbilityCardBinding.You), new AbilityNumber.Constant(2));

    // The arm is chosen by the record's type alone, so an instance whose
    // fields were never set is enough to find it without building a program.
    [Theory]
    [MemberData(nameof(AbilityEffectAdmissionTests.Records), MemberType = typeof(AbilityEffectAdmissionTests))]
    public void EveryEffectRecordHasAPhraseArm(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);

        Assert.NotNull(AbilityEffectPhrase.For(effect));
    }

    [Fact]
    public void ARecordWithoutAnArmRaises()
    {
        var error = Assert.Throws<RulesNotImplementedException>(() => AbilityEffectPhrase.For(new Unphrased()));

        Assert.Contains(nameof(Unphrased), error.Message, StringComparison.Ordinal);
    }

    // An offer's description asks for the phrase of whatever the shipped book holds,
    // so a value no arm words would raise while a game is being offered actions.
    [Fact]
    public void EveryShippedEffectHasAPhrase()
    {
        var unworded = AuthoredCards.Program.Abilities
            .Where(ability => string.IsNullOrWhiteSpace(AbilityEffectPhrase.Clause(ability.Effect)))
            .Select(ability => $"{ability.Card} {ability.Name}")
            .ToList();

        Assert.Empty(unworded);
    }

    [Fact]
    public void ALeafIsASentenceOfItsPrintedInstruction()
    {
        // A printed damage or threat-removal amount is not a promise; the sentence says so.
        Assert.Equal("Deal 1 damage to this card. " + AbilityEffectPhrase.CanChange, AbilityEffectPhrase.Sentence(Damage));
        Assert.Equal("Heal 2 damage from your identity.", AbilityEffectPhrase.Sentence(Heal));
        Assert.Equal("Deal 1 damage to this card", AbilityEffectPhrase.Label(Damage));
    }

    [Fact]
    public void EachFrameJoinsItsChildrenByHowItResolvesThem()
    {
        Assert.Equal("Deal 1 damage to this card; heal 2 damage from your identity",
            AbilityEffectPhrase.Label(new AbilityEffect.Sequence([Damage, Heal])));
        Assert.Equal("At the same time, deal 1 damage to this card and heal 2 damage from your identity",
            AbilityEffectPhrase.Label(new AbilityEffect.Simultaneous([Damage, Heal])));
        // rr:then: the printed "then" resolves only after the effect before it fully did.
        Assert.Equal("Deal 1 damage to this card, then heal 2 damage from your identity",
            AbilityEffectPhrase.Label(new AbilityEffect.Dependent(Damage, Heal, OnFull: true)));
        Assert.Equal("Deal 1 damage to this card; if that changes nothing, heal 2 damage from your identity",
            AbilityEffectPhrase.Label(new AbilityEffect.Dependent(Damage, Heal, OnFull: false)));
    }

    [Fact]
    public void AChoiceNamesItsCandidatesAndTheChildNamesTheAnswer()
    {
        var choice = new AbilityEffect.ChooseCard(
            new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Minion])),
            new AbilityEffect.CardAction(AbilityCardInstruction.Exhaust, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen)));

        Assert.Equal("Choose a minion in play: exhaust the chosen minion.", AbilityEffectPhrase.Sentence(choice));
    }

    [Fact]
    public void ACardFromAHiddenAreaIsNamedByWhereItComesFrom()
    {
        var move = new AbilityEffect.MoveCard(new AbilityCardSelection.TopOf(new AbilityDeck.Yours()),
            AbilityMoveDestination.RemovedFromGame, Position: null, Each: false);

        Assert.Equal("Remove the top card of your deck from the game.", AbilityEffectPhrase.Sentence(move));
    }

    [Fact]
    public void AnEffectThatSaysNothingHasNoSentence()
    {
        Assert.Null(AbilityEffectPhrase.Sentence(new AbilityEffect.Sequence(ImmutableArray<AbilityEffect>.Empty)));
    }

    [Fact]
    public void AChildThatSaysNothingLeavesNoJoiningWord()
    {
        var nothing = new AbilityEffect.Sequence(ImmutableArray<AbilityEffect>.Empty);

        Assert.Equal("Deal 1 damage to this card", AbilityEffectPhrase.Label(new AbilityEffect.Sequence([Damage, nothing])));
        Assert.Equal("Deal 1 damage to this card", AbilityEffectPhrase.Label(new AbilityEffect.Dependent(Damage, nothing, OnFull: true)));
        Assert.Equal("Choose one: deal 1 damage to this card; or do nothing",
            AbilityEffectPhrase.Label(new AbilityEffect.Choose([Damage, nothing], ImmutableArray<string>.Empty)));
    }

    [Fact]
    public void ASelectionOfStatusCardsNamesItsStatusesAndOneOfThemIsOneCard()
    {
        var statuses = new AbilityCardSelection.StatusCardsOn(AbilityCardSelection.Bound.IdentityIn(new("hero"))) { Statuses = ["stunned", "confused"] };
        var choice = new AbilityEffect.ChooseCard(statuses,
            new AbilityEffect.CardAction(AbilityCardInstruction.Discard, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen)));

        Assert.Equal("Choose a stunned or confused status card on your hero: discard the chosen status card.", AbilityEffectPhrase.Sentence(choice));
    }

    private sealed record Unphrased : AbilityEffect;
}
