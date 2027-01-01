using System.Text.Json;
using System.Text.RegularExpressions;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The one effect that attaches cards: to a card the ability names, or each where its own row says.</summary>
public sealed class AttachEffectTests : CoreCardTestBase
{
    private const string Luger = "04132";
    private const string RedSkull = "04125";
    private const string LugerPhrase = """{"select":{"title":"Red Skull"}}""";

    [Fact]
    [Rule("rr:attach-to.3.1")]
    public void AHostTheAbilityNamesReplacesTheCardsOwnPhrase()
    {
        // "If an ability attaches a card to a specific game element, ignore the attached card's
        // 'attach to' instruction, if any." Synthetic: the Luger prints "Attach to Red Skull",
        // and this Boost names the resolving player's identity instead.
        var runner = Book(Luger, LugerPhrase, "Boost", """{"attach":{"cards":"this","to":"you"}}""");
        var (world, villain, luger) = Boosting(runner);

        runner.ExecuteBoost(world, luger, 0);

        Assert.Equal(world.Seats[0].IdentityCard.ObjectId, luger.Area.Host);
        Assert.NotEqual(villain.ObjectId, luger.Area.Host);
    }

    [Theory]
    [Rule("rr:permanent.5")]
    [Rule("rr:attach-to.3")]
    [InlineData(true)]
    [InlineData(false)]
    public void WithNoHostNamedTheCardResolvesItsOwnPhrase(bool hostInPlay)
    {
        // 04132 Red Skull's Luger, as shipped: "Boost: Attach to Red Skull." The Boost repeats
        // the card's phrase, so it names no host. rr:attach-to.3: a card whose check does not
        // pass "is not able to be attached, so it remains in its prior state or game area."
        var runner = AuthoredCards.Runner();
        var (world, villain, luger) = Boosting(runner, hostInPlay ? RedSkull : "01094");

        var events = runner.ExecuteBoost(world, luger, 0).Events.ToList();

        if (hostInPlay)
        {
            Assert.Equal(villain.ObjectId, luger.Area.Host);
            Assert.Equal(DeckType.UpgradesArea, luger.Area.Type);
            // It entered play through the entry procedure, and was not revealed.
            Assert.Contains(events, happened => happened is Marvel.Rules.Events.CardAttached attached
                && attached.Card == luger.ObjectId && attached.Host == villain.ObjectId);
        }
        else
        {
            Assert.Equal(DeckType.BoostingArea, luger.Area.Type);
            Assert.DoesNotContain(events, happened => happened is Marvel.Rules.Events.CardAttached);
        }
    }

    [Fact]
    [Rule("rr:reveal.1")]
    [Rule("rr:attach-to")]
    public void ArmoredRhinoSuitIsAttachedAsItEntersPlayNotByAnAbility()
    {
        // 01098: "Attach to Rhino." rr:attach-to: "it must be attached to … the specified game
        // element as it enters play." Entering play alone attaches it, with no When Revealed
        // ability resolving, as its siblings 01099 and 01100 are.
        var world = Hero("01001a");
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        var rhino = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var suit = world.CreateCard("01098", world.AreaOf(DeckType.RevealingArea));

        Assert.Equal([rhino.ObjectId], runner.AttachmentTargets(world, suit, 0));
        Reveal.Resolve(world, Cards, suit, 0, []);

        Assert.Equal(rhino.ObjectId, suit.Area.Host);
        Assert.DoesNotContain(AuthoredCards.Program.Abilities,
            ability => ability.Card == "01098" && ability.Trigger.Timing == AbilityType.WhenRevealed);
    }

    [Fact]
    [Rule("rr:upgrade.3")]
    public void AttachingAnUpgradeByAnEffectRaisesRatherThanPassItBy()
    {
        // rr:upgrade.3 lets an upgrade be attached to a card; no path here attaches one by an effect.
        var runner = Book(Luger, LugerPhrase, "Boost",
            """{"attach":{"cards":{"select":{"kind":"upgrade"}},"to":"theVillain"}}""");
        var (world, _, luger) = Boosting(runner);
        world.CreateCard("01057", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));

