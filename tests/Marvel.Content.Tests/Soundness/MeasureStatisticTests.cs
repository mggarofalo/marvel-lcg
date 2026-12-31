using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What a measure reads of the cards a selection names: each statistic, over one card, several and none.</summary>
public sealed class MeasureStatisticTests
{
    private static readonly AbilityCardSelection This = new AbilityCardSelection.Bound(AbilityCardBinding.This);
    private static readonly AbilityCardSelection You = new AbilityCardSelection.Bound(AbilityCardBinding.You);

    [Fact]
    [Rule("rr:sustained-damage")]
    [Rule("rr:remaining-hit-points")]
    public void DamageAndRemainingHitPointsAreReadOfTheCardNamed()
    {
        // rr:remaining-hit-points: "the amount of damage that character can take before reaching
        // zero hit points".
        // Black Cat prints 2 hit points and Spider-Man 10.
        var (context, mover, identity) = Dealt();
        var evaluator = context.Evaluator();
        mover.TakeDamage(1);
        identity.TakeDamage(4);

        Assert.Equal(1, evaluator.Amount(Total(This, AbilityStatistics.Damage)));
        Assert.Equal(4, evaluator.Amount(Total(You, AbilityStatistics.Damage)));
        Assert.Equal(1, evaluator.Amount(Total(This, AbilityStatistics.RemainingHealth)));
        Assert.Equal(6, evaluator.Amount(Total(You, AbilityStatistics.RemainingHealth)));
    }

