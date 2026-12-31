using System.Text.Json;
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

/// <summary>What lasts "for this attack" or "for this thwart" ends with that one activity, however activities nest.</summary>
/// <remarks>
/// Shipped rows (Last Stand 15029, Charge 01099) beside synthetic rows on boards that are not
/// played scenarios: the synthetic rows make an attack inside another attack, which no shipped
/// row does, so the general shape is held where shipped cards cannot reach it yet.
/// </remarks>
public sealed class ActivityLifetimeTests
{
    private const string LastStand = "15029";
    private const string Charge = "01099";
    private const string Ally = "01058";
    private const string Minion = "01110";
    private const string Bearer = "01092";
    private const string Second = "01091";

    // Synthetic: when an ally you control attacks, make an attack of 1 damage on a minion engaged with you.
    private const string AttackInsideAnAllysAttack = """
        {"card":"01092","abilities":[{
          "labels":["attack"],
          "trigger":{"event":"WhenAttackInitiated","timing":"Interrupt","actor":{"kind":"ally"},"player":"you"},
          "effect":{"chooseCard":{"from":{"select":{"kind":"minion","engagedWith":"you"}},
            "effect":{"attack":{"target":"chosen","effect":{"dealDamage":{"cards":"chosen","amount":1}}}}}}
        }]}
        """;

    // Synthetic: when the villain attacks, make an attack on it for your hero's ATK; and when
    // this card attacks, your hero gets +2 ATK for that attack. The engine records the card that
    // makes an attack as its attacker.
    private const string AttackInsideTheVillainsAttack = """
        {"card":"01092","abilities":[{
          "labels":["attack"],
          "trigger":{"event":"WhenAttackInitiated","timing":"Interrupt","actor":"theVillain"},
          "effect":{"attack":{"target":"theVillain","effect":{"dealDamage":{"cards":"theVillain",
            "amount":{"measure":{"of": "you", "total": "attack"}}}}}}
        },{
          "trigger":{"event":"WhenAttackInitiated","timing":"Interrupt","actor":"this"},
          "effect":{"grant":{"card":"you","keyword":"attack","amount":2,"during":"attack"}}
        }]}
        """;

    // Synthetic: when an ally you control attacks, deal 9 damage to the enemy it attacks.
    private const string DefeatTheAttackedEnemy = """
        {"card":"01092","abilities":[{
          "trigger":{"event":"WhenAttackInitiated","timing":"Interrupt","actor":{"kind":"ally"},"player":"you"},
          "effect":{"dealDamage":{"cards":"trigger.target","amount":9}}
        }]}
        """;

    // Synthetic: when your hero uses its basic thwart, it gets +2 THW for that thwart; and the
    // same grant as an Action, which no thwart is in progress for.
    private const string ThwartBonus = """
        {"card":"01092","abilities":[{
          "trigger":{"event":"WhenCharacterThwarts","source":"basicPower","timing":"Interrupt","player":"you"},
          "effect":{"grant":{"card":"you","keyword":"thwart","amount":2,"during":"thwart"}}
        }]},
        {"card":"01091","abilities":[{
          "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          "effect":{"grant":{"card":"you","keyword":"thwart","amount":2,"during":"thwart"}}
        }]}
        """;

    // Synthetic: after an ally you control attacks, deal 1 damage to the villain. (Max 1 per attack.)
    private const string OncePerAttackAfterItEnds = """
        {"card":"01092","abilities":[{
          "trigger":{"event":"WhenAttackEnds","timing":"Response","actor":{"kind":"ally"},"player":"you"},
          "maxPerAttack":1,
          "effect":{"dealDamage":{"cards":"theVillain","amount":1}}
        }]}
        """;

