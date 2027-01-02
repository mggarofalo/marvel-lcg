using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers the effect that gives an enemy an additional boost card.</summary>
internal static class AbilityBoostLowering
{
    /// <summary>The effect <c>giveAdditionalBoost</c> states.</summary>
    /// <remarks>
    /// rr:boost-boost-icon.6: a boost card dealt to an enemy "outside of its own activation ...
    /// remains facedown on that enemy until that enemy activates"; that is the row with no
    /// <c>during</c>. <c>during: "activation"</c> is the printed "for this activation": the card
    /// is given only to the enemy that is activating. Ruling fba0af85176f8559, of a boost card
    /// turned up in a villainous minion's activation that gives the villain a card "for this
    /// activation": "since the villain is not activating, do not give it a boost card."
    /// </remarks>
    internal static AbilityEffect.CardAction Given(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "enemy", "during");
        bool forActivation = fields.TryGetValue("during", out var during);
        if (forActivation) FixedWord(during!, location.Child("during"), "activation");
        return new(forActivation ? AbilityCardInstruction.GiveBoostForActivation : AbilityCardInstruction.GiveAdditionalBoost,
            Selected(fields, "enemy", location));
    }
}
