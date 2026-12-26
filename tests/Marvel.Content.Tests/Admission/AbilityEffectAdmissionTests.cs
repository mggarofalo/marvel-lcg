using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record answers admission, and none by default.</summary>
public sealed class AbilityEffectAdmissionTests
{
    public static TheoryData<string> Records()
    {
        var records = new TheoryData<string>();
        foreach (var type in typeof(AbilityEffect).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(AbilityEffect).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            records.Add(type.FullName!);
        }
        return records;
    }

    // The arm is chosen by the record's type alone, so an instance whose
    // fields were never set is enough to find it without building a program.
    [Theory]
    [MemberData(nameof(Records))]
    public void EveryEffectRecordHasAnAdmissionArm(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);

        Assert.NotNull(AbilityEffectAdmission.For(effect));
    }

    [Fact]
    public void ARecordWithoutAnArmRaisesBeforeItIsOffered()
    {
        var error = Assert.Throws<RulesNotImplementedException>(() => AbilityEffectAdmission.For(new Unanswered()));

        Assert.Contains(nameof(Unanswered), error.Message, StringComparison.Ordinal);
    }

    private sealed record Unanswered : AbilityEffect;
}
