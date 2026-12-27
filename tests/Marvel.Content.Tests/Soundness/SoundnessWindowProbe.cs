using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Runs one generated window ability on every scene and checks each soundness property in its window.</summary>
/// <remarks>
/// The properties are those of <see cref="SoundnessProbe"/>, read where a window ability shows them:
/// <list type="bullet">
/// <item><c>roles</c>: the ability is offered or, if forced, resolves only when each role it
/// writes holds of the occurrence's participant as <see cref="SoundnessParticipants"/> reads it,
/// and, when its effect can always resolve, whenever they all hold. rr:triggering-condition:
/// "A triggering condition is a specific occurrence that takes place in the game." A forced
/// ability is never offered as a choice. rr:forced.1: forced abilities "must be resolved when
/// their triggering conditions are met".</item>
/// <item><c>hidden</c>, <c>membership</c>: what the window offers does not change with the
/// order or the cards of the hidden decks, while no card of those decks has been shown.</item>
/// <item><c>rng</c>, <c>description</c>: asking what waits in the window draws nothing, and the
/// offer has a description.</item>
/// <item><c>admission</c>: taking an optional ability leaves the game elsewhere than declining
/// it does, and does not raise once offered.</item>
/// <item><c>areas</c>, <c>play</c>, <c>digest</c>: the game that resolved the ability is compared
/// with the game that declined it or, for a forced ability, the game whose book lacks it.
/// Areas and cards outside play are compared only when that other game moves no card after
/// the window, so every difference is the ability's own.</item>
/// <item><c>determinism</c>: the same deal and answers end in the same state.</item>
/// </list>
/// </remarks>
internal static class SoundnessWindowProbe
{
    internal static IReadOnlyList<SoundnessCell> Run(SoundnessWindowProgram program)
    {
        AbilityProgram compiled, without;
        try
        {
            compiled = SoundnessWindowBook.Program(program);
            without = SoundnessWindowBook.Program(program, withProgram: false);
        }
        catch (AbilityException)
        {
            return [.. SoundnessScenes.Names.Select(scene => new SoundnessCell(scene, program.Program, SoundnessOutcome.RefusedAtLoad, []))];
        }
        catch (Exception error)
        {
            return [.. SoundnessScenes.Names.Select(scene => new SoundnessCell(scene, program.Program, SoundnessOutcome.RefusedAtLoad,
                [new SoundnessFailure("load", SoundnessProbe.Describe(error))]))];
        }
        var books = (Program: compiled, Runner: new AbilityRunner(compiled), Without: new AbilityRunner(without));
        return [.. SoundnessScenes.Names.Select(scene => Probe(scene, program, books))];
    }

    private static SoundnessCell Probe(string scene, SoundnessWindowProgram program,
        (AbilityProgram Program, AbilityRunner Runner, AbilityRunner Without) books)
    {
        var failures = new List<SoundnessFailure>();
        var first = new SoundnessWindowRun(scene, program, books.Runner);
        if (!first.ToWindow(failures))
        {
            return new(scene, program.Program,
                first.Raised ? SoundnessOutcome.RaisedBeforeOffer : SoundnessOutcome.WindowNotReached, failures);
        }
        CheckRoles(program, first, failures);
        CheckOffer(program, first, books.Runner, failures);
        if (first.NothingRevealed) CheckHidden(scene, program, books.Runner, first.View, failures);
        if (!first.Triggered) return new(scene, program.Program, SoundnessOutcome.NotOffered, failures);

        // The game the ability is compared with: the one that declines it, or the one without it.
        var other = new SoundnessWindowRun(scene, program, program.Forced ? books.Without : books.Runner);
        bool compared = other.ToWindow([]);
        var declared = Declared(program, books, program.Forced ? other : first, failures);
        long drawn = first.World.Random.Generator.WordsConsumed;
        _ = SoundnessProbe.Searched(first.World);
        if (!first.Finish(take: !program.Forced, failures)) return new(scene, program.Program, SoundnessOutcome.Ran, failures);
        bool searched = SoundnessProbe.Searched(first.World);
        if (compared && other.Finish(take: false, []))
            SoundnessWindowEffects.Check(program, (first, other, searched), declared, failures);
        CheckTwin(scene, program, books.Runner, first, failures);
        return new(scene, program.Program, SoundnessOutcome.Ran, failures,
            Math.Max(first.World.Random.Generator.WordsConsumed - drawn, 0));
    }

