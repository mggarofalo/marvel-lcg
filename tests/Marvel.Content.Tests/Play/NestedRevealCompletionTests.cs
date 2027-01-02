using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class NestedRevealCompletionTests : CoreCardTestBase
{
    [Rule("rr:reveal.step.4")]
    [Fact]
    public void SetDiscardCanRevealAnotherSearchAndWaitForItsChild()
    {
        // Card-text reveals use "this same resolution procedure".
        // Synthetic programs exercise recursive copies, not authored pack content.
        var world = Hero("01001a");
        var source = world.CreateCard("12029", world.AreaOf(DeckType.RevealingArea));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        var below = world.CreateCard("01121", deck);
        var sideScheme = world.CreateCard("12026", deck);
        var nested = world.CreateCard("12029", deck);
        var skipped = world.CreateCard("01098", deck);
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
        {"cards":[
          {"card":"12029","abilities":[{
            "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
            "effect":{"seq":[{"discardUntil":{"from":"encounterDeck","for":{"set":"ant_nemesis"},"then":"reveal"}},
                              {"giveStatus":{"card":"you","status":"tough"}}]}
          }]},
          {"card":"12026","abilities":[{
            "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
            "effect":{"dealDamage":{"cards":"you","amount":1}}
          }]}
        ]}
        """));

        runner.ExecuteReveal(world, source, 0);
        Assert.Equal(DeckType.RevealingArea, nested.Area.Type);
        Assert.False(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Tough));
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(1, world.Seats[0].IdentityCard.Damage);
        Assert.True(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Tough));
        Assert.Equal(DeckType.SideSchemesArea, sideScheme.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, nested.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, skipped.Area.Type);
        Assert.Equal([below], deck.Cards);
        Assert.Empty(world.Agenda.Outstanding);
    }
    [Rule("rr:reveal.step.4")]
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LaterTextWaitsForRevealEvenWhenTheChildTextIsCanceled(bool canceled)
    {
        // Synthetic composition: a reveal followed by tough.
        // rr:reveal.step.4: "this same resolution procedure applies" to card-text reveals.
        var world = Hero("01001a");
        var source = world.CreateCard("01190", world.AreaOf(DeckType.RevealingArea));
        var deck = world.AreaOf(DeckType.EncounterDeck);
        world.CreateCard("01121", deck);
        var child = world.CreateCard("01188", deck);
        var runner = Runner("{\"reveal\":{\"topOf\":\"encounterDeck\"}}");
        if (canceled)
            world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect,
                Kind: "cancelWhenRevealed", Affects: child.ObjectId, Lasts: new Duration(Uses: 1)));

        runner.ExecuteReveal(world, source, 0);

        Assert.False(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Tough));
        Assert.Equal(DeckType.RevealingArea, child.Area.Type);
        Sequence.Finish(world, world.Facts, runner, []);
        Assert.Equal(canceled ? 0 : 1, world.Seats[0].IdentityCard.Damage);
        Assert.True(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Tough));
        Assert.Equal(DeckType.EncounterDiscardPile, child.Area.Type);
        Assert.Empty(world.Agenda.Outstanding);
    }

    [Fact]
    public void RevealInstructionShapesAdvertisePossibleChildSuspensionWithoutInspectingDecks()
    {
        var (world, _, scope) = WreckingProjectionFixture.Create();
        AbilityEffect[] effects = [
            new AbilityEffect.CardAction(AbilityCardInstruction.Reveal, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen)),
            new AbilityEffect.CardAction(AbilityCardInstruction.Reveal,
                new AbilityCardSelection.TopOf(new AbilityDeck.Encounter())),
            new AbilityEffect.CardAction(AbilityCardInstruction.Reveal,
                new AbilityCardSelection.TopOf(new AbilityDeck.Declared(new AbilityDeclaredArea(
                    Marvel.Content.Tests.Soundness.SoundnessDeclaredAreas.Deck, Marvel.Content.Tests.Soundness.SoundnessDeclaredAreas.Declarations[0])))),
            new AbilityEffect.Search(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDeck], Title = "Caught Off Guard" }, null,
                new AbilityEffect.CardAction(AbilityCardInstruction.Reveal, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))),
            new AbilityEffect.DiscardUntil(new AbilityCardFilter([CardKind.Treachery]) { Areas = [AbilitySearchArea.EncounterDeck] }, AbilityDiscardUntilResult.Reveal)
        ];
        var before = (world.Digest().Canonical(), world.Random.Generator.WordsConsumed);
        Assert.All(effects, effect => Assert.True(AbilityPowerSuspension.SuspendsPowerEffect(effect, scope)));
        Assert.Equal(before, (world.Digest().Canonical(), world.Random.Generator.WordsConsumed));
    }

    [Fact]
    public void UnsupportedDependentRevealRefusesBeforeMutation()
    {
        var world = Hero("01001a");
        var source = world.CreateCard("01190", world.AreaOf(DeckType.RevealingArea));
        var runner = Runner("{\"reveal\":{ \"select\": { \"in\": \"yourNemesisSetAside\", \"kind\": \"nemesisMinion\" } }}", dependent: true);
        var before = (world.Digest().Canonical(), world.Random.Generator.WordsConsumed);
        Assert.Throws<RulesNotImplementedException>(() => runner.ExecuteReveal(world, source, 0));
        Assert.Equal(before, (world.Digest().Canonical(), world.Random.Generator.WordsConsumed));
        Assert.Empty(world.Agenda.Outstanding);
    }

    private static AbilityRunner Runner(string reveal, bool dependent = false) => new(AbilityCatalog.Parse("""
    {"cards":[
      {"card":"01190","abilities":[{
        "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
        "effect":EFFECT
      }]},
      {"card":"01188","abilities":[{
        "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
        "effect":{"dealDamage":{"cards":"you","amount":1}}
      }]}
    ]}
    """.Replace("EFFECT", dependent
        ? "{\"then\":{\"effect\":" + reveal + ",\"then\":{\"giveStatus\":{\"card\":\"you\",\"status\":\"tough\"}}}}"
        : "{\"seq\":[" + reveal + ",{\"giveStatus\":{\"card\":\"you\",\"status\":\"tough\"}}]}",
        StringComparison.Ordinal)));
}
