using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Runs one generated program on every scene and checks each soundness property.</summary>
/// <remarks>
/// The properties, and the property name each failure is filed under:
/// <list type="bullet">
/// <item><c>load</c>, <c>offer</c>, <c>execution</c>: nothing throws except the loader's
/// refusal and <c>RulesNotImplementedException</c>.</item>
/// <item><c>admission</c>: an offered Action changes the state, or what its player knows by a
/// search, when it resolves, and does not
/// raise once offered. rr:initiating-abilities.step.2: "If the card or ability does not have at
/// least one valid target, it cannot be played or initiated." The engine raises before it
/// offers, not after the player has committed.</item>
/// A program with a cost always changes the state by paying it, so <see cref="SoundnessPayment"/>
/// holds its effect to changing something the payment alone does not.</item>
/// <item><c>hidden</c>: whether the Action is offered, and its affordance, do not change when
/// every deck's order is reversed.</item>
/// <item><c>membership</c>: whether the Action is offered, and its affordance, do not change
/// when every card of every deck is replaced by another, each deck keeping its size.</item>
/// <item><c>rng</c>: asking for offers and descriptions draws nothing from the seeded stream;
/// <c>determinism</c>: the same deal and the same answers give the same digest, the same damage
/// and tokens, and the same number of words drawn.</item>
/// <item><c>areas</c>: every area a card entered or left is one the engine's own
/// area-mutation query says the effect may change.</item>
/// <item><c>play</c>: no card that stays in an area outside play has its damage, tokens or
/// recorded state changed. rr:in-play-and-out-of-play.4: "Card abilities only interact with, and
/// can only target, cards that are in play (unless the ability text specifically refers to an
/// out-of-play area)."</item>
/// <item><c>description</c>: an offered Action has a description.</item>
/// <item><c>digest</c>: every change the harness sees is one <c>World.Digest()</c> records, since
/// the determinism property and replay compare digests.</item>
/// </list>
/// </remarks>
internal static class SoundnessProbe
{
    private const int MaximumAnswers = 32;

    internal static IReadOnlyList<SoundnessCell> Run(SoundnessProgram program) => Run(program, SoundnessScenes.Names);

    /// <summary>Runs the program on the scenes named, which a family with scenes of its own gives.</summary>
    internal static IReadOnlyList<SoundnessCell> Run(SoundnessProgram program, IReadOnlyList<string> scenes)
    {
        AbilityProgram compiled;
        try
        {
            compiled = SoundnessBook.Program(program.Effect, cost: program.Cost);
        }
        catch (AbilityException)
        {
            return [.. scenes.Select(scene => new SoundnessCell(scene, program, SoundnessOutcome.RefusedAtLoad, []))];
        }
        catch (Exception error)
        {
            return [.. scenes.Select(scene => new SoundnessCell(scene, program, SoundnessOutcome.RefusedAtLoad,
                [new SoundnessFailure("load", Describe(error))]))];
        }
        var runner = new AbilityRunner(compiled);
        return [.. scenes.Select(scene => Probe(scene, program, compiled, runner))];
    }

    private static SoundnessCell Probe(string scene, SoundnessProgram program, AbilityProgram compiled, AbilityRunner runner)
    {
        var failures = new List<SoundnessFailure>();
        var first = SoundnessScenes.Deal(scene, runner);
        var (offer, view) = Offer(first, runner, failures, out bool raised);
        if (raised) return new(scene, program, SoundnessOutcome.RaisedBeforeOffer, failures);
        CheckHidden("hidden", scene, runner, view, failures, SoundnessScenes.ReverseHiddenOrder);
        CheckMembership(scene, runner, view, failures);
        if (offer is null) return new(scene, program, SoundnessOutcome.NotOffered, failures);

        var twin = SoundnessScenes.Deal(scene, runner);
        var ability = compiled.On(SoundnessBook.Mover)[0];
        var declared = SoundnessAreaDeclaration.Declared(twin, compiled, runner, ability.Effect, failures, ability.Cost);
        long drawn = Resolve(first, runner, offer.Value, declared, failures);
        if (drawn >= 0) CheckTwin(first, twin, runner, failures);
        if (drawn >= 0 && program.Cost is { } cost) SoundnessPayment.Check(scene, cost, first.World, failures);
        return new(scene, program, SoundnessOutcome.Ran, failures, Math.Max(drawn, 0));
    }

    // Deals the scene again, changes only what the hidden decks hide, and compares the offer.
    private static void CheckHidden(string property, string scene, AbilityRunner runner, string view,
        List<SoundnessFailure> failures, Action<World> hide)
    {
        string changed = View(scene, runner, hide);
        if (view != changed)
            failures.Add(new(property, $"offered {view} as dealt, {changed} with the decks changed"));
    }

