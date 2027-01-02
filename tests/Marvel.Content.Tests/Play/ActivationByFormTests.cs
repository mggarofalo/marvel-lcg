using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>An <c>activate</c> with no <c>kind</c>: the attacked player's form decides.</summary>
/// <remarks>Synthetic actions on Aunt May; each player is engaged with a Hydra Bomber (ATK 1, SCH 1). No printed card.</remarks>
public sealed class ActivationByFormTests : CoreCardTestBase
{
    private const string Kindless = """{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}}TARGET}}""";

    // The spelling a kindless activation stands for: the form picks one of two activations.
    private const string Spelled = """
        {"if":{"test":{"inForm":{"player":"you","form":"hero"}},
          "then":{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"kind":"attack"TARGET}},
          "else":{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"kind":"scheme"TARGET}}}}
        """;

    [Theory]
    [InlineData(true, "")]
    [InlineData(true, ",\"target\":\"you\"")]
    [InlineData(false, "")]
    [InlineData(false, ",\"target\":\"you\"")]
    [Rule("rr:activation.1")]
    [Rule("rr:activation.2")]
    public void TheAttackedPlayersFormDecidesWhetherTheEnemyAttacksOrSchemes(bool hero, string target)
    {
        // rr:activation.1: "If the player is in hero form, the villain attacks."
        // rr:activation.2: "If the player is in alter-ego form, the villain schemes."
        var (world, events, main) = Resolve(Kindless.Replace("TARGET", target, StringComparison.Ordinal), hero);

        Assert.Equal(hero ? 1 : 0, events.OfType<AttackBoundary>().Count(boundary => boundary.Started));
        Assert.Equal(hero ? 1 : 0, world.Seats[0].IdentityCard.Damage);
        Assert.Equal(hero ? 0 : 1, main.Tokens.GetValueOrDefault("k_threat"));
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [Rule("rr:activation.1")]
    [Rule("rr:activation.2")]
    [Rule("rr:player-elimination.5")]
    public void AKindlessActivationPlaysTheGameTheSpelledFormTestPlays(bool hero, bool eliminatedFirst)
    {
        // The form is read when the effect schedules its activations, the moment the `if` of
        // the spelled row read it; so the two rows give one transcript, an eliminated player
        // (rr:player-elimination.5, "resolve the entire ability") included.
        string prefix = eliminatedFirst ? """{"seq":[{"dealDamage":{"cards":"you","amount":30}},""" : "";
        string suffix = eliminatedFirst ? "]}" : "";
        string Row(string spelling) => prefix + spelling.Replace("TARGET", "", StringComparison.Ordinal) + suffix;

        var (folded, foldedEvents, _) = Resolve(Row(Kindless), hero);
        var (spelled, spelledEvents, _) = Resolve(Row(Spelled), hero);

        Assert.Equal(spelledEvents.Select(e => e.ToString()), foldedEvents.Select(e => e.ToString()));
        Assert.Equal(spelled.Digest().Canonical(), folded.Digest().Canonical());
        Assert.Equal(eliminatedFirst, folded.Seats[0].Eliminated);
    }

    [Fact]
    [Rule("rr:activation.1")]
    [Rule("rr:activation.2")]
    public void EachPlayersOwnFormDecidesTheActivationAgainstThem()
    {
        // Synthetic: "Each minion activates against the player it is engaged with." The first player is in hero
        // form and is attacked; the second is in alter-ego form and is schemed against.
        var (world, events, main) = Resolve(
            """{"eachPlayer":{"effect":{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"target":"you"}}}}""", hero: true, otherHero: false);

        Assert.Equal(1, events.OfType<AttackBoundary>().Count(boundary => boundary.Started));
        Assert.Equal(1, world.Seats[0].IdentityCard.Damage);
        Assert.Equal(0, world.Seats[1].IdentityCard.Damage);
        Assert.Equal(1, main.Tokens.GetValueOrDefault("k_threat"));
    }

    [Theory]
    [InlineData("""{"activate":{"enemy":{"select":{"kind":"minion","engagedWith":"you"}},"dealBoostCards":"false"}}""", "dealBoostCards")]
    [InlineData("""{"activate":{"enemy":{"select":{"kind":"minion"}},"chooseEnemy":"firstPlayer"}}""", "chooseEnemy")]
    public void ASlotThatBelongsToAnAttackIsRefusedWhenTheRowDoesNotNameAnAttack(string effect, string slot)
    {
        // "Do not deal any boost cards for that attack" and the first player's choice among
        // attackers are each printed of an attack. A row whose kind the
        // form decides may scheme, so the loader refuses the slot; which is ours.
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains(slot, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEngagedHeroTargetIsNoWord()
    {
        // "Each minion engaged with a hero attacks that hero" is an eachPlayer around an
        // activate; a target names one character and this names none.
        Assert.Throws<AbilityException>(() =>
        {
            SoundnessBook.Program("""{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"attack","target":"engagedHero"}}""");
        });
    }

    [Fact]
    public void TheRowsPhraseSaysThatTheFormDecides()
    {
        static string Phrase(AbilityActivationKind kind, bool named) => AbilityEffectPhrase.Clause(
            new AbilityEffect.ActivateEnemies(kind, new AbilityCardSelection.Query(AbilityCardQuery.Villain),
                named ? new AbilityCardSelection.Bound(AbilityCardBinding.Defeater) : null, false));

        // With no target the attacked player is the resolving one, and the phrase says so.
        Assert.Equal("make the villain activate against you: attack if that player is in hero form, scheme if in alter-ego form",
            Phrase(AbilityActivationKind.ByForm, named: false));
        Assert.EndsWith(": attack if that player is in hero form, scheme if in alter-ego form",
            Phrase(AbilityActivationKind.ByForm, named: true), StringComparison.Ordinal);
        Assert.DoesNotContain("against you", Phrase(AbilityActivationKind.ByForm, named: true), StringComparison.Ordinal);
        Assert.Equal("make the villain attack", Phrase(AbilityActivationKind.Attack, named: false));
        Assert.Equal("make the villain scheme", Phrase(AbilityActivationKind.Scheme, named: false));
    }

    private static (World World, List<GameEvent> Events, Card Main) Resolve(string effect, bool hero, bool otherHero = true)
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", effect, cost: """{"exhaust":"this"}""", includeAuthored: true);
        var world = new World(Cards, 2);
        foreach (bool inHero in new[] { hero, otherHero })
        {
            var seat = world.CreateSeat($"p{world.Seats.Count}");
            seat.IdentityCard = world.CreateCard("01001a,01001b", seat.Hero);
            if (!inHero) seat.IdentityCard.TurnTo("01001b");
        }
        world.Abilities = runner;
        world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        foreach (var seat in world.Seats)
            world.CreateCard("01110", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(seat.Index)));
        var main = world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        var source = InPlay(world, AuthoredCards.AuntMay);
        // An exhausted hero has no basic defense to declare.
        foreach (var seat in world.Seats) seat.IdentityCard.Exhaust();
        var events = new List<GameEvent>();

        var action = Assert.Single(runner.Actions(world, 0), option => option.Card == source.ObjectId);
        events.AddRange(runner.ExecuteAction(world, new PlayerAction(action, [], [])).Events);
        var prompt = Sequence.Work(world, Cards, runner, events);
        for (int step = 0; prompt is not null; step++)
        {
            Assert.True(step < 40, prompt.Description);
            // Decline what may be declined (a defender); give an order as it is offered.
            var decision = prompt.Affordances is [{ Verb: "Order", Targets: { } targets } order]
                ? new Decision(order.Id, targets.Legal.ToArray()) : Decision.Decline;
            Sequence.Answer(world, Cards, runner, prompt, decision, events);
            prompt = Sequence.Work(world, Cards, runner, events);
        }
        return (world, events, main);
    }
}
