using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>Whether damage that a card says is taken can be taken in full.</summary>
/// <remarks>
/// <para>
/// rr:cost.12: "If taking damage is a cost, that cost is not considered paid unless all of that
/// damage was taken", against rr:cost.11, where dealing damage is paid "even if some or all of
/// that damage is prevented". Ruling e4fb5b0b155bb23f carries the same difference to an effect:
/// "if you are Tough, you cannot 'take damage' as an option on Hydra Bomber, so you must place 1
/// threat on the main scheme." A tough status card prevents the next damage (rr:tough), so none
/// of it would be taken.
/// </para>
/// <para>
/// rr:choose-option.1 limits an encounter card's options only by valid targets, so this rests on
/// the ruling and not on a clause. That the damage must be takable by every card the effect
/// names, and that hit points remaining are not asked, as the cost does not ask them, is ours.
/// </para>
/// </remarks>
internal static class AbilityTakenDamage
{
    /// <summary>Whether every card named can take all of the damage.</summary>
    internal static bool CanBeTaken(AbilityEffect.Damage damage, AbilityAdmissionScope cast)
    {
        var named = Every(damage.Cards, cast);
        return named.Count > 0
            && AbilityFutureReceiptAdmission.MayHavePositiveAmount(damage.Amount, cast)
            && DamageTargets(damage.Cards, cast).Count == named.Count
            && !named.Any(card => Statuses.Has(cast.World, card, Statuses.Tough));
    }

    /// <summary>The target is invalid where the damage cannot be taken in full.</summary>
    internal static TargetLegality TargetLegalityOf(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        AbilityEffectAdmission.ValidWhen(CanBeTaken((AbilityEffect.Damage)node, cast));

    /// <summary>Taken damage resolves in full or not at all.</summary>
    internal static AdmissionResolution Resolution(AbilityEffect node, AbilityAdmissionScope cast) =>
        CanBeTaken((AbilityEffect.Damage)node, cast) ? AdmissionResolution.Full : AdmissionResolution.None;
}
