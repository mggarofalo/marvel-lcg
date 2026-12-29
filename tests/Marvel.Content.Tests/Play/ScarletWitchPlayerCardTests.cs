using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.ScarletWitchBoards;

namespace Marvel.Content.Tests.Play;

// Actual production rows on synthetic boards; no public pack admission.
public sealed class ScarletWitchPlayerCardTests
{
    private const string ChaosMagic = "15003";
    private const string Quicksilver = "15002";
    private const string Agatha = "15007";
    private const string TurnTheTide = "15015";
    private const string LastStand = "15029";
    private const string MagicalSuspension = "15026";
    private const string CrisisAverted = "15012";
    private const string SideScheme = "01125";
    private const string Ally = "01058";
    private const string StrengthInNumbers = "03017";
    private const string SpeedCyclone = "14006";

    [Fact]
    [Rule("rr:encounter-deck.1")]
    public void AgathaAddsOneLookedAtCardAndOrdersTheRestOntoTheDeckBottom()
    {
        // rr:encounter-deck.1 is the encounter-deck form of the same principle:
        // a deck's order changes only when an ability instructs it, here Agatha's
        // "place the rest on the bottom of your deck in any order".
        var runner = AuthoredCards.Runner();
        var world = Board(AlterEgo);
        var agatha = InPlay(world, Agatha, DeckType.SupportsArea);
        var deck = world.Seats[0].Deck;
        var top = deck.Cards.Reverse().Take(3).ToArray();
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == agatha.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var look = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(top.Select(card => card.ObjectId).Order(), look.Affordances.Select(offer => offer.AnchorId).Order());
        Sequence.Answer(world, world.Facts, runner, look, Decision.Take(top[1].ObjectId), []);
        var order = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(Question.Order, order.Asking);
        var offer = Assert.Single(order.Affordances);
        Assert.Equal(new[] { top[0].ObjectId, top[2].ObjectId }.Order(), offer.Targets!.Legal.Order());
        Sequence.Answer(world, world.Facts, runner, order,
            Decision.Take(offer.Id) with { Targets = [top[2].ObjectId, top[0].ObjectId] }, []);
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Contains(top[1], world.Seats[0].Hand.Cards);
        // Top to bottom: the first named card sits above the last, which is the bottom card.
        Assert.Equal([top[0], top[2]], deck.Cards.Take(2));
        Assert.False(agatha.Ready);
    }

