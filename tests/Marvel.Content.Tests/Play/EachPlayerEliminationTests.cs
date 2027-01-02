using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>An each-player effect whose last player is eliminated before their part.</summary>
public sealed class EachPlayerEliminationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:player-elimination.5")]
    [Rule("rr:player-elimination.6")]
    public void TextAfterTheLoopResolvesWhenTheLastPlayerWasEliminatedBeforeTheirPart(bool eliminated)
    {
        // Synthetic row: "Each player deals N damage to Captain Marvel and places 1 threat on
        // the main scheme. Place 1 threat on the main scheme." rr:player-elimination.5: "If a player is eliminated partway through
        // the resolution of an ability, resolve the entire ability." rr:player-elimination.6:
        // "Effects that refer to the players in the game ignore eliminated players". The first
        // player's part eliminates the second, whose part is then skipped and places nothing;
        // the threat after the loop is still placed.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"04147","abilities":[{
              "trigger":{"timing":"WhenRevealed","event":"WhenCardRevealed","subject":"this"},
              "effect":{"seq":[
                {"eachPlayer":{"order":"playerOrder","effect":{"seq":[
                  {"dealDamage":{"cards":{"select":{"title":"Captain Marvel"}},"amount":AMOUNT}},
                  {"placeThreat":{"scheme":"theMainScheme","amount":1}}]}}},
                {"placeThreat":{"scheme":"theMainScheme","amount":1}}
              ]}}]}]}
            """.Replace("AMOUNT", eliminated ? "30" : "1", StringComparison.Ordinal)));
        var (_, world) = Playing(_ => { }, hero: true, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        world.Seats[1].IdentityCard.TurnTo("01010a");
        var main = world.AreaOf(DeckType.MainSchemesArea).Cards.Single();
        long before = main.Tokens.GetValueOrDefault("k_threat");
        runner.ExecuteReveal(world, world.CreateCard("04147", world.AreaOf(DeckType.RevealingArea)), 0);
        var events = new List<GameEvent>();

        Sequence.Finish(world, world.Facts, runner, events);

        Assert.Equal(eliminated, world.Seats[1].Eliminated);
        Assert.Equal(before + (eliminated ? 2 : 3), main.Tokens.GetValueOrDefault("k_threat"));
        Assert.False(world.Agenda.IsBusy);
    }
}
