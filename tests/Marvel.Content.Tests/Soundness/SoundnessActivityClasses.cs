using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>A constant that gives overkill to a class of attacks, read for attacks in the class and outside it.</summary>
/// <remarks>
/// <para>
/// The mover (Black Cat, an ally) holds the constant and two ways to attack beside her basic
/// power: an Action labelled as an attack, and an Interrupt to her own basic attack that makes
/// a labelled attack inside it. Each labelled attack deals 5 damage to the minion engaged on
/// the <c>guarded</c> scene (01101 Hydra Mercenary, 3 hit points). rr:overkill.1: "If this
/// attack defeats a minion, deal the damage beyond its hit points to the villain", so the
/// villain takes the 2 excess damage exactly when that attack is in the class.
/// </para>
/// <para>
/// Each program is held to four things. <c>applies</c>: an attack in the class has the keyword,
/// on the read every damage path uses (<see cref="AttackKeywords.Has"/>) and in a resolved
/// attack. <c>outside</c>: an attack by another character, or made with another source, does
/// not, and no card reads as having the keyword (rr:overkill.1: "this attack"). <c>expiry</c>:
/// once the constant's card has left play no attack has it (rr:constant-abilities). <c>nested</c>:
/// a labelled attack made inside a basic attack is judged as a labelled attack, whatever the
/// attack around it is.
/// </para>
/// Which classes, tests and amounts are drawn is our choice.
/// </remarks>
internal static class SoundnessActivityClasses
{
    internal const string Scene = "guarded";

    private const int Damage = 5;
    private const int MinionHitPoints = 3;
    private const int MaximumAnswers = 64;

    private const string Minion = "{\"select\":{\"kind\":\"minion\",\"engagedWith\":\"you\"}}";
    private const string Holds = "{\"exists\":{\"select\":{\"kind\":\"villain\"}}}";
    private const string Fails = "{\"exists\":{\"select\":{\"kind\":\"sideScheme\"}}}";

