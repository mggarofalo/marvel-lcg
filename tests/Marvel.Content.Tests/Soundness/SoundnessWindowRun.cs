using System.Text.Json;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>One game from a scene's deal through a producer's occurrence, stopped at the window a generated ability waits in.</summary>
/// <remarks>
/// Before that window the player answers as the producer says, takes the program's prelude if
/// it has one, and declines every other opportunity. After it, every opportunity is declined
/// and every other prompt is answered by one seeded policy, the same for each run of a deal.
/// </remarks>
internal sealed class SoundnessWindowRun
{
    private const int MaximumAnswers = 64;

    private readonly SoundnessWindowProgram program;
    private readonly AbilityRunner runner;
    private readonly ActingPolicy policy = new((int)SoundnessGrammar.Seed, declineOneIn: int.MaxValue);
    private readonly List<Card> hidden;
    private bool asked;

    internal SoundnessWindowRun(string scene, SoundnessWindowProgram program, AbilityRunner runner, Action<World>? change = null)
    {
        this.program = program;
        this.runner = runner;
        Scene = SoundnessScenes.Deal(scene, runner);
        change?.Invoke(World);
        hidden = [.. SoundnessScenes.HiddenDecks(World).SelectMany(deck => deck.Cards)];
    }

    internal CanonicalCoreScene Scene { get; }

    internal World World => Scene.World;

    internal SoundnessParticipants Participants { get; } = new();

    /// <summary>The card that carries the generated ability.</summary>
    internal Card Bearer => program.Bearer == SoundnessWindowBook.OnIdentity
        ? World.Seats[0].IdentityCard
        : Scene.Find(new SceneCard(SoundnessBook.Mover));

    /// <summary>The witness's offer in the program's window, once reached.</summary>
    internal Prompt? Stop { get; private set; }

    /// <summary>The occurrence whose window the run stopped in.</summary>
    internal Occurrence? Occurrence { get; private set; }

    /// <summary>Whether reaching the window raised <c>RulesNotImplementedException</c>.</summary>
    internal bool Raised { get; private set; }

    /// <summary>Where each card was when the run stopped in the window.</summary>
    internal Dictionary<int, string> AreasAtStop { get; private set; } = [];

    /// <summary>Each card's damage and tokens when the run stopped in the window.</summary>
    internal string TokensAtStop { get; private set; } = string.Empty;

    /// <summary>Whether a forced program was offered as a choice at any prompt.</summary>
    internal bool AskedForced => program.Forced && asked;

    /// <summary>Whether the optional program is offered at the stop.</summary>
    internal bool Offered => !program.Forced && Affordance is not null;

    /// <summary>Whether the forced program has resolved for the window's occurrence by the stop.</summary>
    /// <remarks>
    /// A forced ability resolves without a prompt. rr:triggering-condition.1 lets it resolve once
    /// for an occurrence, and the occurrence records that use, which is what is read here. A
    /// forced program whose effect is not known to change the board is taken to have resolved,
    /// and is then compared with the game without it.
    /// </remarks>
    internal bool Resolved => program.Forced && (!program.AlwaysAdmitted
        || !Occurrence!.MayTrigger(program.Kind, new PendingAbility(Bearer.ObjectId, program.Timing, 0)));

    /// <summary>Whether an always-admitted forced program left its counter without a use recorded for this occurrence.</summary>
    /// <remarks>It resolved for another occurrence of the same triggering condition, or for one participant of this one, and nothing is expected of it here.</remarks>
    internal bool ResolvedElsewhere => program.Forced && program.AlwaysAdmitted && !Resolved
        && World.Seats[0].IdentityCard.Tokens.Any(token => token.Key.EndsWith(SoundnessWindowGrammar.Marker, StringComparison.Ordinal) && token.Value > 0);

    /// <summary>Whether the program is offered or, if forced, has resolved.</summary>
    internal bool Triggered => program.Forced ? Resolved : Offered;

    /// <summary>Everything the player sees at the stop, and whether a forced program resolved.</summary>
    /// <remarks>
    /// An offer's handle is left out. Two offers on one card are told apart by a handle allocated
    /// above the card ids, and the membership twins make cards, which no game does.
    /// </remarks>
    internal string View => Stop is null ? Raised ? "raised" : "nothing"
        : JsonSerializer.Serialize(Stop.Affordances.Select(offer => offer with { Id = 0 }))
            + (program.Forced ? " resolved " + Resolved : "");

    /// <summary>Whether every card the hidden decks held at the deal is still in one or facedown.</summary>
    /// <remarks>rr:deck hides a deck's order and membership only until a card is taken from it and shown.</remarks>
    internal bool NothingRevealed
    {
        get
        {
            var decks = SoundnessScenes.HiddenDecks(World);
            return hidden.All(card => !card.FaceUp || decks.Any(deck => ReferenceEquals(deck, card.Area)));
        }
    }

