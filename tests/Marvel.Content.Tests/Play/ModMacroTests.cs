using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// A fragment beside the shipped book, as a mod would supply it, defines a
/// macro and a card that uses it; no C# names either, and the game plays it.
/// </summary>
public sealed class ModMacroTests : TargetReferenceTestBase
{
    // Knowhere is printed but not authored in the shipped book, so the mod may author it.
    private const string Card = "17022";

    private const string Mod = """
        {
          "macros": {
            "studyAndDraw": {
              "params": { "count": "amount" },
              "caption": "Draw {count} and place {count} study counters here",
              "body": { "seq": [
                { "draw": { "player": "you", "count": { "$": "count" } } },
                { "placeCounters": { "card": "this", "counter": "study", "count": { "$": "count" } } } ] }
            }
          },
          "cards": [ { "card": "17022", "abilities": [
            { "name": "Study", "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
              "cost": { "exhaust": "this" },
              "effect": { "use": { "studyAndDraw": { "count": 2 } } } },
            { "name": "Pay", "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
              "cost": { "seq": [ { "exhaust": "this" }, { "use": { "spendAny": { "count": 1 } } } ] },
              "effect": { "gainSurge": 1 } } ] } ]
        }
        """;

    private static AbilityRunner Modded() => new(AbilityCatalog.Parse(
        [File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")), Mod]));

    [Fact]
    public void AModMacroLabelsItsAbilityAndAShippedMacroLabelsItsCost()
    {
        Card? source = null;
        var (game, _) = Playing(world => source = InPlay(world, Card, DeckType.SupportsArea), Modded());

        var offered = game.Pending!.Affordances.Where(option => option.AnchorId == source!.ObjectId).ToList();
        var study = Assert.Single(offered, option => option.Label == "Study");
        var pay = Assert.Single(offered, option => option.Label == "Pay");
        Assert.Equal("Draw 2 and place 2 study counters here", study.DisplayLabel);
        Assert.Equal("Exhaust Knowhere; Spend 1 resource(s) of any type", pay.CostDescription);
    }

    [Fact]
    public void AModMacroResolvesAsTheKernelWordsItExpandsTo()
    {
        Card? source = null;
        var (game, world) = Playing(world => source = InPlay(world, Card, DeckType.SupportsArea), Modded());
        int held = world.Seats[0].Hand.Cards.Count;

        var study = Assert.Single(game.Pending!.Affordances,
            option => option.AnchorId == source!.ObjectId && option.Label == "Study");
        game.Resolve(Decision.Take(study.Id));

        Assert.False(source!.Ready);
        Assert.Equal(held + 2, world.Seats[0].Hand.Cards.Count);
        Assert.Equal(2, source.Tokens.GetValueOrDefault("c_study"));
    }
}