    /// <summary>One class, and which attacks it holds: the mover's basic attack, her labelled attack, the identity's basic attack.</summary>
    internal sealed record Drawn(string Name, string Constant, bool MoverBasic, bool MoverLabelled, bool IdentityBasic);

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() => [.. Programs().Select(Probe)]);

    /// <summary>Every cell of the family.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>Each class the form can state of an ally's attacks and of the identity's, alone and under a test.</summary>
    internal static IReadOnlyList<Drawn> Programs()
    {
        string basic = Class("this", "\"basicPower\"");
        string ally = Class("this", "{\"kind\":\"ally\"}");
        return
        [
            new("class(this,basicPower)", basic, MoverBasic: true, MoverLabelled: false, IdentityBasic: false),
            new("class(this,kind=ally)", ally, MoverBasic: false, MoverLabelled: true, IdentityBasic: false),
            new("class(this,kind=upgrade)", Class("this", "{\"kind\":\"upgrade\"}"), false, false, false),
            new("class(this)", Class("this", null), MoverBasic: true, MoverLabelled: true, IdentityBasic: false),
            new("class(you,basicPower)", Class("\"you\"", "\"basicPower\""), false, false, IdentityBasic: true),
            new("if(holds,class(this,kind=ally))", If(Holds, ally), false, MoverLabelled: true, false),
            new("if(fails,class(this,kind=ally))", If(Fails, ally), false, false, false),
            new("if(fails,class(this,basicPower))", If(Fails, basic), false, false, false),
        ];
    }

    private static string Class(string actor, string? source) =>
        "{\"grant\":{\"keyword\":\"overkill\",\"during\":{\"attack\":{\"actor\":"
        + (actor == "this" ? "\"this\"" : actor) + (source is null ? "" : ",\"source\":" + source) + "}}}}";

    private static string If(string test, string then) => "{\"if\":{\"test\":" + test + ",\"then\":" + then + "}}";

    private static string Attack(string target) =>
        "{\"attack\":{\"target\":" + target + ",\"effect\":{\"dealDamage\":{\"cards\":" + target + ",\"amount\":" + Damage + "}}}}";

    // The constant, then the Action, then the Interrupt to the mover's own basic attack.
    private static AbilityProgram Book(Drawn drawn, bool nested) => SoundnessBook.Join(
        "{\"cards\":[{\"card\":\"" + SoundnessBook.Mover + "\",\"abilities\":["
        + "{\"trigger\":{\"timing\":\"Constant\",\"subject\":\"this\"},\"effect\":" + drawn.Constant + "},"
        + (nested
            ? "{\"trigger\":{\"event\":\"WhenAttackInitiated\",\"source\":\"basicPower\",\"timing\":\"Interrupt\",\"actor\":\"this\"},"
                + "\"labels\":[\"attack\"],\"effect\":" + Attack("\"trigger.target\"") + "}"
            : "{\"trigger\":{\"event\":\"WhenActionTriggered\",\"timing\":\"Action\",\"subject\":\"this\"},"
                + "\"labels\":[\"attack\"],\"effect\":{\"chooseCard\":{\"from\":" + Minion + ",\"effect\":" + Attack("\"chosen\"") + "}}}")
        + "]}]}", [SoundnessBook.Mover]);

    private static SoundnessCell Probe(Drawn drawn)
    {
        var program = new SoundnessProgram(drawn.Name, drawn.Constant, Depth: 1);
        var failures = new List<SoundnessFailure>();
        try
        {
            Read(drawn, failures);
            Resolve(drawn, nested: false, failures);
            Resolve(drawn, nested: true, failures);
        }
        catch (AbilityException error)
        {
            return new(Scene, program, SoundnessOutcome.RefusedAtLoad, [new("load", error.Message)]);
        }
        catch (Exception error) when (error is not RulesNotImplementedException)
        {
            failures.Add(new("execution", SoundnessProbe.Describe(error)));
        }
        return new(Scene, program, SoundnessOutcome.Ran, failures);
    }

    // The read every damage path uses, for each attack the family draws, then with the constant's card gone.
    private static void Read(Drawn drawn, List<SoundnessFailure> failures)
    {
        var runner = new AbilityRunner(Book(drawn, nested: false));
        var scene = SoundnessScenes.Deal(Scene, runner);
        var world = scene.World;
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var hero = world.Seats[0].IdentityCard;
        string view = SoundnessProbe.Observed(world);
        Expect(failures, drawn.MoverBasic ? "applies" : "outside", "the mover's basic attack",
            drawn.MoverBasic, AttackKeywords.Has(world, mover, mover, Keywords.Overkill, basic: true));
        Expect(failures, drawn.MoverLabelled ? "applies" : "outside", "the mover's labelled attack",
            drawn.MoverLabelled, AttackKeywords.Has(world, mover, mover, Keywords.Overkill, basic: false));
        Expect(failures, drawn.IdentityBasic ? "applies" : "outside", "the identity's basic attack",
            drawn.IdentityBasic, AttackKeywords.Has(world, hero, hero, Keywords.Overkill, basic: true));
        var other = world.TheCardIn(DeckType.VillainArea)!;
        Expect(failures, "outside", "an attack by a card the class does not name",
            false, AttackKeywords.Has(world, other, other, Keywords.Overkill, basic: true));
        foreach (var card in world.Cards.Where(card => DeckTypes.IsInPlay(card.Area.Type)))
        {
            if (Keywords.Has(world, card, Keywords.Overkill, world.Facts) && !world.Facts.Keywords(card.FaceId).Contains(Keywords.Overkill))
                failures.Add(new("outside", $"'{card.FaceId}' reads as having overkill, which only an attack gains"));
        }
        if (SoundnessProbe.Observed(world) != view) failures.Add(new("purity", "reading the class changed the board"));
        Discard.Card(world, mover, "soundness", []);
        foreach (bool basic in new[] { true, false })
        {
            Expect(failures, "expiry", $"the mover's attack (basic {basic}) once her card has left play",
                false, AttackKeywords.Has(world, mover, mover, Keywords.Overkill, basic));
        }
        Expect(failures, "expiry", "the identity's basic attack once the constant's card has left play",
            false, AttackKeywords.Has(world, hero, hero, Keywords.Overkill, basic: true));
    }

    // One labelled attack resolved: the Action, or the Interrupt inside the mover's basic attack.
    private static void Resolve(Drawn drawn, bool nested, List<SoundnessFailure> failures)
    {
        var runner = new AbilityRunner(Book(drawn, nested));
        var scene = SoundnessScenes.Deal(Scene, runner);
        var world = scene.World;
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var minion = world.Cards.Single(card => card.Area.Type == DeckType.EngagedEnemiesArea);
        long before = villain.Damage;
        string property = nested ? "nested" : drawn.MoverLabelled ? "applies" : "outside";
        if (nested) BasicPowers.AllyPower(world, world.Facts, mover, minion, BasicPowers.AttackVerb, []);
        else
        {
            var (offer, _) = SoundnessProbe.Offer(scene, runner, failures, out _);
            if (offer is null)
            {
                failures.Add(new(property, "the mover's labelled attack was not offered"));
                return;
            }
            runner.ExecuteAction(world, new PlayerAction(offer.Value, [], []));
        }
        var policy = new ActingPolicy((int)SoundnessGrammar.Seed, declineOneIn: int.MaxValue);
        for (int answered = 0; Sequence.Work(world, world.Facts, runner, []) is { } asked; answered++)
        {
            if (answered == MaximumAnswers)
            {
                failures.Add(new("execution", $"still asking after {MaximumAnswers} answers"));
                return;
            }
            Sequence.Answer(world, world.Facts, runner, asked, policy.Answer(asked), []);
        }
        if (DeckTypes.IsInPlay(minion.Area.Type))
        {
            failures.Add(new(property, "the labelled attack did not defeat the minion, so nothing was read"));
            return;
        }
        long excess = drawn.MoverLabelled ? Damage - MinionHitPoints : 0;
        if (villain.Damage - before != excess)
            failures.Add(new(property, $"the villain took {villain.Damage - before} excess damage where the class gives {excess}"));
    }

    private static void Expect(List<SoundnessFailure> failures, string property, string what, bool expected, bool actual)
    {
        if (expected != actual)
            failures.Add(new(property, $"{what} {(actual ? "has" : "does not have")} overkill"));
    }
}
