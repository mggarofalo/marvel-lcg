using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class PublicInstructionChoiceMeaningTests : ChoosingCardsTestBase
{
    [Fact]
    public void ExhaustionNamesTheResolvingPlayersIdentityInsteadOfTheFirstSeat()
    {
        World world = Deal("spider_man", "black_panther");
        var runner = AuthoredCards.Runner();
        Card source = world.CreateCard("01155", world.AreaOf(DeckType.ObligationsArea, PlayArea.Of(1)));
        runner.ExecuteReveal(world, source, 1);
        runner.Chose(world, AbilityContinuationFixtures.Pending(world, source), Decision.Take(1));

        Prompt prompt = runner.Choosing(world, AbilityContinuationFixtures.Pending(world, source))!;

        Assert.Equal("Exhaust T'Challa; if completed, remove Affairs of State from the game",
            prompt.Affordances[0].DisplayLabel);
        Assert.DoesNotContain("Peter Parker", prompt.Affordances[0].Description);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void UnknownLaterInstructionDoesNotBecomeAPartialPromiseOrEvaluateItsHiddenAmount(int concealed)
    {
        // Synthetic public-prefix/hidden-expression sequence isolates summary
        // completeness. The helper must not describe just the exhaust prefix.
        World world = Deal();
        for (int index = 0; index < concealed; index++)
            world.CreateCard("01046", world.Seats[0].Deck);
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            { "cards": [{ "card": "01110", "abilities": [{
              "trigger": { "event": "WhenCardRevealed", "timing": "WhenRevealed", "subject": "this" },
              "effect": { "choose": { "options": [
                { "seq": [ { "exhaust": "you" },
                  { "dealDamage": { "cards": "you", "amount":
                    { "count": { "cardsIn": { "area": "yourDeck", "kind": "Upgrade" } } } } }
                ] }, { "seq": [] }
              ] } }
            }]}]}
            """));
        Card source = world.CreateCard("01110", world.AreaOf(DeckType.RevealingArea));
        runner.ExecuteReveal(world, source, 0);
        string before = world.Digest().Fingerprint();

        Prompt prompt = runner.Choosing(world, AbilityContinuationFixtures.Pending(world, source))!;

        Affordance unknown = prompt.Affordances.Single(offer => offer.Id == 0);
        // The whole instruction is named, and its amount by what it counts, never by the concealed count.
        Assert.StartsWith("Exhaust your identity; deal damage equal to the number of", unknown.DisplayLabel);
        Assert.DoesNotContain(concealed.ToString(System.Globalization.CultureInfo.InvariantCulture), unknown.DisplayLabel);
        Assert.True(string.IsNullOrEmpty(unknown.Description));
        Assert.Equal("Continue without this effect", prompt.Affordances.Single(offer => offer.Id == 1).DisplayLabel);
        Assert.Equal(before, world.Digest().Fingerprint());
    }
}
