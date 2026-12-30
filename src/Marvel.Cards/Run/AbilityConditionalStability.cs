using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityAdmissionMutation;
using static Marvel.Cards.Run.AbilityAdmissionResolutionPreflight;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;

namespace Marvel.Cards.Run;

/// <summary>Whether a conditional's test can read differently once its branch is reached.</summary>
/// <remarks>
/// Admission reads a test before any cost is paid and before any earlier step resolves.
/// Its answer then holds only when no payment, earlier step or later binding can change
/// what the test reads. <see cref="AbilityPaymentFacts"/> says which payments can change which tests.
/// </remarks>
internal static class AbilityConditionalStability
{
    /// <summary>Whether a payment, an earlier step or a changing binding can change the test's answer.</summary>
    internal static bool CanSwitch(AbilityCondition test, AbilityAdmissionScope cast) =>
        BindingCanSwitch(test, cast) || PriorStepCanChange(test, cast) || PaymentCanSwitch(test, cast);

    /// <summary>Whether the test reads a binding an earlier choice can still change.</summary>
    internal static bool BindingCanSwitch(AbilityCondition test, AbilityAdmissionScope cast) =>
        cast.Reachability.PriorBindingMayChange && BindingCanChange(test);

    /// <summary>Whether paying the ability's cost can change the test's answer in a way not known before payment.</summary>
    internal static bool PaymentCanSwitch(AbilityCondition test, AbilityAdmissionScope cast) =>
        cast.Reachability.PaymentMayMutate && AbilityPaymentFacts.PaymentMayChange(test, cast)
        && !(cast.Reachability.PaymentReceiptKnown && OnlyReadsPayment(test));

    /// <summary>The test's answer when its branch is reached, or null when a binding, an earlier step or a payment leaves it unknown.</summary>
    internal static bool? AnswerWhenReached(AbilityCondition test, AbilityAdmissionScope cast)
    {
        if (BindingCanSwitch(test, cast) || PriorStepCanChange(test, cast)) return null;
        return !cast.Reachability.PaymentMayMutate || cast.Reachability.PaymentReceiptKnown && OnlyReadsPayment(test)
            ? Test(test, cast)
            : AbilityPaymentFacts.AfterPayment(test, cast);
    }

    private static bool OnlyReadsPayment(AbilityCondition condition) => condition switch
    {
        _ when AbilityPaidResourceQuery.Type(condition) is not null => true,
        AbilityCondition.All all => all.Operands.All(OnlyReadsPayment),
        AbilityCondition.Any any => any.Operands.All(OnlyReadsPayment),
        AbilityCondition.Negated negated => OnlyReadsPayment(negated.Operand),
        _ => false,
    };
}