    [Fact]
    [Rule("rr:encounter-deck.1")]
    public void AgathaWithOneRemainingCardPlacesItWithoutAnOrderChoice()
    {
        // rr:encounter-deck.1: order changes only as the ability instructs; one
        // remaining card has a single order.
        var runner = AuthoredCards.Runner();
        var world = Board(AlterEgo);
        var agatha = InPlay(world, Agatha, DeckType.SupportsArea);
        var deck = world.Seats[0].Deck;
        foreach (var extra in deck.Cards.Take(deck.Cards.Count - 2).ToArray())
            World.MoveToTop(extra, world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        var top = deck.Cards.Reverse().ToArray();
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == agatha.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var look = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal(2, look.Affordances.Count);
        Sequence.Answer(world, world.Facts, runner, look, Decision.Take(top[0].ObjectId), []);
        Assert.Null(Sequence.Work(world, world.Facts, runner, []));
        Assert.Equal([top[1]], deck.Cards);
    }

    [Fact]
    [Rule("rr:ignore.1")]
    public void ChaosMagicPlaysAnAllyForFreeAndDiscardsItsPrintedCost()
    {
        // rr:ignore.1: "no resources are paid for that card", so Magical
        // Suspension's increase does not apply to the free play.
        var runner = AuthoredCards.Runner();
        var world = Board();
        world.CreateCard(MagicalSuspension, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0),
            host: world.Seats[0].IdentityCard.ObjectId));
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        var pietro = world.CreateCard(Quicksilver, world.Seats[0].Hand);
        var energy = world.CreateCard(Energy, world.Seats[0].Hand);
        int encounter = world.AreaOf(DeckType.EncounterDeck).Cards.Count;
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
        // Chaos Magic itself costs 0 + 1 under Magical Suspension.
        runner.ExecuteAction(world, new PlayerAction(action, [energy.ObjectId], []));
        var choice = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        var play = Assert.Single(choice.Affordances, offer => offer.AnchorId == pietro.ObjectId);
        Assert.Equal("0", Assert.Single(play.Costs!).Cost);
        Assert.StartsWith("Played ignoring its resource cost; then discard 4 encounter cards", play.Description);
        Sequence.Answer(world, world.Facts, runner, choice, Decision.Take(play.Id), []);
        Drive(world, runner, _ => null);
        Assert.Equal(DeckType.AlliesArea, pietro.Area.Type);
        Assert.Equal(encounter - 4, world.AreaOf(DeckType.EncounterDeck).Cards.Count);
        Assert.Equal(DeckType.DiscardPile, chaos.Area.Type);
    }

    [Fact]
    [Rule("rr:ignore.1")]
    public void ChaosMagicPlaysAPaidConditionEventWithNothingPaid()
    {
        // rr:ignore.1: the card "is considered to have been played with zero
        // resources paid for its cost", so Crisis Averted's mental branch is off.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 8);
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        var crisis = world.CreateCard(CrisisAverted, world.Seats[0].Hand);
        int encounter = world.AreaOf(DeckType.EncounterDeck).Cards.Count;
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var choice = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        var play = Assert.Single(choice.Affordances, offer => offer.AnchorId == crisis.ObjectId);
        Sequence.Answer(world, world.Facts, runner, choice, Decision.Take(play.Id), []);
        Drive(world, runner, _ => null);
        Assert.Equal(2, main.Tokens["k_threat"]);
        Assert.Equal(encounter - 3, world.AreaOf(DeckType.EncounterDeck).Cards.Count);
        Assert.Equal(DeckType.DiscardPile, crisis.Area.Type);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    public void CrisisAvertedRemovesSixThreatWheneverItCanBePlayed(bool crisis, bool mental)
    {
        // 15012: "Remove 6 threat from the main scheme. If you paid for this card using a mental
        // resource, this thwart ignores the crisis icon." rr:ignore: the icon is treated "as not
        // being in effect or present while that ability is resolving."
        var runner = AuthoredCards.Runner();
        var world = Board();
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 8);
        if (crisis) world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
        var averted = world.CreateCard(CrisisAverted, world.Seats[0].Hand);
        var paid = new[] { Energy, mental ? "01089" : "01090" }.Select(resource => world.CreateCard(resource, world.Seats[0].Hand)).ToList();
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == averted.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [.. paid.Select(card => card.ObjectId)], []));
        Drive(world, runner, _ => null);
        Assert.Equal(2, main.Tokens["k_threat"]);
        Assert.Equal(DeckType.DiscardPile, averted.Area.Type);
    }

    [Fact]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:event.3")]
    public void CrisisAvertedPaidWithoutAMentalResourceIsRefusedWhileACrisisIconBindsTheMainScheme()
    {
        // rr:event.3: "An event card cannot be played if it requires one or more targets and
        // does not have at least one valid target." Without a mental resource the thwart does not
        // ignore the icon, so that payment is refused and nothing is spent.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 8);
        world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
        var averted = world.CreateCard(CrisisAverted, world.Seats[0].Hand);
        var paid = new[] { Energy, "01090", "01089" }.Select(resource => world.CreateCard(resource, world.Seats[0].Hand)).ToList();
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == averted.ObjectId);
        Assert.ThrowsAny<Exception>(() => runner.ExecuteAction(world, new PlayerAction(action, [paid[0].ObjectId, paid[1].ObjectId], [])));
        Assert.Equal(8, main.Tokens["k_threat"]);
        Assert.Same(world.Seats[0].Hand, averted.Area);
        Assert.All(paid, card => Assert.Same(world.Seats[0].Hand, card.Area));
    }

    [Fact]
    [Rule("rr:ignore.1")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:event.3")]
    public void ChaosMagicDoesNotOfferCrisisAvertedWhileACrisisIconBindsTheMainScheme()
    {
        // rr:ignore.1: played "with zero resources paid for its cost", so no mental resource was
        // paid and the thwart does not ignore the icon. rr:crisis-icon.1 then leaves the event's
        // only target invalid, and rr:event.3: "An event card cannot be played if it requires
        // one or more targets and does not have at least one valid target."
        var runner = AuthoredCards.Runner();
        var world = Board();
        world.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 8);
        world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        var averted = world.CreateCard(CrisisAverted, world.Seats[0].Hand);
        // Hex Bolt is an event Chaos Magic can play here, so the choice is asked.
        var bolt = world.CreateCard("15004", world.Seats[0].Hand);
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var choice = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        Assert.Contains(choice.Affordances, option => option.AnchorId == bolt.ObjectId);
        Assert.DoesNotContain(choice.Affordances, option => option.AnchorId == averted.ObjectId);
        Assert.Same(world.Seats[0].Hand, averted.Area);
        Assert.Equal(8, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
    }

    [Fact]
    [Rule("rr:ignore.1")]
    [Rule("rr:cost.5")]
    public void ChaosMagicPaysAnEventsArrowCostAndNoResources()
    {
        // rr:ignore.1: "no resources are paid for that card"; the arrow cost of
        // Strength In Numbers (03017), "Exhaust any number of allies you control",
        // is not a resource cost and is still paid (rr:cost.5). Its printed cost is 0,
        // so Chaos Magic discards no encounter cards.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var daredevil = InPlay(world, Ally, DeckType.AlliesArea);
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        var strength = world.CreateCard(StrengthInNumbers, world.Seats[0].Hand);
        var energy = world.CreateCard(Energy, world.Seats[0].Hand);
        int encounter = world.AreaOf(DeckType.EncounterDeck).Cards.Count;
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var choice = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        var play = Assert.Single(choice.Affordances, offer => offer.AnchorId == strength.ObjectId);
        Assert.Equal("0", Assert.Single(play.Costs!).Cost);
        Assert.Contains(daredevil.ObjectId, play.Targets!.Legal);
        Sequence.Answer(world, world.Facts, runner, choice,
            Decision.Take(play.Id) with { Targets = [daredevil.ObjectId] }, []);
        Drive(world, runner, _ => null);
        Assert.False(daredevil.Ready);
        Assert.Equal(DeckType.DiscardPile, strength.Area.Type);
        Assert.Equal(DeckType.HandsArea, energy.Area.Type);
        Assert.Equal(2, world.Seats[0].Hand.Cards.Count);
        Assert.Equal(encounter, world.AreaOf(DeckType.EncounterDeck).Cards.Count);
    }

    [Fact]
    [Rule("rr:ignore.1")]
    [Rule("rr:non-numerical-variable.1")]
    public void ChaosMagicRaisesForAnEventWhoseCostDefinesX()
    {
        // rr:non-numerical-variable.1: "the value of X is defined by card ability or
        // player choice"; rr:ignore.1: "no resources are paid". Which defines Speed
        // Cyclone's X when its cost is ignored is not decided, so the offer raises.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        world.CreateCard(SpeedCyclone, world.Seats[0].Hand);
        var error = Assert.Throws<RulesNotImplementedException>(() =>
        {
            var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
            runner.ExecuteAction(world, new PlayerAction(action, [], []));
            Sequence.Work(world, world.Facts, runner, []);
        });
        Assert.Contains("14006", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(9, false)]
    [Rule("rr:response.1")]
    public void TurnTheTideAnswersAHeroThwartThatClearsAScheme(int threat, bool cleared)
    {
        // rr:response.1: a response "may be triggered immediately after that
        // triggering condition becomes true"; the condition is the hero's thwart
        // removing all threat (ruling 2f5ce668fd00dbb2).
        var runner = AuthoredCards.Runner();
        var world = Board();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var scheme = world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea));
        scheme.PlaceTokens("k_threat", threat);
        var tide = world.CreateCard(TurnTheTide, world.Seats[0].Hand);
        BasicPowers.BasicThwart(world, world.Facts, 0, scheme, []);
        var offered = new List<int>();
        Drive(world, runner, prompt =>
        {
            if (prompt.Affordances.FirstOrDefault(offer => offer.AnchorId == tide.ObjectId) is { } response)
            {
                offered.Add(response.Id);
                return Decision.Take(response.Id);
            }
            return prompt.Affordances.FirstOrDefault(offer => offer.AnchorId == villain.ObjectId) is { } target
                ? Decision.Take(target.Id) : null;
        });
        Assert.Equal(cleared ? 1 : 0, offered.Count);
        Assert.Equal(cleared ? 3 : 0, villain.Damage);
    }

    [Fact]
    [Rule("rr:delayed-effect.1")]
    public void LastStandBoostsTheAllyAttackThenDiscardsTheAlly()
    {
        // rr:delayed-effect.1: a delayed effect resolves "immediately after" its
        // timing point "and before responses"; ruling 01d17bfed5e5dad8 puts the
        // discard before consequential damage.
        var runner = AuthoredCards.Runner();
        var world = Board();
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var ally = InPlay(world, Ally, DeckType.AlliesArea);
        var stand = world.CreateCard(LastStand, world.Seats[0].Hand);
        long attack = world.Facts.PrintedValue(Ally, "ATK", world.Players);
        AllyBasicPowers.AllyPower(world, world.Facts, ally, villain, BasicPowers.AttackVerb, []);
        int taken = 0;
        Drive(world, runner, prompt =>
        {
            if (prompt.Affordances.FirstOrDefault(offer => offer.AnchorId == stand.ObjectId) is not { } play) return null;
            taken++;
            return Decision.Take(play.Id);
        });
        Assert.Equal(1, taken);
        Assert.Equal(attack + 3, villain.Damage);
        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal(0, ally.Damage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [Rule("rr:team-up")]
    [Rule("rr:cancel")]
    [Rule("rr:then")]
    public void OrderAndChaosCancelsAnyPlayersRevealedTreacheryThenDamagesTheVillain(int revealer)
    {
        // 15018: "Hero Interrupt: When a treachery card is revealed from the encounter
        // deck, cancel its "When Revealed" effects, then deal 2 damage to the villain."
        // Quicksilver (15002) satisfies the team-up. No player restriction is printed,
        // so the other player's reveal qualifies. "I'm Tough" (01105) would toughen Rhino.
        var world = Board(players: 2);
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        InPlay(world, "15002", DeckType.AlliesArea);
        var order = world.CreateCard("15018", world.Seats[0].Hand);
        var payment = world.CreateCard(Energy, world.Seats[0].Hand);
        var treachery = world.CreateCard("01105", world.AreaOf(DeckType.EncounterDeck));
        Deal.EncounterCard(world, treachery, revealer, "Order and Chaos test deal", []);
        world.Agenda.Add(new PhaseStep(new RevealStageOperation(RevealStageKind.RevealEncounterCards), 1, 4, Plan: true));

        Drive(world, runner, prompt => OfferOn(prompt, order) is { } play
            ? Decision.Take(play.Id, [], [payment.ObjectId]) : null);

        Assert.Equal(2, villain.Damage);
        Assert.False(Statuses.Has(world, villain, Statuses.Tough));
        Assert.Equal(DeckType.DiscardPile, order.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, treachery.Area.Type);
    }

    [Theory]
    [InlineData(true, "B")]
    [InlineData(false, "")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:initiating-abilities.step.5")]
    public void CrisisAvertedOfferRequiresAMentalDeclarationWhileACrisisBlocksTheMainScheme(bool crisis, string required)
    {
        // 15012: "Remove 6 threat from the main scheme. If you paid for this card
        // using a mental resource, this thwart ignores the crisis icon." While a crisis
        // icon is in play only a payment including a mental resource leaves the thwart
        // anything to do, so the offer requires one; without a crisis any payment does.
        var runner = AuthoredCards.Runner();
        var world = Board();
        world.TheCardIn(DeckType.MainSchemesArea)!.PlaceTokens("k_threat", 8);
        if (crisis) world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)).PlaceTokens("k_threat", 2);
        var averted = world.CreateCard(CrisisAverted, world.Seats[0].Hand);
        foreach (string resource in new[] { Energy, "01089", "01090" }) world.CreateCard(resource, world.Seats[0].Hand);
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == averted.ObjectId);
        var price = Assert.Single(runner.Describe(world, action).CostOptions);
        Assert.True(price.DeclarationSensitive);
        Assert.Equal(required, string.Concat(price.Rule ?? []));
    }

    [Fact]
    [Rule("rr:requirement-resources.2")]
    public void ChaosMagicDoesNotOfferACardWithAResourceRequirement()
    {
        // rr:requirement-resources.2: "A card with the requirement keyword cannot be
        // played 'ignoring its resource cost' because the required resources cannot be
        // paid for it." No admitted card prints a requirement, so this catalog gives
        // the Quicksilver ally one.
        var printed = System.Text.Json.Nodes.JsonNode.Parse(
            File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")))!;
        var quicksilver = printed["cards"]!.AsArray().Single(card => (string?)card!["card_id"] == Quicksilver)!;
        quicksilver["attributes"]!["Requirement"] = "R";
        var runner = AuthoredCards.Runner();
        var world = Board(cards: CardCatalog.Parse(printed.ToJsonString()));
        var chaos = world.CreateCard(ChaosMagic, world.Seats[0].Hand);
        var pietro = world.CreateCard(Quicksilver, world.Seats[0].Hand);
        var ally = world.CreateCard(Ally, world.Seats[0].Hand);
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == chaos.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        var choice = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, []));
        Assert.Contains(choice.Affordances, offer => offer.AnchorId == ally.ObjectId);
        Assert.DoesNotContain(choice.Affordances, offer => offer.AnchorId == pietro.ObjectId);
    }
}
