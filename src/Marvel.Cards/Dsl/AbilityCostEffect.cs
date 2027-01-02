namespace Marvel.Cards.Dsl;

/// <summary>Effect records that stand only before the arrow.</summary>
/// <remarks>
/// rr:cost-arrow-icon: the text before the arrow is the cost. These are the words a printed cost
/// uses that no effect after the arrow does; that each stands only there is ours.
/// </remarks>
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
    public sealed record ChooseCards(AbilityCardSelection From, AbilityCostRange Count, AbilityEffect? Effect) : AbilityCostEffect
    {
        /// <summary>The criteria of the <c>select</c> the choice is made from.</summary>
        public AbilityCardFilter Filter => From is AbilityCardSelection.Filtered filtered ? filtered.Filter
            : throw new InvalidOperationException("a cost choice is made from a select");
        /// <summary>Each chosen card is exhausted.</summary>
        public bool Exhausts => Effect is CardAction { Instruction: AbilityCardInstruction.Exhaust };
        /// <summary>Each chosen card is discarded.</summary>
        public bool Discards => Effect is CardAction { Instruction: AbilityCardInstruction.Discard };
        /// <summary>The choice is of an upgrade attached to your hero, to exhaust.</summary>
        public bool ExhaustsUpgradesOnYourHero => Exhausts && (Filter with { Trait = null }).SelectsUpgradesOnYourHero;
        /// <summary>The cost only chooses a scheme in play.</summary>
        public bool ChoosesScheme => Effect is null && Filter.SelectsSchemes;
        /// <summary>The cost only chooses a card in your discard pile.</summary>
        public bool ChoosesFromDiscard => Effect is null && !Filter.SelectsSchemes;
    }

    /// <summary>Pay the resources the top card of your Invocation deck shows, and bind that card.</summary>
    public sealed record InvocationTop : AbilityCostEffect;

    /// <summary>Discard from the encounter deck until a minion is discarded, and put it into play engaged with you.</summary>
    /// <remarks>Its entry opens responses, so the payment suspends; it is paid only as a whole cost.</remarks>
    public sealed record DiscardUntilMinionEngaged : AbilityCostEffect;

    /// <summary>Deal yourself one facedown encounter card.</summary>
    public sealed record DealEncounterToYou : AbilityCostEffect;

    /// <summary>Discard a campaign reward and remove its saved instance from the campaign.</summary>
    public sealed record ConsumeCampaignCard(AbilityCardSelection Card) : AbilityCostEffect;

    /// <summary>Remove a number of named counters the payer chooses, at least one.</summary>
    /// <remarks>
    /// rr:cost.9: "If a cost requires a number of game elements equal to 'any number' or 'up to' a
    /// given number, a minimum of one such game element is required to pay the cost."
    /// <paramref name="Count"/> is the printed ceiling (<c>upTo</c>) or none (<c>anyNumber</c>);
    /// the card never gives more than it holds. The payer defines the number while paying, and
    /// the payment then removes exactly that many.
    /// </remarks>
    /// <param name="Card">The card the counters leave.</param>
    /// <param name="Counter">The name of the counters.</param>
    /// <param name="Count">The printed range: up to a number, or any number.</param>
    public sealed record RemoveChosenCounters(AbilityCardSelection Card, string Counter, AbilityCostRange Count) : AbilityCostEffect
    {
        /// <summary>The removal this cost is once the payer has defined the number.</summary>
        public AbilityCounterEffect.RemoveCounters Of(long number) => new(Card, Counter, new AbilityNumber.Constant(number));
        /// <summary>The printed ceiling, or null when any number may be chosen.</summary>
        public long? Ceiling => Count is AbilityCostRange.UpTo upTo ? upTo.Count : null;
    }

    /// <summary>Spend a number of resources the payer chooses, at least one.</summary>
    /// <remarks>
    /// rr:cost.9: a cost of X is chosen by the payer, "a minimum of one". With a
    /// <paramref name="Resource"/> each is of that type (a <c>spend</c> of <c>anyNumber</c>);
    /// with none any type pays (a printed card cost of X, <c>spendX</c>).
    /// </remarks>
    public sealed record SpendChosen(char? Resource) : AbilityCostEffect
    {
        /// <summary>Whether a generated icon can count toward the chosen number.</summary>
        public bool Counts(char icon) => Resource is not { } resource || icon == resource || icon == Rules.Play.Resources.Wild;
        /// <summary>The icons a chosen number of this cost requires by type.</summary>
        public string Required(long x) => Resource is { } resource ? new string(resource, checked((int)x)) : string.Empty;
    }
}
