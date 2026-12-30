using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class ChoiceResourcePaymentContinuationTests
{
    [Fact]
    [Rule("rr:initiating-abilities.step.5")]
    public void APaidChoiceWaitsForItsGeneratorBeforeContinuingTheAbility()
    {
        // "Pay the cost(s)." The player's accepted pay branch must not become
        // the otherwise branch or repeat when its generator yields to an interrupt.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"01006","abilities":[{
                "trigger":{"event":"WhenActionTriggered","timing":"Action"},
                "effect":{"seq":[
                  {"choose":{"options":[{"spend":"energy"},{"exhaust":"this"}]}},
                  {"placeCounters":{"card":"this","counter":"test","count":1}}
                ]}
              }]},
              {"card":"01030","abilities":[{
                "trigger":{"event":"WhenActionTriggered","timing":"Resource"},
                "cost":{"dealDamage":{"cards":"this","amount":2}},
                "effect":{"generate":"energy"}
              }]},
              {"card":"01092","abilities":[{
                "trigger":{"event":"WhenCardWouldBeDefeated","timing":"Interrupt"},
                "effect":{"draw":{"player":"you","count":1}}
              }]}
            ]}
            """));
        Card? source = null;
        Card? generator = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            generator = board.CreateCard("01030",
                board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            generator.TakeDamage(2);
            InPlay(board, "01092");
        }, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances,
            option => option.Verb == Game.ActionVerb && option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        var pay = Assert.Single(game.Pending!.Affordances, option => option.CostOptions.Count > 0);
        int[] paying = [generator!.ObjectId];
        var allocation = Assert.IsAssignableFrom<IReadOnlyList<ResourceAllocation>>(
            ResourcePayment.Allocate(Assert.Single(pay.Costs!), paying));

        game.Resolve(new Decision(pay.Id, [], paying, Allocations: allocation));

        Assert.Equal(Question.Opportunity, game.Pending!.Asking);
        Assert.Equal(0, source!.Tokens.GetValueOrDefault("c_test"));
        Assert.True(source.Ready);

        game.Resolve(Decision.Decline);

        Assert.Equal(Question.TurnOption, game.Pending!.Asking);
        Assert.Equal(DeckType.DiscardPile, generator.Area.Type);
        Assert.Equal(1, source.Tokens["c_test"]);
        Assert.True(source.Ready);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [Rule("rr:choose-option.2.1")]
    [InlineData(true)]
    [InlineData(false)]
    public void APlayerCardNeverOffersASpendThatCannotBePaidInFull(bool ready)
    {
        // "When a player card requires a player to choose an option, they cannot choose an option
        // that cannot be at least partially resolved. This includes options that: Have a cost the
        // player cannot pay." No opening hand generates thirty resources, so only the other option stands; with that one
        // gone as well, the ability cannot be initiated.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"01006","abilities":[{
                "trigger":{"event":"WhenActionTriggered","timing":"Action"},
                "effect":{"choose":{"options":[{"spend":{"count":30}},{"exhaust":"this"}]}}
              }]}
            ]}
            """));
        Card? source = null;
        var (game, world) = Playing(board =>
        {
            source = InPlay(board, "01006");
            if (!ready) source.Exhaust();
        }, abilities: runner);

        var actions = game.Pending!.Affordances
            .Where(option => option.Verb == Game.ActionVerb && option.AnchorId == source!.ObjectId).ToList();
        if (!ready)
        {
            Assert.Empty(actions);
            return;
        }
        game.Resolve(Decision.Take(Assert.Single(actions).Id));

        Assert.Equal(["exhaust"], game.Pending!.Affordances.Select(option => option.Label));
        Assert.NotEmpty(world.Seats[0].Hand.Cards);
    }
}
