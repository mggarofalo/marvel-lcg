using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class PlayerEffectExplanationTests
{
    [Theory]
    [Rule("rr:lasting-effects.4")]
    [InlineData("01010b", "the chosen player draws 1 card", "Peter's seat draws 1 card")]
    [InlineData("01091", "the chosen player draws 1 card", "Peter's seat draws 1 card")]
    [InlineData("01092", "the next card the chosen player plays costs 1 less", "Peter's seat: next card")]
    [InlineData("01070", "+1 THW and +1 ATK until the end of the player phase", "Peter's seat's characters +1 THW and +1 ATK")]
    public void CorePlayerEffectsExplainTheRecipientAndCommitmentAcrossTheirChoice(
        string face, string effect, string commitment)
    {
        // Real Core programs in a focused two-seat contract fixture. Description must not reveal a deck.
        var facts = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var runner = new AbilityRunner(AbilityCatalog.Parse(
            File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json"))));
        var world = new World(facts, players: 2) { Abilities = runner };
        var carol = world.CreateSeat("Carol's seat");
        carol.IdentityCard = world.CreateCard(face == "01010b" ? face : "01010a", carol.Hero);
        var peter = world.CreateSeat("Peter's seat");
        peter.IdentityCard = world.CreateCard("01001a", peter.Hero);
        world.CreateCard("01003", carol.Deck);
        world.CreateCard("01004", peter.Deck);
        var source = face == "01010b" ? carol.IdentityCard
            : world.CreateCard(face, face == "01070" ? carol.Hand
                : world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        int[] paying = face == "01070" ? [world.CreateCard("01088", carol.Hand).ObjectId] : [];
        var action = Assert.Single(runner.Actions(world, 0), ability => ability.Card == source.ObjectId);
        string before = world.Digest().Fingerprint();
        var offer = runner.Describe(world, action);
        Assert.Contains(effect, offer.Description!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, world.Digest().Fingerprint());
        if (face is "01091" or "01092") Assert.Contains("Exhaust", offer.CostDescription);
        runner.ExecuteAction(world, new PlayerAction(action, paying, []));
        var step = Assert.Single(world.Agenda.Outstanding);
        var prompt = runner.Choosing(world, step)!;
        Assert.Contains(effect, prompt.Description!, StringComparison.OrdinalIgnoreCase);
        var choice = Assert.Single(prompt.Affordances, option => option.Id == peter.IdentityCard.ObjectId);
        Assert.Contains(commitment, choice.CommitLabel);
        Assert.Contains(commitment, choice.Description);
        Assert.DoesNotContain("Black Cat", choice.Description);
        if (face == "01070")
        {
            Assert.Contains("until the end of the player phase", choice.Description);
            // "If a card enters play ... after the creation of a lasting effect, it is still affected by that lasting effect."
            Assert.Contains("characters they control later", choice.Description);
        }
        runner.Chose(world, step, Decision.Take(choice.Id));
        if (face is "01010b" or "01091")
        {
            Assert.Single(peter.Hand.Cards);
            Assert.Empty(carol.Hand.Cards);
        }
    }

    [Theory]
    [InlineData("EndOfRound", "attack", "ATK", "until the end of the round")]
    [InlineData("EndOfPlayerPhase", "health", "hit points", "until the end of the player phase")]
    public void AModifierIsDescribedByItsOwnFieldAndDuration(string until, string field, string stat, string lasting)
    {
        var choice = new AbilityEffect.ChooseCard(
            new AbilityCardSelection.Filtered(new([CardKind.Hero, CardKind.AlterEgo])),
            new AbilityEffect.GrantControlledCharacters(AbilityPlayer.ChosenPlayer,
                [field], new AbilityNumber.Constant(1), until));
        Assert.Equal($"Choose a player: each character the chosen player controls gets +1 {stat} {lasting}.",
            AbilityEffectPhrase.Sentence(choice));
    }
}