        Assert.Contains("rr:upgrade.3", Assert.Throws<RulesNotImplementedException>(
            () => runner.ExecuteBoost(world, luger, 0)).Message);
    }

    [Fact]
    [Rule("rr:first-player.1")]
    public void SeveralCardsThePhraseAllowsRaiseOffTheRevealPath()
    {
        // "the first player selects among the eligible options"; only a reveal asks that.
        var runner = Book(Luger, """{"select":{"kind":"minion"}}""", "Boost", """{"attach":{"cards":"this"}}""");
        var (world, _, luger) = Boosting(runner);
        var engaged = world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0));
        world.CreateCard("04027", engaged);
        world.CreateCard("04027", engaged);

        Assert.Contains("rr:first-player.1", Assert.Throws<RulesNotImplementedException>(
            () => runner.ExecuteBoost(world, luger, 0)).Message);
    }

    [Fact]
    [Rule("rr:attach-to.3")]
    public void AdmissionAnswersWhetherAnyCardSelectedCanBeAttached()
    {
        // A card whose check does not pass "is not able to be attached": an ally is no
        // attachment, and no card is attached to a host that has left play.
        var effect = new AbilityEffect.Attach(
            new AbilityCardSelection.Filtered(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDiscardPile] }),
            new AbilityCardSelection.Query(AbilityCardQuery.Villain));
        var world = Hero("01001a");
        var source = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var pile = world.AreaOf(DeckType.EncounterDiscardPile);
        world.CreateCard("01066", pile);
        var scope = Scope(world, source);

        Assert.False(AbilityAttachmentExecution.AttachesAny(effect, scope));
        world.CreateCard("01099", pile);
        Assert.True(AbilityAttachmentExecution.AttachesAny(effect, scope));
        World.MoveToTop(source, world.AreaOf(DeckType.RemovedArea));
        Assert.False(AbilityAttachmentExecution.AttachesAny(effect, scope));
    }

    [Theory]
    [Rule("rr:attach-to.1")]
    [InlineData("""{"attach":{"cards":"this","to":{"select":{"in":"encounterDiscardPile","kind":"minion"}}}}""", true, "rr:attach-to.1")]
    [InlineData("""{"attach":{"to":"theVillain"}}""", true, "'cards'")]
    [InlineData("""{"attach":{"cards":"this"}}""", false, "no 'attachTo' to resolve")]
    // The words the effect replaced are no longer effects.
    [InlineData("""{"attachCards":{"cards":"this","host":"theVillain"}}""", true, "attachCards")]
    [InlineData("""{"attachTo":"theVillain"}""", true, "attachTo")]
    public void AnAttachThatCannotBeReadIsRefusedWhenTheBookLoads(string effect, bool phrase, string reason)
    {
        var refused = Assert.Throws<AbilityException>(() => Book(Luger, phrase ? LugerPhrase : null, "Boost", effect));
        Assert.Contains(reason, refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AttachDoesNotStandBeforeTheArrow()
    {
        // No printed cost attaches a card; the refusal is ours.
        Assert.Throws<AbilityException>(() => new AbilityRunner(AbilityCatalog.Parse(
            """
            { "cards": [ { "card": "04132", "attachTo": "theVillain", "abilities": [ {
              "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
              "cost": { "attach": { "cards": "this", "to": "you" } },
              "effect": { "discard": "this" } } ] } ] }
            """)));
    }

    [Fact]
    [Rule("rr:attach-to")]
    public void EveryShippedAttachmentOrUpgradePrintingAnAttachToSentenceHasTheRowField()
    {
        // "If a card uses the phrase 'attach to', it must be attached … as it enters play": the
        // phrase is the row's attachTo, never an ability, so a row that prints it carries it.
        using var book = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        var printed = new Regex(@"(^|\n|\. )Attach to ", RegexOptions.CultureInvariant);
        var rows = book.RootElement.GetProperty("cards").EnumerateArray()
            .Where(row => Cards.Has(row.GetProperty("card").GetString()!))
            .Where(row => Cards.Kind(row.GetProperty("card").GetString()!) is CardKind.Attachment or CardKind.Upgrade
                && printed.IsMatch(Cards.Text(row.GetProperty("card").GetString()!)))
            .ToArray();

        Assert.True(rows.Length > 80, $"only {rows.Length} rows print the phrase");
        Assert.Empty(rows.Where(row => !row.TryGetProperty("attachTo", out _)).Select(row => row.GetProperty("card").GetString()));
    }

    private static (World World, Card Villain, Card Luger) Boosting(AbilityRunner runner, string villainFace = RedSkull)
    {
        var world = Hero("01001a");
        world.Abilities = runner;
        var villain = world.CreateCard(villainFace, world.AreaOf(DeckType.VillainArea));
        var luger = world.CreateCard(Luger, world.AreaOf(DeckType.BoostingArea, PlayArea.Of(0)));
        var attack = new EnemyAttack(villain.ObjectId, 0, world.Seats[0].IdentityCard.ObjectId, -1);
        world.Activity.Restore(world.Activity.State with
        { Attack = attack, Activation = new EnemyActivation(attack.Enemy, attack.Player, Attacking: true) });
        return (world, villain, luger);
    }

    private static AbilityRunner Book(string card, string? attachTo, string timing, string effect) => new(AbilityCatalog.Parse(
        $$"""
        { "cards": [ { "card": "{{card}}", {{(attachTo is null ? "" : $"\"attachTo\": {attachTo},")}} "abilities": [ {
          "trigger": { "event": "WhenCardRevealed", "timing": "{{timing}}", "subject": "this" },
          "effect": {{effect}} } ] } ] }
        """));

    private static AbilityAdmission.AbilityAdmissionScope Scope(World world, Card source) =>
        new(new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities,
            new AbilityExpressionContext(
                new AbilityQueryContext(world, source, new Occurrence(1, []), -1, source.Incarnation, null, null, null, []),
                System.Collections.Immutable.ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null));
}