    // A forced program is held to its roles only when its effect is known to leave them alone:
    // it has resolved by the stop, and the board is read after it.
    private static void CheckRoles(SoundnessWindowProgram program, SoundnessWindowRun run, List<SoundnessFailure> failures)
    {
        if (run.AskedForced) failures.Add(new("roles", "a forced ability was offered as a choice"));
        if (program.Forced && !program.AlwaysAdmitted) return;
        string verb = program.Forced ? "resolved" : "offered";
        var broken = Broken(program, run);
        if (run.Triggered && broken.Count > 0)
            failures.Add(new("roles", verb + " though " + string.Join(",", broken) + " does not hold"));
        if (broken.Count == 0 && Owed(program, run))
            failures.Add(new("roles", "not " + verb + " though every role it writes holds"));
    }

    // Whether an ability that did not trigger had to: its effect can always resolve and every role is decided.
    private static bool Owed(SoundnessWindowProgram program, SoundnessWindowRun run) =>
        !run.Triggered && !run.ResolvedElsewhere && program.AlwaysAdmitted
        && program.Roles.All(role => run.Participants.Holds(run.World, run.Occurrence!, role, run.Bearer) is not null);

    // What stops the trigger answering the occurrence: its card out of play, or a role that does not hold.
    private static List<string> Broken(SoundnessWindowProgram program, SoundnessWindowRun run)
    {
        var broken = program.Roles
            .Where(role => run.Participants.Holds(run.World, run.Occurrence!, role, run.Bearer) == false)
            .Select(role => role.Name + "=" + role.Form).ToList();
        if (!run.Participants.InPlay(run.Bearer)) broken.Add("its card in play");
        return broken;
    }

    // Asking again what waits in the window draws nothing, and the program's offer is described.
    private static void CheckOffer(SoundnessWindowProgram program, SoundnessWindowRun run, AbilityRunner runner,
        List<SoundnessFailure> failures)
    {
        var world = run.World;
        long drawn = world.Random.Generator.WordsConsumed;
        foreach (var waiting in runner.Waiting(world, run.Occurrence!, program.Kind)) _ = runner.Describe(world, waiting);
        if (world.Random.Generator.WordsConsumed != drawn)
            failures.Add(new("rng", $"asking what waits drew {world.Random.Generator.WordsConsumed - drawn} words"));
        if (!program.Forced && run.Affordance is { } offer && string.IsNullOrWhiteSpace(offer.Description))
            failures.Add(new("description", $"'{offer.Label}' has no description"));
    }

    private static void CheckHidden(string scene, SoundnessWindowProgram program, AbilityRunner runner, string view,
        List<SoundnessFailure> failures)
    {
        string View(Action<World> change)
        {
            var changed = new SoundnessWindowRun(scene, program, runner, change);
            changed.ToWindow([]);
            return changed.View;
        }
        string reversed = View(SoundnessScenes.ReverseHiddenOrder);
        if (view != reversed) failures.Add(new("hidden", $"offered {view} as dealt, {reversed} with the decks changed"));
        string replaced = View(SoundnessScenes.ReplaceHiddenMembership);
        if (view != replaced) failures.Add(new("membership", $"offered {view} as dealt, {replaced} with the decks changed"));
        string none = View(world => SoundnessScenes.FillHiddenDecks(world, everyFace: false));
        string every = View(world => SoundnessScenes.FillHiddenDecks(world, everyFace: true));
        if (none != every)
            failures.Add(new("membership", $"offered {none} with decks of one face, {every} with decks of every face"));
    }

    // The engine's area query, asked as the bearer would resolve the ability for the window's occurrence.
    private static IReadOnlySet<DeckType>? Declared(SoundnessWindowProgram program,
        (AbilityProgram Program, AbilityRunner Runner, AbilityRunner Without) books, SoundnessWindowRun at,
        List<SoundnessFailure> failures)
    {
        if (at.Occurrence is not { } occurrence) return null;
        var ability = books.Program.On(at.Bearer.FaceId).Last(written => written.Trigger.Timing == program.Timing);
        var query = new AbilityQueryContext(at.World, at.Bearer, occurrence, 0, at.Bearer.Incarnation, null, null, null, []);
        return SoundnessAreaDeclaration.Declared(query, books.Program, books.Runner, (ability.Effect, ability.Cost), failures);
    }

    private static void CheckTwin(string scene, SoundnessWindowProgram program, AbilityRunner runner,
        SoundnessWindowRun first, List<SoundnessFailure> failures)
    {
        var twin = new SoundnessWindowRun(scene, program, runner);
        if (!twin.ToWindow([]) || !twin.Finish(take: !program.Forced, [])) return;
        if (SoundnessProbe.Observed(twin.World) != SoundnessProbe.Observed(first.World))
            failures.Add(new("determinism", "two runs of one deal ended in different states"));
    }
}
