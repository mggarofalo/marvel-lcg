using Marvel.Rules.Setup;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;
public abstract class IndirectDamageTestBase
{
    /// <summary>"Aunt May" — a support, so it is not a character.</summary>
    protected const string NotACharacter = "01006";
    /// <summary>Black Cat, the Core Set ally used by hand-built boards.</summary>
    protected const string Ally = "01020";
    protected static readonly SetupCatalog Setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
    protected static readonly CardCatalog Cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
    /// <summary>Puts Bomb Scare in play with a stated amount of threat.</summary>
    protected static Card BombScare(World world, long threat)
    {
        var scare = world.CreateCard(AuthoredCards.BombScare, world.AreaOf(DeckType.SideSchemesArea));
        scare.PlaceTokens("k_threat", threat);
        return scare;
    }

    protected static Card Reveal(World world, string faceId)
    {
        var card = world.CreateCard(faceId, world.AreaOf(DeckType.RevealingArea));
        AuthoredCards.Runner().ExecuteReveal(world, card, 0);
        return card;
    }

    protected static World Deal()
    {
        var world = WorldSetup.DealWithoutCardAbilities(Cards, Blueprints.From(Dealer.DealOrder(Setup, "rhino", ["spider_man"]), Cards), ["Spider-Man"], 12345);
        world.Seats[0].IdentityCard.TurnTo(AuthoredCards.SpiderMan);
        world.Abilities = AuthoredCards.Runner();
        return world;
    }

    protected static AbilityRunner HealingAllyRunner() => new(AbilityCatalog.Parse("""
        {"cards":[{"card":"01020","abilities":[{
          "trigger":{"event":"WhenCardWouldBeDefeated","timing":"Interrupt",
                     "subject":"this"},
          "effect":{"heal":{"card":"this","amount":{"measure":{"of": "this", "total": "damage"}}}}
        }]}]}
        """));
    protected static AbilityRunner BackflipRunner() => new(new AbilityBook(
        [.. AuthoredCards.Book.On("01003")], new HashSet<string> { "01003" }) { Macros = AuthoredCards.Book.Macros });

    protected static AbilityRunner ForcedSoakAndBackflipRunner()
    {
        // The replacement attachment is synthetic; Backflip keeps its authored attack-only restriction.
        var soak = AbilityCatalog.Parse("""
            {"cards":[{"card":"01098","abilities":[{
              "trigger":{"event":"WhenDamageWouldBeDealt","timing":"ForcedInterrupt",
                         "subject":"attachedTo"},
              "effect":{"seq":[{"soakDamage":{"onto":"this"}},{"discard":"this"}]}
            }]}]}
            """);
        return new(new AbilityBook([.. AuthoredCards.Book.On("01003"), .. soak.Abilities],
            new HashSet<string> { "01003", "01098" }) { Macros = AuthoredCards.Book.Macros });
    }
    protected static AbilityRunner DeclinedDefeatAndSideSchemeRunner() => new(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"01020","abilities":[{
                "trigger":{"event":"WhenCardWouldBeDefeated","timing":"Interrupt",
                           "subject":"this"},
                "effect":{"heal":{"card":"this","amount":{"measure":{"of": "this", "total": "damage"}}}}
              }]},
              {"card":"01109","abilities":[{
                "trigger":{"event":"WhenCardDefeated","timing":"ForcedResponse"},
                "effect":{"placeThreat":{"scheme":"this","amount":3}}
              }]}
            ]}
            """));
}
