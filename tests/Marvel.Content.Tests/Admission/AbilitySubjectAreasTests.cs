using System.Reflection;
using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record says where the cards it acts on may be, and none by default.</summary>
public sealed class AbilitySubjectAreasTests
{
    // The arm is chosen by the record's type alone, and an arm names each selection the record
    // carries, so an instance whose fields were never set is enough to count them.
    [Theory]
    [Rule("rr:in-play-and-out-of-play.4")]
    [MemberData(nameof(AbilityEffectAdmissionTests.Records), MemberType = typeof(AbilityEffectAdmissionTests))]
    public void EveryEffectRecordNamesEachCardSelectionItCarries(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);
        int carried = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Count(property => property.PropertyType == typeof(AbilityCardSelection));

        Assert.Equal(carried, AbilitySubjectAreas.Of(effect).Length);
    }

    [Fact]
    public void ARecordWithoutAnArmRaisesWhenTheBookLoads()
    {
        var error = Assert.Throws<RulesNotImplementedException>(() => AbilitySubjectAreas.Of(new Unanswered()));

        Assert.Contains(nameof(Unanswered), error.Message, StringComparison.Ordinal);
    }

    private sealed record Unanswered : AbilityEffect;
}
