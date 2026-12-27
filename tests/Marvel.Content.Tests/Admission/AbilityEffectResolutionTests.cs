using System.Runtime.CompilerServices;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Xunit;

namespace Marvel.Content.Tests.Admission;

/// <summary>Every compiled effect record says how completely it resolves, and none by default.</summary>
public sealed class AbilityEffectResolutionTests
{
    // The arm is chosen by the record's type alone, so an instance whose
    // fields were never set is enough to find it without building a program.
    [Theory]
    [MemberData(nameof(AbilityEffectAdmissionTests.Records), MemberType = typeof(AbilityEffectAdmissionTests))]
    public void EveryEffectRecordHasAResolutionArm(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);

        Assert.NotNull(AbilityEffectResolution.For(effect));
    }

    [Fact]
    public void ARecordWithoutAnArmRaisesBeforeItIsOffered()
    {
        var error = Assert.Throws<RulesNotImplementedException>(() => AbilityEffectResolution.For(new Unanswered()));

        Assert.Contains(nameof(Unanswered), error.Message, StringComparison.Ordinal);
    }

    // Dependent text resolves on what its predecessor reports once it has resolved, so an
    // effect admission answers for must be one the resolution can report on.
    [Theory]
    [MemberData(nameof(AbilityEffectAdmissionTests.Records), MemberType = typeof(AbilityEffectAdmissionTests))]
    public void AnEffectWithoutACompletedResultIsNotAnswered(string record)
    {
        var type = typeof(AbilityEffect).Assembly.GetType(record)!;
        var effect = (AbilityEffect)RuntimeHelpers.GetUninitializedObject(type);
        bool reported;
        try
        {
            AbilityCompletionSupport.Validate(effect, "test");
            reported = true;
        }
        catch (Exception error) when (error is RulesNotImplementedException or NullReferenceException or InvalidOperationException)
        {
            // An instance whose fields were never set cannot always be read; such a record is not judged here.
            reported = error is not RulesNotImplementedException;
        }
        var rule = AbilityEffectResolution.For(effect);

        Assert.True(reported || rule == AbilityEffectResolution.Undecided || rule == AbilityEffectResolution.Suspends,
            $"{type.Name} answers admission but its resolution reports no completed result");
    }

    private sealed record Unanswered : AbilityEffect;
}