    [Fact]
    [Rule("rr:lasting-effects.5")]
    public void AUseCountedAgainstAnAttackThatHasEndedIsForgottenWithThePhase()
    {
        // "(Max 1 per attack.)" used in the window after the attack ends: the use is counted
        // against that attack, which is over and can no longer end the record. Ending it with
        // the phase is the engine's bound; rr:lasting-effects.5: "A lasting effect expires as
        // soon as the timing point specified by its duration is reached."
        var runner = Runner(OncePerAttackAfterItEnds);
        var world = Board();
        world.Abilities = runner;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var ally = InPlay(world, Ally, DeckType.AlliesArea);
        var after = InPlay(world, Bearer, DeckType.SupportsArea);
        long attack = StateFields.Modified(world, ally, "attack", world.Facts, world.Players);
        AllyBasicPowers.AllyPower(world, world.Facts, ally, villain, BasicPowers.AttackVerb, []);
        int taken = 0;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, after) is not { } take) return null;
            taken++;
            return Decision.Take(take.Id);
        });

        // Offered once for that attack, and not again in the same window.
        Assert.Equal(1, taken);
        Assert.Equal(attack + 1, villain.Damage);
        var record = Assert.Single(world.Effects.Registered);
        Assert.Equal(TimingPoints.EndOfPhase, record.Lasts?.Until);

        world.Effects.Expire(TimingPoints.EndOfPhase, []);
        Assert.Empty(world.Effects.Registered);
    }

    [Fact]
    [Rule("rr:lasting-effects.5")]
    [Rule("rr:delayed-effect.1")]
    public void AnAttackMadeInsideAnotherPlayersAttackLeavesTheOuterAttacksEffectsInForce()
    {
        // rr:lasting-effects.5: "A lasting effect expires as soon as the timing point specified by
        // its duration is reached." Last Stand: "it gets +3 ATK for that attack. After that attack
        // resolves, discard that ally." The attack inside ends first; it is not "that attack".
        var runner = Runner(AttackInsideAnAllysAttack, LastStand);
        var world = Board();
        world.Abilities = runner;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var ally = InPlay(world, Ally, DeckType.AlliesArea);
        var inner = InPlay(world, Bearer, DeckType.SupportsArea);
        var minion = Engaged(world, Minion);
        var stand = world.CreateCard(LastStand, world.Seats[0].Hand);
        long attack = world.Facts.PrintedValue(Ally, "ATK", world.Players);
        AllyBasicPowers.AllyPower(world, world.Facts, ally, villain, BasicPowers.AttackVerb, []);
        var played = new List<string>();
        Drive(world, runner, prompt =>
        {
            // Last Stand first, so its effects exist when the inner attack begins and ends.
            if (OfferOn(prompt, stand) is { } play) { played.Add("stand"); return Decision.Take(play.Id); }
            if (played.Contains("stand") && !played.Contains("inner") && OfferOn(prompt, inner) is { } make)
            {
                played.Add("inner");
                return Decision.Take(make.Id);
            }
            if (prompt.Affordances.FirstOrDefault(offer => offer.AnchorId == minion.ObjectId) is { } target)
                return Decision.Take(target.Id);
            return null;
        });

        Assert.Equal(["stand", "inner"], played);
        Assert.Equal(1, minion.Damage);
        // The outer attack still has its bonus, and its delayed discard waited for its own end.
        Assert.Equal(attack + 3, villain.Damage);
        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Empty(world.Effects.Registered);
    }

    [Fact]
    [Rule("rr:lasting-effects.5")]
    [Rule("rr:overkill.1")]
    public void AnAttackMadeInsideAnEnemysAttackEndsItsOwnEffectsAndNotTheEnemys()
    {
        // "+2 ATK for that attack" names the hero's attack. When it ends the bonus is gone,
        // although the villain's attack it was made in is still in progress; and what the
        // villain's attack gained (Charge: "the attack gains overkill") is still there.
        var runner = Runner(AttackInsideTheVillainsAttack, Charge);
        var world = Board();
        world.Abilities = runner;
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var charge = world.CreateCard(Charge, world.AreaOf(DeckType.UpgradesArea, villain.Area.PlayArea, host: villain.ObjectId));
        var inner = InPlay(world, Bearer, DeckType.SupportsArea);
        long printed = StateFields.Modified(world, hero, "attack", world.Facts, world.Players);
        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 2, Subject: villain.ObjectId, Seat: 0));
        long after = -1;
        int taken = 0;
        bool? enemyAttackKeepsOverkill = null;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, inner) is { } make) { taken++; return Decision.Take(make.Id); }
            if (villain.Damage > 0 && after < 0 && world.Attack is { } live)
            {
                after = StateFields.Modified(world, hero, "attack", world.Facts, world.Players);
                enemyAttackKeepsOverkill = live.Granted.Contains(Keywords.Overkill);
            }
            return null;
        });

        // The attack, then its bonus. The hero's attack dealt its ATK with the bonus that lasted for it.
        Assert.Equal(2, taken);
        Assert.Equal(printed + 2, villain.Damage);
        // Read while the villain's attack was still in progress, after the hero's attack ended.
        Assert.Equal(printed, after);
        Assert.True(enemyAttackKeepsOverkill);
        // rr:overkill.1 defines the keyword on "this attack": Rhino himself never had it.
        Assert.False(Keywords.Has(world, villain, Keywords.Overkill, world.Facts));
        Assert.Equal(DeckType.EncounterDiscardPile, charge.Area.Type);
        Assert.Empty(world.Effects.Registered);
    }

    [Fact]
    [Rule("rr:consequential-damage.2")]
    [Rule("rr:consequential-damage.2.1")]
    [Rule("rr:lasting-effects.5")]
    public void AnAbortedBasicAttackEndsWhatLastedForItAndDropsWhatWaitedForItToResolve()
    {
        // rr:consequential-damage.2.1: "That ally is not considered to have attacked or thwarted
        // for the purpose of other abilities." The attack is over, so "+3 ATK for that attack" is
        // over; it never resolves, so "After that attack resolves, discard that ally" never comes
        // due. Dropping it is the engine's reading.
        var runner = Runner(DefeatTheAttackedEnemy, LastStand);
        var world = Board();
        world.Abilities = runner;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var ally = InPlay(world, Ally, DeckType.AlliesArea);
        var kill = InPlay(world, Bearer, DeckType.SupportsArea);
        var minion = Engaged(world, Minion);
        var stand = world.CreateCard(LastStand, world.Seats[0].Hand);
        long attack = StateFields.Modified(world, ally, "attack", world.Facts, world.Players);
        AllyBasicPowers.AllyPower(world, world.Facts, ally, minion, BasicPowers.AttackVerb, []);
        bool stood = false;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, stand) is { } play) { stood = true; return Decision.Take(play.Id); }
            return stood && OfferOn(prompt, kill) is { } defeat ? Decision.Take(defeat.Id) : null;
        });

        Assert.True(stood);
        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.Equal(0, ally.Damage);
        Assert.Equal(attack, StateFields.Modified(world, ally, "attack", world.Facts, world.Players));
        Assert.Empty(world.Effects.Registered);

        // A later attack by someone else is not "that attack": the ally stays.
        BasicPowers.BasicAttack(world, world.Facts, 0, villain, []);
        Drive(world, runner, _ => null);
        Assert.True(villain.Damage > 0);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
    }

    [Fact]
    [Rule("rr:thwart.2.1")]
    [Rule("rr:lasting-effects.5")]
    [Rule("rr:lasting-effects.6")]
    public void AGrantForThisThwartEndsWithTheThwartAndCannotBeginOutsideOne()
    {
        // rr:lasting-effects.6: "A lasting effect that expires at the end of a specified time
        // period can only be initiated during that time period."
        var runner = Runner(ThwartBonus);
        var world = Board();
        world.Abilities = runner;
        var hero = world.Seats[0].IdentityCard;
        var scheme = world.TheCardIn(DeckType.MainSchemesArea)!;
        scheme.PlaceTokens("k_threat", 6);
        var bonus = InPlay(world, Bearer, DeckType.SupportsArea);
        var action = InPlay(world, Second, DeckType.SupportsArea);
        long thwart = StateFields.Modified(world, hero, "thwart", world.Facts, world.Players);
        Assert.DoesNotContain(runner.Actions(world, 0), offer => offer.Card == action.ObjectId);

        BasicPowers.BasicThwart(world, world.Facts, 0, scheme, []);
        bool taken = false;
        Drive(world, runner, prompt =>
        {
            if (OfferOn(prompt, bonus) is not { } take) return null;
            taken = true;
            return Decision.Take(take.Id);
        });

        Assert.True(taken);
        Assert.Equal(6 - (thwart + 2), scheme.Tokens["k_threat"]);
        Assert.Equal(thwart, StateFields.Modified(world, hero, "thwart", world.Facts, world.Players));
        Assert.Empty(world.Effects.Registered);
    }

    // The named shipped rows, read from the book, beside the synthetic rows.
    private static AbilityRunner Runner(string synthetic, params string[] shipped)
    {
        using var book = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        var rows = book.RootElement.GetProperty("cards").EnumerateArray()
            .Where(row => shipped.Contains(row.GetProperty("card").GetString()))
            .Select(row => row.GetRawText()).ToList();
        Assert.Equal(shipped.Length, rows.Count);
        return new(AbilityCatalog.Parse("{\"cards\":[" + string.Join(",", rows.Append(synthetic)) + "]}"));
    }
}
