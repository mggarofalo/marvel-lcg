using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.ScarletWitchBoards;

namespace Marvel.Content.Tests.Play;

/// <summary>A labelled attack or thwart whose effect stops for a choice is in progress until that effect has finished.</summary>
/// <remarks>
/// Synthetic rows on boards that are not played scenarios. The shape is the shipped one of
/// Melee (05030) and Crisis Interdiction (01012): one instance, a choice, a second instance.
/// The rows add a bonus "for this attack" or "for this thwart" and a second instance that reads
/// it, which no shipped row does.
/// </remarks>
public sealed class SuspendedPowerLifetimeTests
{
    private const string Bearer = "01092";
    private const string Bonus = "01091";
    private const string Minion = "01130";
    private const string SideScheme = "01107";

    // Synthetic: (attack) deal 1 damage to an enemy, then deal damage equal to your ATK to a
    // different enemy. Beside it: when this card attacks, you get +2 ATK for that attack (max 1
    // per attack: the second enemy is announced in a window of its own, where the attack is
    // still in progress); and after this card attacks, place a counter on it.
    private const string TwoInstanceAttack = """
        {"card":"01092","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          "effect":{"chooseCard":{"from":{"select":{"kind":["villain","minion"]}},"as":"first",
            "effect":{"attack":{"target":"chosen","effect":{"seq":[
              {"dealDamage":{"cards":"chosen","amount":1}},
              {"chooseCard":{"from":{"select":{"kind":["villain","minion"],"except":{"bound":"first"}}},
                "effect":{"dealDamage":{"cards":"chosen","amount":{"measure":{"of":"you","total":"attack"}}}}}}]}}}}}
        },{
          "trigger":{"event":"WhenAttackInitiated","timing":"Interrupt","actor":"this"},
          "maxPerAttack":1,
          "effect":{"grant":{"card":"you","keyword":"attack","amount":2,"during":"attack"}}
        },{
          "trigger":{"event":"WhenAttackEnds","timing":"Response","actor":"this"},
          "effect":{"placeCounters":{"card":"this","counter":"ended","count":1}}
        }]}
        """;

    // Synthetic: (thwart) remove 1 threat from a scheme, then remove threat equal to your THW
    // from a different scheme. Beside it, on another card: when a thwart is made, you get +2 THW
    // for that thwart.
    private const string TwoInstanceThwart = """
        {"card":"01092","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          "effect":{"chooseCard":{"from":{"select":{"kind":["mainScheme","sideScheme"]}},"as":"first",
            "effect":{"thwart":{"target":"chosen","effect":{"then":{
              "effect":{"removeThreat":{"scheme":"chosen","amount":1}},
              "then":{"chooseCard":{"from":{"select":{"kind":["mainScheme","sideScheme"],"except":{"bound":"first"}}},
                "effect":{"removeThreat":{"scheme":"chosen","amount":{"measure":{"of":"you","total":"thwart"}}}}}}}}}}}}
        }]},
        {"card":"01091","abilities":[{
          "trigger":{"event":"WhenCharacterThwarts","timing":"Interrupt","player":"you"},
          "effect":{"grant":{"card":"you","keyword":"thwart","amount":2,"during":"thwart"}}
        }]}
        """;

