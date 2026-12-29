using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What a character gets for one attack, thwart or use of a basic power is its statistic for that long.</summary>
public sealed class BasicPowerStatisticTests
{
    private const string Use = """{"event":"WhenBasicPowerInitiated","timing":"Interrupt","actor":"you","player":"you"}""";
    private const string InUse = """{"grant":{"card":"you","keyword":"basicPower","amount":2,"during":"basicPower"}}""";

    // Two upgrades in play carry the abilities under test; their printed text is not used.
    private const string Bonus = "16011";
    private const string Other = "16008";

    private static AbilityRunner Synthetic(string effect, string? second = null, string trigger = Use) =>
        new(AbilityCatalog.Parse($$$"""
        {"cards":[{"card":"{{{Bonus}}}","abilities":[{"trigger":{{{trigger}}},"effect":{{{effect}}}}]}
        {{{(second is null ? "" : $",{{\"card\":\"{Other}\",\"abilities\":[{second}]}}")}}}]}
        """));

    private static void Modify(World world, Card card, string field, long amount) =>
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect,
            Kind: field, Amount: amount, Card: card.ObjectId, Affects: card.ObjectId));

    private static long Read(World world, Card card, string field) =>
        StateFields.Modified(world, card, field, world.Facts, world.Players);

    private static Card Scheme(World world, bool assault)
    {
        var main = GrootBoards.MainScheme(world);
        main.PlaceTokens("k_threat", 20);
        if (assault) Modify(world, main, "assault", 1);
        return main;
    }

    private static long Removed(Card scheme) => 20 - scheme.Tokens.GetValueOrDefault("k_threat");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:assault.1")]
    [Rule("rr:modifiers.6")]
    public void EntanglingVinesAddsToThwartAndSoNotToAThwartMadeWithAttack(bool assault)
    {
        // 16008: "Groot gets +2 THW for that thwart." rr:modifiers.6: an ability that causes a
        // character to "get" a statistic "modifies the character's statistic while it is
        // active". rr:assault.1: "a character must use its ATK instead of its THW when thwarting
        // that scheme", so the THW it got is not what that thwart is made with.
        // ruling:ab18aeca6ae4f2e1, of a THW bonus on such a thwart: "the additional THW wouldn't
        // have any effect on her removed threat, because Assault uses her ATK".
        var world = GrootBoards.Board();
        var groot = GrootBoards.Groot(world);
        GrootBoards.Grow(groot, 1);
        Modify(world, groot, "attack", 3);
        var vines = GrootBoards.InPlay(world, Other, DeckType.UpgradesArea);
        var main = Scheme(world, assault);
        long made = Read(world, groot, assault ? "attack" : "thwart");

        BasicThwartPowers.BasicThwart(world, world.Facts, 0, main, []);
        GrootBoards.Drive(world, GrootBoards.Take(vines));

        Assert.False(vines.Ready);
        Assert.Equal(made + (assault ? 0 : 2), Removed(main));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:assault.3")]
    public void TheBasicPowerInUseIsAttackWhenThwartingASchemeWithAssault(bool assault)
    {
        // "Abilities that increase a character's 'basic power' can be used to increase that
        // character's ATK when that character thwarts a scheme with assault."
        var world = GrootBoards.Board();
        world.Abilities = Synthetic(InUse);
        var groot = GrootBoards.Groot(world);
        Modify(world, groot, "attack", 3);
        var bonus = GrootBoards.InPlay(world, Bonus, DeckType.UpgradesArea);
        var main = Scheme(world, assault);
        long made = Read(world, groot, assault ? "attack" : "thwart");

        BasicThwartPowers.BasicThwart(world, world.Facts, 0, main, []);
        GrootBoards.Drive(world, GrootBoards.Take(bonus));

        Assert.Equal(made + 2, Removed(main));
        Assert.Equal(made, Read(world, groot, assault ? "attack" : "thwart"));
        Assert.DoesNotContain(world.Effects.Registered, effect => effect.Activity is not null);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:modifiers.6")]
    public void WhatWasAddedToThePowerInUseFollowsAThwartThatIsThenMadeWithAttack(bool bonusFirst)
    {
        // ruling:9cfb9119e5c7f0d7: such an interrupt "boosts the stat currently being used to
        // perform the associated action". 04139 has a character use ATK for a thwart already
        // begun; the +2 is added to that thwart in either order the player takes the two.
        var world = GrootBoards.Board();
        world.Abilities = Synthetic(InUse, """
            {"trigger":{"event":"WhenCharacterThwarts","timing":"Interrupt","actor":"you","player":"you"},
             "effect":{"useAttackForThwart":"trigger"}}
            """);
        var groot = GrootBoards.Groot(world);
        Modify(world, groot, "attack", 3);
        var bonus = GrootBoards.InPlay(world, Bonus, DeckType.UpgradesArea);
        var substitute = GrootBoards.InPlay(world, Other, DeckType.UpgradesArea);
        var main = Scheme(world, assault: false);
        long attack = Read(world, groot, "attack");
        long thwart = Read(world, groot, "thwart");
        Assert.NotEqual(attack, thwart);
        var order = new Queue<Card>(bonusFirst ? [bonus, substitute] : [substitute, bonus]);
        var read = new List<(long Attack, long Thwart)>();

        BasicThwartPowers.BasicThwart(world, world.Facts, 0, main, []);
        GrootBoards.Drive(world, prompt =>
        {
            read.Add((Read(world, groot, "attack"), Read(world, groot, "thwart")));
            return order.Count > 0 ? GrootBoards.Take(order.Dequeue())(prompt) : null;
        });

        Assert.Empty(order);
        // Between the two the +2 sits on the statistic then in use; after both, on ATK.
        Assert.Equal(bonusFirst ? (attack, thwart + 2) : (attack, thwart), read[1]);
        Assert.Equal(attack + 2, Removed(main));
        Assert.Equal((attack, thwart), (Read(world, groot, "attack"), Read(world, groot, "thwart")));
    }

    [Fact]
    [Rule("rr:modifiers.4")]
    public void TeamworkIsAddedBeforeTheStatisticIsFlooredAtZero()
    {
        // "After all active modifiers have been applied, if a value is below zero, it is
        // treated as zero." 06032 adds the ally's THW to the hero's THW, so a hero at 1 below
        // zero thwarts for the ally's THW less 1.
        var world = GrootBoards.Board();
        var hero = GrootBoards.Groot(world);
        var teamwork = GrootBoards.Hand(world, "06032");
        var ally = GrootBoards.InPlay(world, "01002", DeckType.AlliesArea);
        Modify(world, ally, "thwart", 3 - Read(world, ally, "thwart"));
        Modify(world, hero, "thwart", -(Read(world, hero, "thwart") + 1));
        Assert.Equal(0, Read(world, hero, "thwart"));
        var main = Scheme(world, assault: false);

        BasicThwartPowers.BasicThwart(world, world.Facts, 0, main, []);
        GrootBoards.Drive(world, prompt => prompt.Affordances.FirstOrDefault(offer => offer.AnchorId == teamwork.ObjectId) is { } offer
            ? new Decision(offer.Id, [ally.ObjectId]) : null);

        Assert.False(ally.Ready);
        Assert.Equal(2, Removed(main));
        Assert.Equal(0, ally.Damage);
    }

    [Fact]
    public void RocketRaccoonAnswersAnyAttackHeMakesOnAMinion()
    {
        // 16019: "When Rocket Raccoon attacks a minion": the printed condition names no basic power.
        var trigger = AuthoredCards.Program.Abilities.Single(found => found.Card == "16019"
            && found.Address.Path == "effect" && found.Trigger.Event == Steps.AttackInitiated).Trigger;

        Assert.Null(trigger.Source);
    }

    [Fact]
    [Rule("rr:resolve.1")]
    public void AnAmountThatComesToZeroMakesNoModifierAndTheNextSentenceStillResolves()
    {
        // Nothing was discarded this way, so the measure is 0 and nothing is applied
        // (rr:resolve.1: "An effect is resolved when it is applied to the game state"); the
        // sentence after it resolves all the same. Making no modifier of a computed 0 is ours.
        const string Zero = """{"grant":{"card":"you","keyword":"basicPower","amount":{"measure":{"of":"discarded","total":"boostIcons"}},"during":"basicPower"}}""";
        const string Draw = """{"draw":{"player":"you","count":1}}""";
        var world = GrootBoards.Board();
        world.Abilities = Synthetic($$"""{"seq":[{{Zero}},{{Draw}}]}""", $$"""{"trigger":{{Use}},"effect":{{Draw}} }""");
        var groot = GrootBoards.Groot(world);
        var bonus = GrootBoards.InPlay(world, Bonus, DeckType.UpgradesArea);
        var later = GrootBoards.InPlay(world, Other, DeckType.UpgradesArea);
        var villain = GrootBoards.Villain(world);
        long attack = Read(world, groot, "attack");
        int hand = world.Seats[0].Hand.Cards.Count;
        int held = -1;

        BasicPowers.BasicAttack(world, world.Facts, 0, villain, []);
        GrootBoards.Drive(world, prompt =>
        {
            if (GrootBoards.Take(bonus)(prompt) is { } first) return first;
            // The attack is still in progress here: what it holds is read before it ends.
            held = world.Effects.Registered.Count(effect => effect.Activity is not null);
            return GrootBoards.Take(later)(prompt);
        });

        Assert.Equal(0, held);
        Assert.Equal(attack, villain.Damage);
        Assert.Equal(hand + 2, world.Seats[0].Hand.Cards.Count);
    }

    [Theory]
    [InlineData(InUse, """{"event":"WhenAttackInitiated","timing":"Interrupt","actor":"you"}""", "must answer a use of one")]
    [InlineData(InUse, """{"event":"WhenAttackEnds","timing":"Response","actor":"you"}""", "must answer a use of one")]
    [InlineData(InUse, """{"event":"WhenActionTriggered","timing":"Action","subject":"this"}""", "must answer a use of one")]
    [InlineData("""{"grant":{"card":"you","keyword":"basicPower","amount":2,"during":"attack"}}""", Use, "expected 'during' to be 'basicPower'")]
    [InlineData("""{"grant":{"keyword":"overkill","during":"basicPower"}}""", Use, "names the card that gets it")]
    [InlineData("""{"grant":{"card":"you","keyword":"attack","amount":"exhaustedAllyPower","during":"attack"}}""", Use, "selected ally cost")]
    [InlineData("""{"grant":{"card":"you","keyword":"attack","amount":"someOtherWord","during":"attack"}}""", Use, "expected a number")]
    [InlineData("""{"boostBasicUse":2}""", Use, "boostBasicUse")]
    public void ARowThatCannotHaveItsUseIsRefusedWhenTheBookLoads(string effect, string trigger, string says)
    {
        var failure = Assert.ThrowsAny<Exception>(() => Synthetic(effect, trigger: trigger));

        Assert.True(failure is AbilityException or RulesNotImplementedException, failure.GetType().Name);
        Assert.Contains(says, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"event":"WhenAttackInitiated","source":"basicPower","timing":"Interrupt","actor":"you"}""")]
    [InlineData("""{"event":"WhenCharacterThwarts","source":"basicPower","timing":"Interrupt","actor":"you"}""")]
    [InlineData(Use)]
    public void ARowAnsweringAUseOfABasicPowerMayNameThePowerInUse(string trigger)
    {
        var runner = Synthetic(InUse, trigger: trigger);

        Assert.NotNull(runner);
    }
}
