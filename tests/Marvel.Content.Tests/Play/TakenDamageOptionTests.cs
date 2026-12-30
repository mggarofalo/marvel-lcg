using System.Text.Json.Nodes;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>"Take N damage" as an option: it can be chosen only where all of it can be taken.</summary>
/// <remarks>
/// Ruling e4fb5b0b155bb23f: "if you are Tough, you cannot 'take damage' as an option on Hydra
/// Bomber, so you must place 1 threat on the main scheme." Each test runs the effect the shipped
/// row writes. Hunting Down Heroes and Wicked Ambitions are run from a When Revealed trigger on
/// the same card, so the option is reached without their scenario.
/// </remarks>
public sealed class TakenDamageOptionTests : ChoosingCardsTestBase
{
    private const string Ruling = "ruling:e4fb5b0b155bb23f";

    public static TheoryData<string> Rows => new() { "01110", "04066", "04096b", "02032" };

    [Theory]
    [MemberData(nameof(Rows))]
    public void ATakenDamageOptionIsWrittenWithTheWordTheCardPrints(string card)
    {
        Assert.Contains("\"takeDamage\"", ShippedEffect(card).ToJsonString(), StringComparison.Ordinal);
        Assert.DoesNotContain("\"dealDamage\"", ShippedEffect(card).ToJsonString(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    [Rule("rr:choose-option.1")]
    public void AToughPlayerIsNotOfferedTakingDamage(string card)
    {
        // "if you are Tough, you cannot 'take damage' as an option". rr:choose-option.1: an
        // encounter card's option needs a valid target, and taken damage has none here.
        var (world, prompt) = Revealed(card, identity => Statuses.Give(identity.World, identity.Card, Statuses.Tough));

        // The other printed option is the only one left: "you must place 1 threat".
        Assert.NotEqual("dealDamage", Assert.Single(Options(prompt)).Label);
        Assert.Equal("Choose_Option", prompt!.Affordances[0].Verb);
        Assert.True(Statuses.Has(world, world.Seats[1].IdentityCard, Statuses.Tough));
        Assert.Equal(0, world.Seats[1].IdentityCard.Damage);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void APlayerWhoCanTakeTheDamageIsOfferedItAndTakesIt(string card)
    {
        var (world, prompt) = Revealed(card, _ => { });
        Affordance damage = Assert.Single(Options(prompt), option => option.Label == "dealDamage");
        Assert.True(prompt!.Affordances.Count > 1);

        Sequence.Answer(world, world.Facts, world.Abilities, prompt, Decision.Take(damage.Id), []);

        Assert.True(world.Seats[1].IdentityCard.Damage > 0);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void APlayerWhoCannotTakeDamageIsNotOfferedTakingIt(string card)
    {
        // The same reading of the ruling: damage that cannot be taken is not an option to take.
        var (world, prompt) = Revealed(card, _ => { }, protect: true);

        Assert.NotEqual("dealDamage", Assert.Single(Options(prompt)).Label);
        Assert.Equal(0, world.Seats[1].IdentityCard.Damage);
    }

    private static IReadOnlyList<Affordance> Options(Prompt? prompt) => prompt?.Affordances ?? [];

    private static (World World, Prompt? Prompt) Revealed(
        string card, Action<(World World, Card Card)> prepare, bool protect = false)
    {
        // A constant on a support in play that keeps the resolving identity from taking damage.
        string protection = protect
            ? """,{"card":"01091","abilities":[{"trigger":{"timing":"Constant","subject":"this"},"effect":{"preventDamageWhile":{"card":{"titled":"She-Hulk"},"condition":{"exists":{"select":{"kind":"villain"}}}}}}]}"""
            : "";
        var runner = new AbilityRunner(AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"{{{card}}}","abilities":[{
              "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
              "effect":{{{ShippedEffect(card).ToJsonString()}}}}]}{{{protection}}}]}
            """));
        World world = Deal("spider_man", "she_hulk");
        world.Abilities = runner;
        Card identity = world.Seats[1].IdentityCard;
        // Hunting Down Heroes asks each player in hero form.
        if (!Forms.In(world, world.Seats[1], world.Facts, Forms.Hero))
            identity.TurnTo(identity.Faces.Single(face => face != identity.FaceId));
        prepare((world, identity));
        if (protect) world.CreateCard("01091", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(1), cardOwner: 1));
        // Wicked Ambitions discards from the encounter deck until it finds a Goblin minion.
        var deck = world.AreaOf(DeckType.EncounterDeck);
        for (int copy = 0; copy < 8; copy++) world.CreateCard("02024", deck);
        Card source = world.CreateCard(card, card == "04096b"
            ? world.AreaOf(DeckType.MainSchemesArea) : world.AreaOf(DeckType.RevealingArea));
        runner.ExecuteReveal(world, source, 1);
        Prompt? prompt = Sequence.Work(world, world.Facts, runner, []);
        // "Each player" first asks the order (rr:each-player.1); the player under test goes first.
        if (prompt?.Affordances.SingleOrDefault(option => option.Label == "each player") is { } order)
        {
            int[] seats = [.. order.Targets!.Legal.OrderByDescending(seat => seat)];
            Sequence.Answer(world, world.Facts, runner, prompt, new Decision(order.Id, seats, []), []);
            prompt = Sequence.Work(world, world.Facts, runner, []);
        }
        return (world, prompt);
    }

    // The effect of the shipped row's ability that prints the choice.
    private static JsonNode ShippedEffect(string card) =>
        JsonNode.Parse(AuthoredCards.Text)!["cards"]!.AsArray()
            .Single(row => row!["card"]!.GetValue<string>() == card)!["abilities"]!.AsArray()
            .Single(ability => ability!["effect"]!.ToJsonString().Contains("Damage", StringComparison.Ordinal))!["effect"]!;
}
