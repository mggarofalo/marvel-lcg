namespace Marvel.Cards.Dsl;

/// <summary>Effect records that stand only before the arrow.</summary>
public abstract record AbilityCostEffect : AbilityEffect
{
    private AbilityCostEffect() { }

    /// <summary>A payer chooses cards while paying a cost, and pays <paramref name="Effect"/> once with each.</summary>
    /// <remarks>
    /// rr:choose-game-element.3 and .4 let a choice name "up to" a number or "any number";
    /// rr:cost.9 makes either "a minimum of one" before the arrow. With no
    /// <paramref name="Effect"/> the cost only chooses (rr:cost.7.1), and the one card chosen is
    /// <c>chosen</c> for the effect after the arrow. It stands only before the arrow: a counted
    /// choice inside an effect is not implemented, which is ours.
    /// </remarks>
    public sealed record ChooseCards(AbilityCardSelection From, AbilityCostRange Count, AbilityEffect? Effect) : AbilityCostEffect;
}