    /// <summary>The program's offer at the stop, or null when it is not offered.</summary>
    internal Affordance? Affordance
    {
        get
        {
            // On the identity the witness has the same timing and comes first.
            int witnesses = program.Bearer == SoundnessWindowBook.OnIdentity ? 1 : 0;
            var own = Own(Stop!).ToList();
            return own.Count > witnesses ? own[^1] : null;
        }
    }

    /// <summary>Plays to the program's window; false when the game ended or raised first.</summary>
    internal bool ToWindow(List<SoundnessFailure> failures)
    {
        try
        {
            Participants.Observe(World);
            SoundnessProducers.Begin(program.Producer, Scene);
            for (int answered = 0; answered < MaximumAnswers; answered++)
            {
                if (Sequence.Work(World, World.Facts, runner, []) is not { } prompt) return false;
                Participants.Observe(World);
                Note(prompt);
                if (IsWindow(prompt))
                {
                    Stop = prompt;
                    Occurrence = World.Windows.Current!.Value.Occurrence;
                    AreasAtStop = Areas(World);
                    TokensAtStop = SoundnessProbe.Unregistered(World);
                    return true;
                }
                Sequence.Answer(World, World.Facts, runner, prompt, Before(prompt), []);
            }
            failures.Add(new("execution", $"still asking after {MaximumAnswers} answers"));
        }
        catch (RulesNotImplementedException)
        {
            Raised = true;
        }
        catch (Exception error)
        {
            // A forced program resolves on the way to its window; an optional one has not been taken yet.
            failures.Add(new(program.Forced ? "execution" : "offer", SoundnessProbe.Describe(error)));
        }
        return false;
    }

    /// <summary>Takes or declines the offer at the stop and plays the game out; false when it did not finish.</summary>
    internal bool Finish(bool take, List<SoundnessFailure> failures)
    {
        try
        {
            var decision = take
                ? policy.Answer(Stop! with { Affordances = [Affordance!], Cancellable = false })
                : Decision.Decline;
            Sequence.Answer(World, World.Facts, runner, Stop!, decision, []);
            for (int answered = 0; answered < MaximumAnswers; answered++)
            {
                if (Sequence.Work(World, World.Facts, runner, []) is not { } prompt) return true;
                Note(prompt);
                Sequence.Answer(World, World.Facts, runner, prompt, After(prompt), []);
            }
            failures.Add(new("execution", $"still asking after {MaximumAnswers} answers"));
        }
        catch (RulesNotImplementedException error)
        {
            failures.Add(new("admission", "offered, then raised: " + error.Message));
        }
        catch (Exception error)
        {
            failures.Add(new("execution", SoundnessProbe.Describe(error)));
        }
        return false;
    }

    /// <summary>Each card's area, spelt so two runs of one deal can be compared.</summary>
    internal static Dictionary<int, string> Areas(World world) => world.Cards.ToDictionary(card => card.ObjectId,
        card => card.Area.Type + "/" + card.Area.PlayArea + "/" + card.Area.Host);

    private bool IsWindow(Prompt prompt) =>
        prompt.Asking == Question.Opportunity
        && World.Windows.Current is { } window && window.Kind == program.Kind && window.Occurrence.Is(program.Event)
        && prompt.Affordances.Any(offer => offer.AnchorId == World.Seats[0].IdentityCard.ObjectId
            && offer.Timing == SoundnessWindowBook.WitnessTiming(program));

    private IEnumerable<Affordance> Own(Prompt prompt) =>
        prompt.Affordances.Where(offer => offer.AnchorId == Bearer.ObjectId && offer.Timing == program.Timing);

    private void Note(Prompt prompt) => asked |= program.Forced && prompt.Asking == Question.Opportunity && Own(prompt).Any();

    private Decision Before(Prompt prompt)
    {
        if (prompt.Asking == Question.Defender) return SoundnessProducers.Defender(program.Producer, prompt);
        if (prompt.Asking != Question.Opportunity) return policy.Answer(prompt);
        var prelude = program.Prelude is null ? null : prompt.Affordances.FirstOrDefault(offer =>
            offer.AnchorId == Bearer.ObjectId && offer.Timing == AbilityType.Interrupt
            && World.Windows.Current is { Kind: WindowKind.Interrupt } window && window.Occurrence.Is(program.Event));
        return prelude is null ? Declined(prompt) : policy.Answer(prompt with { Affordances = [prelude], Cancellable = false });
    }

    private Decision After(Prompt prompt) =>
        prompt.Asking is Question.Opportunity or Question.Defender ? Declined(prompt) : policy.Answer(prompt);

    private static Decision Declined(Prompt prompt) =>
        prompt.Cancellable ? Decision.Decline : Decision.Take(prompt.Affordances[0].Id);
}