    /// <summary>Compares the mover's offer on boards whose hidden decks hold other cards.</summary>
    /// <remarks>
    /// Twice: the dealt board against the same board with every deck's cards replaced, which
    /// takes away every match a deck held, and two boards of equal decks of which one holds
    /// every printed face and the other one face, which adds every match.
    /// </remarks>
    internal static void CheckMembership(string scene, AbilityRunner runner, string view, List<SoundnessFailure> failures)
    {
        CheckHidden("membership", scene, runner, view, failures, SoundnessScenes.ReplaceHiddenMembership);
        string none = View(scene, runner, world => SoundnessScenes.FillHiddenDecks(world, everyFace: false));
        string every = View(scene, runner, world => SoundnessScenes.FillHiddenDecks(world, everyFace: true));
        if (none != every)
            failures.Add(new("membership", $"offered {none} with decks of one face, {every} with decks of every face"));
    }

    private static string View(string scene, AbilityRunner runner, Action<World> change)
    {
        var changed = SoundnessScenes.Deal(scene, runner);
        change(changed.World);
        return Offer(changed, runner, [], out _).View;
    }

    // Resolves the offer and checks what changed; the words drawn, or -1 when it did not finish.
    private static long Resolve(CanonicalCoreScene first, AbilityRunner runner, PendingAbility offer,
        IReadOnlySet<DeckType>? declared, List<SoundnessFailure> failures)
    {
        var world = first.World;
        var areas = AreasOf(world);
        string digest = world.Digest().Canonical(), unregistered = Unregistered(world);
        var cards = PerCard(world);
        long drawn = world.Random.Generator.WordsConsumed;
        _ = Searched(world);
        if (!Execute(first, runner, offer, failures)) return -1;
        // rr:search: a search lets the resolving player "look at each of the cards in the searched
        // area", so one that finds nothing has still changed what that player knows.
        if (digest == world.Digest().Canonical() && unregistered == Unregistered(world) && !Searched(world))
            failures.Add(new("admission", "offered, and resolving it changed nothing"));
        var unseen = PerCard(world).Where(after => cards.TryGetValue(after.Key, out var before)
            && before.Unregistered != after.Value.Unregistered && before.Recorded == after.Value.Recorded).ToList();
        if (unseen.Count > 0)
            failures.Add(new("digest", "resolving it changed damage or tokens the state digest does not record"));
        CheckOutsidePlay(world, areas, cards, failures);
        var undeclared = ChangedAreas(areas, world).Except(declared ?? ChangedAreas(areas, world)).ToList();
        if (undeclared.Count > 0)
            failures.Add(new("areas", "changed " + string.Join(",", undeclared) + ", which the query does not declare"));
        return world.Random.Generator.WordsConsumed - drawn;
    }

    // A card that stays where it was outside play keeps its damage, tokens and recorded state.
    private static void CheckOutsidePlay(World world, Dictionary<int, Area> areas,
        Dictionary<int, (string Unregistered, string Recorded)> cards, List<SoundnessFailure> failures)
    {
        bool touched = PerCard(world).Any(after => cards.TryGetValue(after.Key, out var before) && before != after.Value
            && areas[after.Key] is var area && !DeckTypes.IsInPlay(area.Type)
            && ReferenceEquals(area, world.Cards[after.Key].Area));
        if (touched) failures.Add(new("play", "resolving it changed a card that stayed outside play"));
    }

    // The same deal given the same answers ends in the same state, having drawn as many words.
    private static void CheckTwin(CanonicalCoreScene first, CanonicalCoreScene twin, AbilityRunner runner,
        List<SoundnessFailure> failures)
    {
        var (offer, _) = Offer(twin, runner, [], out _);
        if (offer is null || !Execute(twin, runner, offer.Value, [])) return;
        if (Observed(twin.World) != Observed(first.World))
            failures.Add(new("determinism", "two runs of one deal ended in different states"));
    }

    /// <summary>Everything the harness compares of a board: its digest, each card's damage and tokens, and the words drawn.</summary>
    internal static string Observed(World world) =>
        world.Digest().Canonical() + Unregistered(world) + world.Random.Generator.WordsConsumed;

    internal static (PendingAbility? Offer, string View) Offer(CanonicalCoreScene scene, AbilityRunner runner,
        List<SoundnessFailure> failures, out bool raised) =>
        Offer(scene.World, scene.Find(new SceneCard(SoundnessBook.Mover)), runner, failures, out raised);