    [Fact]
    [Rule("rr:base-value")]
    public void APrintedValueIsTheBaseValueAndACurrentValueTakesItsModifiers()
    {
        // rr:base-value: "A defined value before modifiers are applied."
        var (context, mover, identity) = Dealt();
        var evaluator = context.Evaluator();
        var attack = AbilityStatistics.Current("attack");
        long printed = evaluator.Amount(Total(This, attack));
        context.World.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "attack", Amount: 3, Affects: mover.ObjectId));

        Assert.Equal(1, printed);
        Assert.Equal(4, evaluator.Amount(Total(This, attack)));
        Assert.Equal(1, evaluator.Amount(Total(This, new AbilityStatistic.Characteristic("attack", Base: true))));
        Assert.Equal(2, evaluator.Amount(Total(This, AbilityStatistics.Cost)));
        // An ally's printed hit points are read as an identity's are: the value is the card's, whatever its kind.
        Assert.Equal(2, evaluator.Amount(Total(This, AbilityStatistics.PrintedHealth)));
        Assert.Equal(10, evaluator.Amount(Total(You, AbilityStatistics.PrintedHealth)));
        identity.TakeDamage(3);
        Assert.Equal(10, evaluator.Amount(Total(You, AbilityStatistics.PrintedHealth)));
    }

    [Fact]
    [Rule("rr:non-numerical-variable")]
    public void AStatisticOverSeveralSelectedCardsIsTheirTotalAndOverNoCardZero()
    {
        // rr:non-numerical-variable: "If the variable is not defined ... treat that variable as
        // being equal to 0". The total over a set is our choice, as it is for countersOn.
        var (context, mover, identity) = Dealt();
        var evaluator = context.Evaluator();
        mover.TakeDamage(1);
        identity.TakeDamage(4);
        var characters = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally]));
        var nobody = new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Title = "Nobody" });

        Assert.Equal(2, context.Selectors().Every(characters).Count);
        Assert.Equal(5, evaluator.Amount(Total(characters, AbilityStatistics.Damage)));
        Assert.Equal(7, evaluator.Amount(Total(characters, AbilityStatistics.RemainingHealth)));
        Assert.Equal(12, evaluator.Amount(Total(characters, AbilityStatistics.PrintedHealth)));
        Assert.Equal(0, evaluator.Amount(Total(nobody, AbilityStatistics.Damage)));
        Assert.Equal(0, evaluator.Amount(Total(nobody, AbilityStatistics.Cost)));
    }

    [Fact]
    public void EverySelectionThatNamesASetIsTotalledAndAReferenceIsOneCard()
    {
        // The older sumPrintedCost totalled any selection. A union, a ranking and the older set
        // words still name sets; a reference names one card. Black Cat costs 2 and the identity prints no cost.
        var (context, mover, identity) = Dealt();
        var evaluator = context.Evaluator();
        mover.TakeDamage(1);
        identity.TakeDamage(4);
        var allies = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Ally]));
        var identities = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Hero, CardKind.AlterEgo]));
        var union = new AbilityCardSelection.Union([allies, identities]);
        var ranked = new AbilityCardSelection.Ranked(union, AbilityStatistics.Damage, Maximum: true);
        var area = new AbilityCardSelection.InPlayerArea(DeckType.AlliesArea, AbilityPlayer.You);

        Assert.Equal(5, evaluator.Amount(Total(union, AbilityStatistics.Damage)));
        Assert.Equal(2, evaluator.Amount(Total(union, AbilityStatistics.Cost)));
        Assert.Equal(4, evaluator.Amount(Total(ranked, AbilityStatistics.Damage)));
        Assert.Equal(context.Selectors().Every(area).Sum(card => card.Damage), evaluator.Amount(Total(area, AbilityStatistics.Damage)));
        Assert.Equal(1, evaluator.Amount(Total(This, AbilityStatistics.Damage)));
    }

    [Fact]
    public void ACurrentStatisticInALastingGrantStillRaisesAndThePowerInUseIsStillReadOnce()
    {
        // A lasting amount is closed data. The matching power of the character exhausted and a
        // receipt's recorded cards are read once, when the grant is made; a value that modifiers
        // or tokens change has no live relation here, and reading it once would be a guess.
        var (context, _, _) = Dealt();
        var exhausted = new AbilityCardSelection.Receipt(AbilityReceipt.Exhausted);

        Assert.Null(AbilityLastingAmount.Capture(Total(exhausted, AbilityStatistics.Current(BasicUse.InUse)), context));
        Assert.Null(AbilityLastingAmount.Capture(Total(exhausted, AbilityStatistics.Cards), context));
        Assert.Null(AbilityLastingAmount.Capture(Total(new AbilityCardSelection.Receipt(AbilityReceipt.Discarded), AbilityStatistics.Cost), context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityLastingAmount.Capture(Total(This, AbilityStatistics.Current("attack")), context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityLastingAmount.Capture(Total(This, AbilityStatistics.Damage), context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityLastingAmount.Capture(Total(This, AbilityStatistics.Cost), context));
        Assert.Throws<RulesNotImplementedException>(() => AbilityLastingAmount.Capture(Total(exhausted, AbilityStatistics.Current("attack")), context));
    }

    [Fact]
    public void AMeasureOfASelectionKeepsTheWordsOfTheValueItReplaces()
    {
        // A phrase reads the record and not the board, and the older words' phrases are unchanged.
        Assert.Equal("the damage on this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.Damage)));
        Assert.Equal("the threat on this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.Threat)));
        Assert.Equal("the remaining hit points on this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.RemainingHealth)));
        Assert.Equal("the starting hit points on this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.PrintedHealth)));
        Assert.Equal("the boost icons on this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.BoostIcons)));
        Assert.Equal("the attack of this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.Current("attack"))));
        Assert.Equal("the matching power of this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.Current(BasicUse.InUse))));
        Assert.Equal("the total printed cost of this card", AbilityValuePhrase.Amount(Total(This, AbilityStatistics.Cost)));
        Assert.Equal("the printed costs of the cards discarded this way",
            AbilityValuePhrase.Amount(Total(new AbilityCardSelection.Receipt(AbilityReceipt.Discarded), AbilityStatistics.Cost)));
    }

    [Fact]
    [Rule("rr:base-value")]
    public void AWrittenMeasureOverSelectedCardsReadsEachStatisticOfThem()
    {
        // The row's own spelling, lowered and evaluated: several cards are totalled (a reader of
        // the first card alone gives 1, 2 and 2), printed is the base value under a modifier
        // (rr:base-value: "before modifiers are applied"), and no card is 0.
        var (context, mover, identity) = Dealt();
        var evaluator = context.Evaluator();
        mover.TakeDamage(1);
        identity.TakeDamage(4);
        context.World.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "attack", Amount: 3, Affects: mover.ObjectId));
        const string characters = """{"select":{"kind":["hero","alterEgo","ally"]}}""";
        long Read(string measure) => evaluator.Amount(Lower("{\"measure\":" + measure + "}"));

        Assert.Equal(5, Read("{\"of\":" + characters + ",\"total\":\"damage\"}"));
        Assert.Equal(7, Read("{\"of\":" + characters + ",\"total\":\"remainingHealth\"}"));
        Assert.Equal(12, Read("{\"of\":" + characters + ",\"total\":\"health\",\"printed\":\"true\"}"));
        Assert.Equal(2, Read("{\"of\":" + characters + "}"));
        Assert.Equal(4, Read("""{"of":"this","total":"attack"}"""));
        Assert.Equal(1, Read("""{"of":"this","total":"attack","printed":"true"}"""));
        Assert.Equal(5, Read("""{"of":{"union":[{"select":{"kind":"ally"}},{"select":{"kind":["hero","alterEgo"]}}]},"total":"damage"}"""));
        Assert.Equal(0, Read("""{"of":{"select":{"title":"Nobody"}},"total":"damage"}"""));
        Assert.Equal(0, Read("""{"of":{"select":{"title":"Nobody"}},"total":"cost"}"""));
    }

    private static AbilityNumber.Measure Total(AbilityCardSelection cards, AbilityStatistic statistic) =>
        AbilityStatistics.Total(cards, statistic);

    private static AbilityNumber Lower(string amount) => MeasureSelectionLoweringTests.Lower(amount);

    internal static (AbilityAdmissionContext Context, Card Mover, Card Identity) Dealt()
    {
        var runner = AuthoredCards.Runner();
        var scene = SoundnessScenes.Deal("dealt", runner);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: mover.ObjectId, Player: 0);
        var query = new AbilityQueryContext(scene.World, mover, occurrence, 0, mover.Incarnation, null, null, null, []);
        var expressions = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty, -1, false, null);
        return (new AbilityAdmissionContext(AuthoredCards.Program, runner, expressions, new AbilityReachabilityContext(), Power: null),
            mover, scene.World.Seats[0].IdentityCard);
    }
}
