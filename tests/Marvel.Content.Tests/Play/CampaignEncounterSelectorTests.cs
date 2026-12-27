using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Synthetic selector fixtures for printed Zola encounter criteria.</summary>
public sealed class CampaignEncounterSelectorTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Fact]
    public void RemainingHealthRanksDamageAndModifiersAndKeepsAllTies()
    {
        var world = Board();
        var source = world.CreateCard("04117", world.AreaOf(DeckType.RevealingArea));
        var first = world.CreateCard("04115", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var second = world.CreateCard("04114", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        first.TakeDamage(3);
        var selector = Selection("""{"maxBy":{"of":{"select": {"kind": "minion"}},"by":"remainingHealth"}}""");
        var evaluation = new AbilitySelectorEvaluation(Context(world, source));
        Assert.Equal([second], evaluation.Every(selector));

        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "health", 2, Affects: first.ObjectId));
        Assert.Equal([first, second], evaluation.Every(selector));
        second.TakeDamage(1);
        Assert.Equal([first], evaluation.Every(selector));
    }

    [Fact]
    public void ProjectedHealthSelectionUsesProjectedDamageWithoutMutatingLiveCards()
    {
        var world = Board();
        var source = world.CreateCard("04117", world.AreaOf(DeckType.RevealingArea));
        var first = world.CreateCard("04115", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var second = world.CreateCard("04114", first.Area);
        var expression = new AbilityExpressionContext(Context(world, source), ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        var admission = new AbilityAdmissionContext(AuthoredCards.Program,
            world.ResourceAbilities, expression, new(), null);
        var state = new AreaProjectionState(admission);
        state.Damage[first.ObjectId] = 3;
        var selector = Selection("""{"maxBy":{"of":{"select": {"kind": "minion"}},"by":"remainingHealth"}}""");

        Assert.Equal([second], AbilityProjectedStateQueries.ProjectedEvery(selector, state, admission));
        Assert.Equal(0, first.Damage);
    }

    [Rule("rr:identity-specific-card")]
    [Fact]
    public void HeroClassSearchIncludesHandAndExcludesBasicAlliesAndOtherPlayers()
    {
        // Identity-specific (also called hero-specific) cards belong to an identity's accompanying set.
        var world = Board();
        var source = world.CreateCard("04122", world.AreaOf(DeckType.SideSchemesArea));
        var held = world.CreateCard("01002", world.Seats[0].Hand);
        var buried = world.CreateCard("01041", world.Seats[0].Deck);
        var discarded = world.CreateCard("04032", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        world.CreateCard("01084", world.Seats[0].Hand);
        world.CreateCard("01002", world.Seats[1].Hand);
        var book = AbilityCatalog.Parse("""
            {"cards":[{"card":"04122","abilities":[{
              "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
              "effect":{"search":{"in":["yourDeck","yourDiscardPile","yourHand"],"for":{"kind":"ally","class":"Hero"},
                "then":{"storeBeneath":{"cards":"chosen","host":"this","faceUp":"false"}}}}
            }]}]}
            """).Abilities[0].Effect;
        var search = Assert.IsType<AbilityEffect.Search>(AbilityLowering.Effect(
            new AbilityValue.Map(new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
            { [book.Kind] = book.Argument }), new AbilityLocation("04122", 0, "effect")));
        var expression = new AbilityExpressionContext(Context(world, source), ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        string before = world.Digest().Canonical();
        long random = world.Random.Generator.WordsConsumed;

        Assert.Equal([buried, discarded, held], AbilityTakenCardsExecution.Found(search, expression));
        Assert.Equal(before, world.Digest().Canonical());
        Assert.Equal(random, world.Random.Generator.WordsConsumed);
    }

    [Rule("rr:attachment")]
    [Fact]
    public void AttachmentCountExcludesPlayerUpgradesAndStatusCards()
    {
        // rr:attachment: "Attachment is an encounter card type."
        // ruling:81bce25b60d865d5: "Upgrades are not attachments. They are two different card types."
        var world = Board();
        var minion = world.CreateCard("04114", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var hosted = world.AreaOf(DeckType.UpgradesArea, minion.Area.PlayArea, minion.ObjectId);
        var attachment = world.CreateCard("04117", hosted);
        world.CreateCard("01007", hosted);
        Statuses.Give(world, minion, Statuses.Tough);
        var selector = Selection("""{"select":{"kind":"attachment","attachedTo":"this"}}""");

        Assert.Equal([attachment], new AbilitySelectorEvaluation(Context(world, minion)).Every(selector));
    }

    private static AbilityCardSelection Selection(string json)
    {
        var effect = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"04122","abilities":[{
              "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
              "effect":{"moveCard":{"cards":{{{json}}},"to":"ownerHand"}}
            }]}]}
            """).Abilities[0].Effect;
        return Assert.IsType<AbilityEffect.MoveCard>(AbilityLowering.Effect(
            new AbilityValue.Map(new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
            { [effect.Kind] = effect.Argument }), new AbilityLocation("04122", 0, "effect"))).Cards;
    }

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);

    private static World Board()
    {
        var world = new World(Cards, 2);
        for (int i = 0; i < 2; i++)
        {
            var seat = world.CreateSeat($"p{i}");
            seat.IdentityCard = world.CreateCard(i == 0 ? "01001a" : "01010a", seat.Hero);
        }
        return world;
    }
}
