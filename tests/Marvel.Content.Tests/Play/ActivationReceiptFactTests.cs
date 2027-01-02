using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// The facts of one finished activation, read both ways the <c>activation</c> receipt is handed
/// out: by a boost card's effect delayed until after the activation, and by the attacking
/// enemy's own ability when its attack ends. Synthetic rows on 90004 and Rhino; no printed card.
/// </summary>
public sealed class ActivationReceiptFactTests
{
    private static readonly (string Counter, string Measure)[] Readings =
    [
        ("Made", """{"of":"activation"}"""),
        ("Damage", """{"of":"activation","total":"damage"}"""),
        ("Threat", """{"of":"activation","total":"threat"}"""),
        ("Undefended", """{"of":"activation","total":"undefended"}"""),
        ("Defeats", """{"of":"activation","total":"defeats"}"""),
        ("Allies", """{"of":"activation","total":"defeats","kind":"ally"}"""),
        ("Identities", """{"of":"activation","total":"defeats","kind":["hero","alterEgo"]}"""),
        ("AlliesOrMinions", """{"of":"activation","total":"defeats","kind":["minion","ally"]}"""),
    ];

    [Fact]
    [Rule("rr:attack-enemy-activation.7")]
    public void AnAttackThatDefeatsItsDefenderCountsThatCharacterByItsKind()
    {
        // "only when that character is ... defeated by damage from the attack itself".
        var (world, runner, ally) = Board();
        Finish(world, runner, ally, defend: true);

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        foreach (string reader in new[] { "after", "end" })
        {
            Assert.Equal(1, Read(world, reader, "Made"));
            Assert.Equal(5, Read(world, reader, "Damage"));
            Assert.Equal(0, Read(world, reader, "Threat"));
            Assert.Equal(0, Read(world, reader, "Undefended"));
            Assert.Equal(1, Read(world, reader, "Defeats"));
            Assert.Equal(1, Read(world, reader, "Allies"));
            Assert.Equal(0, Read(world, reader, "Identities"));
            Assert.Equal(1, Read(world, reader, "AlliesOrMinions"));
        }
    }

    [Fact]
    [Rule("rr:attack-enemy-activation.4")]
    public void AnAttackNobodyDefendsIsUndefendedAndDefeatsNoOneItDoesNotKill()
    {
        // "If no character was declared the defender of the attack, the attack is considered undefended."
        var (world, runner, ally) = Board();
        Finish(world, runner, ally, defend: false);

        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        foreach (string reader in new[] { "after", "end" })
        {
            Assert.Equal(1, Read(world, reader, "Made"));
            Assert.Equal(5, Read(world, reader, "Damage"));
            Assert.Equal(1, Read(world, reader, "Undefended"));
            Assert.Equal(0, Read(world, reader, "Defeats"));
            Assert.Equal(0, Read(world, reader, "Allies"));
        }
    }

    [Fact]
    [Rule("rr:scheme-enemy-activation.step.3")]
    public void ASchemePlacesThreatAndIsNoAttack()
    {
        var (world, runner, ally) = Board(scheme: true);
        Finish(world, runner, ally, defend: false);

        Assert.DoesNotContain(world.Seats[0].IdentityCard.Tokens.Keys, key => key.StartsWith("c_end", StringComparison.Ordinal));
        Assert.Equal(1, Read(world, "after", "Made"));
        Assert.True(Read(world, "after", "Threat") > 0);
        Assert.Equal(0, Read(world, "after", "Damage"));
        Assert.Equal(0, Read(world, "after", "Undefended"));
        Assert.Equal(0, Read(world, "after", "Defeats"));
    }

    [Fact]
    [Rule("rr:stun-stunned.7")]
    public void AnAttackAStatusCardReplacedWasNotMadeAndHasNoFacts()
    {
        // "the enemy is not considered to have attacked".
        var (world, runner, ally) = Board();
        Statuses.Give(world, world.TheCardIn(DeckType.VillainArea)!, Statuses.Stunned);
        Finish(world, runner, ally, defend: false);

        Assert.Equal(0, world.Seats[0].IdentityCard.Damage);
        Assert.DoesNotContain(world.Seats[0].IdentityCard.Tokens.Keys, key => key.StartsWith("c_", StringComparison.Ordinal));
    }

    private static long Read(World world, string reader, string counter) =>
        world.Seats[0].IdentityCard.Tokens.GetValueOrDefault("c_" + reader + counter);

    private static string Probes(string reader) => "{\"seq\":[" + string.Join(",", Readings.Select(reading =>
        """{"placeCounters":{"card":{"select":{"kind":["hero","alterEgo"]}},"counter":"NAME","count":{"measure":MEASURE}}}"""
            .Replace("NAME", reader + reading.Counter, StringComparison.Ordinal)
            .Replace("MEASURE", reading.Measure, StringComparison.Ordinal))) + "]}";

    private static (World World, AbilityRunner Runner, Card Ally) Board(bool scheme = false)
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"90004","abilities":[{
                "trigger":{"event":"WhenCardRevealed","timing":"Boost","subject":"this"},
                "effect":{"delayUntil":{"after":"activation","effect":AFTER}}}]},
              {"card":"01094","abilities":[{
                "trigger":{"event":"WhenAttackEnds","timing":"ForcedResponse","actor":"this"},
                "effect":END}]}
            ]}
            """.Replace("AFTER", Probes("after"), StringComparison.Ordinal).Replace("END", Probes("end"), StringComparison.Ordinal)));
        var (_, world) = Playing(_ => { }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        Assert.Equal("01094", villain.FaceId);
        var ally = world.CreateCard("01083", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var encounter = world.AreaOf(DeckType.EncounterDeck);
        for (int index = 0; index < 12; index++) world.CreateCard("01087", encounter);
        world.CreateCard("90004", encounter);
        world.Agenda.Abandon();
        world.Agenda.Add(new PhaseStep(scheme ? new EnemySchemeOperation() : new EnemyAttackOperation(), 1, 0,
            Subject: villain.ObjectId, Seat: 0));
        return (world, runner, ally);
    }

    private static void Finish(World world, AbilityRunner runner, Card ally, bool defend)
    {
        var events = new List<GameEvent>();
        for (int index = 0; index < 20; index++)
        {
            var prompt = Sequence.Work(world, world.Facts, runner, events);
            if (prompt is null) return;
            var offer = prompt.Affordances.SingleOrDefault(item => item.AnchorId == ally.ObjectId);
            Sequence.Answer(world, world.Facts, runner, prompt,
                prompt.Asking == Question.Defender && defend && offer is not null ? Decision.Take(offer.Id) : Decision.Decline, events);
        }
        Assert.Fail("The probe did not finish within twenty prompts.");
    }
}