    [Fact]
    [Rule("rr:attack-player-ability-type.2")]
    [Rule("rr:attack-player-ability-type.2.1")]
    [Rule("rr:lasting-effects.5")]
    public void AnAttackThatStopsForAChoiceKeepsWhatLastsForItUntilItsEffectHasFinished()
    {
        // rr:attack-player-ability-type.2: "resolving that ability is considered to attack the
        // specified target", and .2.1: it "is considered a single attack, even if that attack
        // deals multiple instances of damage". The second instance is the same attack, so
        // "+2 ATK for that attack" is in force for it (rr:lasting-effects.5: it "expires as soon
        // as the timing point specified by its duration is reached", and not before).
        var runner = new AbilityRunner(AbilityCatalog.Parse("{\"cards\":[" + TwoInstanceAttack + "]}"));
        var world = Board();
        world.Abilities = runner;
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var minion = Engaged(world, Minion);
        var source = InPlay(world, Bearer, DeckType.SupportsArea);
        long printed = StateFields.Modified(world, hero, "attack", world.Facts, world.Players);
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == source.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));

        long duringSecondChoice = -1;
        bool endedBeforeSecondInstance = false;
        int bonuses = 0;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, source) is { } offered)
            {
                // The bonus at initiation; the counter only in the window after the attack ends.
                if (prompt.When == TimingPriority.Interrupt) bonuses++;
                else endedBeforeSecondInstance |= villain.Damage == 0;
                return Decision.Take(offered.Id);
            }
            if (minion.Damage == 0 && OfferOn(prompt, minion) is { } first) return Decision.Take(first.Id);
            if (OfferOn(prompt, villain) is not { } second) return null;
            duringSecondChoice = StateFields.Modified(world, hero, "attack", world.Facts, world.Players);
            return Decision.Take(second.Id);
        });

        Assert.Equal(1, bonuses);
        Assert.Equal(1, minion.Damage);
        Assert.Equal(printed + 2, duringSecondChoice);
        Assert.Equal(printed + 2, villain.Damage);
        // "After this card attacks" came once, after the second instance.
        Assert.False(endedBeforeSecondInstance);
        Assert.Equal(1, source.Tokens.GetValueOrDefault("c_ended"));
        // And the attack did end: what lasted for it is gone.
        Assert.Equal(printed, StateFields.Modified(world, hero, "attack", world.Facts, world.Players));
        Assert.Empty(world.Effects.Registered);
    }

    [Fact]
    [Rule("rr:thwart.2")]
    [Rule("rr:thwart.2.1")]
    [Rule("rr:lasting-effects.5")]
    public void AThwartThatStopsForAChoiceKeepsWhatLastsForItUntilItsEffectHasFinished()
    {
        // rr:thwart.2: "resolving that ability is considered to thwart the specified scheme",
        // and .2.1: it "is considered a single thwart, even if that thwart removes multiple
        // instances of threat". "+2 THW for that thwart" lasts through the second instance.
        var runner = new AbilityRunner(AbilityCatalog.Parse("{\"cards\":[" + TwoInstanceThwart + "]}"));
        var world = Board();
        world.Abilities = runner;
        var hero = world.Seats[0].IdentityCard;
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        main.PlaceTokens("k_threat", 8 - main.Tokens.GetValueOrDefault("k_threat"));
        var side = world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea));
        side.PlaceTokens("k_threat", 3);
        var source = InPlay(world, Bearer, DeckType.SupportsArea);
        var bonus = InPlay(world, Bonus, DeckType.SupportsArea);
        long printed = StateFields.Modified(world, hero, "thwart", world.Facts, world.Players);
        var action = Assert.Single(runner.Actions(world, 0), offer => offer.Card == source.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));

        long duringSecondChoice = -1;
        int bonuses = 0;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, bonus) is { } offered) { bonuses++; return Decision.Take(offered.Id); }
            if (side.Tokens.GetValueOrDefault("k_threat") == 3 && OfferOn(prompt, side) is { } first) return Decision.Take(first.Id);
            if (OfferOn(prompt, main) is not { } second) return null;
            duringSecondChoice = StateFields.Modified(world, hero, "thwart", world.Facts, world.Players);
            return Decision.Take(second.Id);
        });

        Assert.Equal(1, bonuses);
        Assert.Equal(2, side.Tokens.GetValueOrDefault("k_threat"));
        Assert.Equal(printed + 2, duringSecondChoice);
        Assert.Equal(8 - (printed + 2), main.Tokens.GetValueOrDefault("k_threat"));
        Assert.Equal(printed, StateFields.Modified(world, hero, "thwart", world.Facts, world.Players));
        Assert.Empty(world.Effects.Registered);
    }
}
