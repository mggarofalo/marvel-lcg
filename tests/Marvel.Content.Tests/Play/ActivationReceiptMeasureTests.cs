using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a measure over finished enemy activations admits, and the words it is described in.</summary>
public sealed class ActivationReceiptMeasureTests
{
    private const string Activate = """{"activate":{"enemy":"theVillain","kind":"attack"}}""";

    private static string Surge(string measure) =>
        """{"if":{"test":{"atLeast":{"value":{"measure":MEASURE},"count":1}},"then":{"gainSurge":1}}}"""
            .Replace("MEASURE", measure, StringComparison.Ordinal);

    private static string AfterActivate(string measure) => "{\"seq\":[" + Activate + "," + Surge(measure) + "]}";

    private static string Delayed(string measure) =>
        """{"delayUntil":{"after":"activation","effect":EFFECT}}""".Replace("EFFECT", Surge(measure), StringComparison.Ordinal);

    [Theory]
    [InlineData("""{"of":"activated"}""")]
    [InlineData("""{"of":"activated","total":"damage"}""")]
    [InlineData("""{"of":"activated","total":"threat"}""")]
    [InlineData("""{"of":"activated","total":"undefended"}""")]
    [InlineData("""{"of":"activated","total":"defeats"}""")]
    [InlineData("""{"of":"activated","total":"defeats","kind":["ally","minion"]}""")]
    [InlineData("""{"of":"activated","target":"you"}""")]
    [Rule("rr:activation.7")]
    public void WhatAnAbilitysOwnActivationsDidIsReadAfterItsActivate(string measure)
    {
        // rr:activation.7: "An effect that initiates an enemy activation is considered resolved
        // after that activation has fully resolved."
        SoundnessBook.Program(AfterActivate(measure));
    }

    [Theory]
    [InlineData("""{"of":"activation"}""")]
    [InlineData("""{"of":"activation","total":"damage"}""")]
    [InlineData("""{"of":"activation","total":"defeats","kind":"ally"}""")]
    [Rule("rr:activation.8")]
    public void TheActivationWaitedForIsReadInsideTheDelayedEffect(string measure)
    {
        SoundnessBook.Program(Delayed(measure));
    }

    [Theory]
    [InlineData("""{"of":"activated","total":"damage","kind":"ally"}""", "stands with total 'defeats'")]
    [InlineData("""{"of":"activated","total":"defeats","kind":"upgrade"}""", "an attack defeats characters")]
    [InlineData("""{"of":"activated","total":"defeats","kind":["ally","ally"]}""", "different card kinds")]
    [InlineData("""{"of":"activated","total":"damage","target":"you"}""", "takes no total")]
    [InlineData("""{"of":"activated","target":"chosen"}""", "target")]
    [InlineData("""{"of":"activated","total":"cost"}""", "is not a fact of an activation")]
    [InlineData("""{"of":"activated","count":"traits"}""", "count")]
    [InlineData("""{"of":"activated","total":"damage","printed":"true"}""", "printed")]
    public void AnActivationIsNotACardSoAMeasureOverOneReadsOnlyItsFacts(string measure, string says)
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(AfterActivate(measure)); });

        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheActivationsAnAbilityMadeAreRefusedWhereItMakesNone()
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(Surge("""{"of":"activated"}""")); });

        Assert.Contains("no activate stands in its effect", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFinishedActivationIsRefusedWhereTheAbilityResolvesAfterNone(bool besideADelay)
    {
        // Beside a delayed effect is still outside it: only the delayed effect is handed the activation.
        string effect = besideADelay
            ? "{\"seq\":[" + Delayed("""{"of":"activation"}""") + "," + Surge("""{"of":"activation"}""") + "]}"
            : AfterActivate("""{"of":"activation"}""");

        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains("the finished activation this ability resolves after", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACountAgainstAPlayerIsOfTheActivationsMadeNotOfTheOneWaitedFor()
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(Delayed("""{"of":"activation","target":"you"}""")); });

        Assert.Contains("takes no total", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EachReadingHasItsOwnWords()
    {
        static string Phrase(AbilityActivationReceipt of, AbilityActivationFact fact, bool againstYou = false, params CardKind[] kinds) =>
            AbilityValuePhrase.Amount(new AbilityNumber.Activations(of, fact, [.. kinds], againstYou));

        Assert.Equal("the number of activations made this way", Phrase(AbilityActivationReceipt.Activated, AbilityActivationFact.Made));
        Assert.Equal("the number of activations made against you this way",
            Phrase(AbilityActivationReceipt.Activated, AbilityActivationFact.Made, againstYou: true));
        Assert.Equal("whether this activation was made", Phrase(AbilityActivationReceipt.Activation, AbilityActivationFact.Made));
        Assert.Equal("the damage dealt by the attacks of the activations made this way",
            Phrase(AbilityActivationReceipt.Activated, AbilityActivationFact.Damage));
        Assert.Equal("the threat placed by the schemes of this activation",
            Phrase(AbilityActivationReceipt.Activation, AbilityActivationFact.Threat));
        Assert.Equal("the number of undefended attacks of the activations made this way",
            Phrase(AbilityActivationReceipt.Activated, AbilityActivationFact.Undefended));
        Assert.Equal("the number of characters defeated by the attacks of this activation",
            Phrase(AbilityActivationReceipt.Activation, AbilityActivationFact.Defeats));
        Assert.Equal("the number of ally or minion characters defeated by the attacks of this activation",
            Phrase(AbilityActivationReceipt.Activation, AbilityActivationFact.Defeats, false, CardKind.Ally, CardKind.Minion));
    }
}
