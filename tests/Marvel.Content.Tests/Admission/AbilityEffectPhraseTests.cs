using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record has a phrase rule, and none by default.</summary>
public sealed class AbilityEffectPhraseTests
{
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

    private sealed record Unphrased : AbilityEffect;
}