    /// <summary>The first of a card's Action offers, and a text that holds everything a player sees of them all.</summary>
    internal static (PendingAbility? Offer, string View) Offer(World world, Card mover, AbilityRunner runner,
        List<SoundnessFailure> failures, out bool raised)
    {
        raised = false;
        long drawn = world.Random.Generator.WordsConsumed;
        try
        {
            var offers = runner.Actions(world, 0).Where(item => item.Card == mover.ObjectId).ToList();
            var affordances = offers.Select(item => runner.Describe(world, item)).ToList();
            if (world.Random.Generator.WordsConsumed != drawn)
                failures.Add(new("rng", $"offering drew {world.Random.Generator.WordsConsumed - drawn} words"));
            foreach (var affordance in affordances.Where(item => string.IsNullOrWhiteSpace(item.Description)))
                failures.Add(new("description", $"'{affordance.Label}' has no description"));
            return (offers.Count == 0 ? null : offers[0], offers.Count == 0 ? "nothing" : JsonSerializer.Serialize(affordances));
        }
        catch (RulesNotImplementedException)
        {
            raised = true;
            return (null, "raised");
        }
        catch (Exception error)
        {
            failures.Add(new("offer", Describe(error)));
            return (null, "threw");
        }
    }

    internal static bool Execute(CanonicalCoreScene scene, AbilityRunner runner, PendingAbility offer,
        List<SoundnessFailure> failures)
    {
        try
        {
            var world = scene.World;
            runner.ExecuteAction(world, new PlayerAction(offer, [], []));
            // Every prompt the resolution raises is answered by one seeded policy, the same
            // for both runs of a deal, so the two runs are given the same answers.
            var policy = new ActingPolicy((int)SoundnessGrammar.Seed, declineOneIn: int.MaxValue);
            for (int answered = 0; answered < MaximumAnswers; answered++)
            {
                if (Sequence.Work(world, world.Facts, runner, []) is not { } asked) return true;
                Sequence.Answer(world, world.Facts, runner, asked, policy.Answer(asked), []);
            }
            failures.Add(new("execution", $"still asking after {MaximumAnswers} answers"));
            return false;
        }
        catch (RulesNotImplementedException error)
        {
            failures.Add(new("admission", "offered, then raised: " + error.Message));
        }
        catch (Exception error)
        {
            failures.Add(new("execution", Describe(error)));
        }
        return false;
    }

    private static Dictionary<int, Area> AreasOf(World world) =>
        world.Cards.ToDictionary(card => card.ObjectId, card => card.Area);

    private static SortedSet<DeckType> ChangedAreas(Dictionary<int, Area> before, World world)
    {
        var changed = new SortedSet<DeckType>();
        foreach (var card in world.Cards)
        {
            if (!before.TryGetValue(card.ObjectId, out var area))
            {
                changed.Add(card.Area.Type);
            }
            else if (!ReferenceEquals(area, card.Area))
            {
                changed.Add(area.Type);
                changed.Add(card.Area.Type);
            }
        }
        return changed;
    }

    // The damage and tokens on every card, read from the card rather than the digest. They are
    // compared beside the digest, so a change the digest misses is reported. The digest
    // records damage as remaining health, which stops at zero (docs/state-digest-v4.md).
    internal static string Unregistered(World world) => string.Concat(world.Cards.Select(card => card.ObjectId + ":" + Unregistered(card) + ";"));

    private static string Unregistered(Card card) => card.Damage + ":" + string.Join(",",
        card.Tokens.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value));

    // Each card's damage and tokens beside what the digest records of it: where it is, which
    // way up, and its registered fields. A card whose damage or tokens change while its
    // record stays the same is a change the digest misses, whatever else changed.
    internal static Dictionary<int, (string Unregistered, string Recorded)> PerCard(World world)
    {
        var records = world.Digest().Cards.ToDictionary(record => record.Id);
        return world.Cards.ToDictionary(card => card.ObjectId, card => (Unregistered(card),
            records.TryGetValue(card.ObjectId, out var record)
                ? record.Zone + ":" + record.Host + ":" + record.FaceUp + ":" + string.Join(",",
                    record.Fields.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value))
                : "unrecorded"));
    }

    // Whether a search has been recorded since this was last asked: a resolve takes the signals the world holds.
    internal static bool Searched(World world) =>
        new Resolution(world, null, []).Information.Any(signal => signal.Kind == InformationKind.Search);

    internal static string Describe(Exception error) => error.GetType().Name + ": " + error.Message;
}
