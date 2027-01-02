using Marvel.Content.Setup;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Setup.DoctorStrangeSetupFixture;

namespace Marvel.Content.Tests.Setup;

public sealed class DoctorStrangeSetupCompatibilityTests
{
    [Theory]
    [InlineData("rhino", "spider_man", "7c4352725bbd7470b39f09a3b7ca64f53b0bb4361c51358815e158b42359bdfb:100:3990082908")]
    [InlineData("crossbones", "hawkeye", "677701a33497e9b2bf1696fa88406161d09d8344c9c0f6a7e08ead7402144951:110:1600414041")]
    [InlineData("rhino", "captain_america", "c3fbdd7ae76167d4ae66ee1e891ac8006bb4197528aa6479b6b612729e53f98b:100:3990082908")]
    [InlineData("rhino", "ms_marvel", "d585f0067a32faa9e80d4637703d6c776caa09473651430ef0bdee8f038daf2f:100:3990082908")]
    [InlineData("rhino", "thor", "4e57dc15df10cb8acd6b3026e8da8488d0fe0233b29b206fe84c37509649b49c:100:3990082908")]
    [InlineData("rhino", "black_widow", "0a9cd2068cca42203a284bf871fd3f4966f067d2fb1e2eb66cbc3ae4404c403d:100:3990082908")]
    public void AcceptedSetupRetainsPrePrerequisiteDigestAndRandomState(string scenario, string hero, string expected)
    {
        // Engine compatibility controls captured at de695836, before this prerequisite.
        var setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
        var blueprints = Marvel.Rules.Setup.Blueprints.From(Dealer.DealOrder(setup, scenario, [hero], facts: PrintedCards), PrintedCards);
        var world = WorldSetup.DealWithoutCardAbilities(PrintedCards, blueprints, [hero], 8123);
        string actual = world.Digest().Fingerprint() + ":" + world.Random.Generator.WordsConsumed
            + ":" + world.Random.Generator.NextUInt32();
        Assert.Equal(expected, actual);
        Assert.Null(world.Seats[0].InvocationDeck);
        Assert.DoesNotContain(world.Areas, area => area.Type is DeckType.AdditionalDeck or DeckType.AdditionalDiscardPile);
    }
}
