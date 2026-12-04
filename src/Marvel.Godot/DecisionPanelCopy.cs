using Marvel.Decisions;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Builds the decision-specific labels without owning its controls.</summary>
internal static class DecisionPanelCopy
{
    internal static string TargetProgress(DecisionComposer? composer, TargetSelectionProgress progress) =>
        composer?.Selected?.Verb == "Resolve Mulligans"
            ? $"{progress.Selected} replacements selected"
            : composer?.Selected?.Verb == Game.EndPhaseVerb
                ? progress.Minimum == 0
                    ? $"{progress.Selected} staged for discard · Optional, up to {progress.Maximum}"
                    : $"{progress.Selected} staged for discard · Choose {progress.Minimum}–{progress.Maximum}"
            : progress.Mode switch
            {
                TargetSelectionMode.None => string.Empty,
                TargetSelectionMode.Grouped => $"Choose one complete group · {progress.Selected} selected",
                _ => progress.Minimum == progress.Maximum
                    ? $"Choose {progress.Minimum} targets · {progress.Selected} selected"
                    : $"Choose {progress.Minimum}–{progress.Maximum} targets · {progress.Selected} selected",
            };

    internal static string TargetAction(DecisionComposer composer, bool selected) => composer.Selected?.Verb switch
    {
        "Resolve Mulligans" => "Replace", "End Phase" => "Stage discard",
        "Attack" => "Attack", "Thwart" => "Thwart", _ => selected ? "Selected" : "Select",
    };

    /// <summary>The commitment control's label for the composed draft.</summary>
    /// <param name="decidingSeat">The deciding seat's public name while another seat is shown, or null.</param>
    internal static string SubmitAction(DecisionComposer composer, WorldDescriptor world, string? decidingSeat = null)
    {
        Affordance selected = composer.Selected!;
        if (composer.Targets.Count == 1 && selected.WindowChoices
                .FirstOrDefault(choice => choice.TargetId == composer.Targets[0]) is { } windowChoice)
            return DecidingSeatWording.Qualify(windowChoice.Label, decidingSeat);
        if (selected.CommitLabel is { Length: > 0 } commitment)
            return DecidingSeatWording.Qualify(commitment, decidingSeat);
        int count = composer.Targets.Count;
        return selected.Verb switch
        {
            "Resolve Mulligans" or "End Phase" when count == 0 => DecidingSeatWording.KeepHand(decidingSeat),
            "Resolve Mulligans" => decidingSeat is { } seat ? DecidingSeatWording.HandCards("Redraw", count, seat)
                : $"Redraw {count} card{(count == 1 ? string.Empty : "s")}",
            "End Phase" => decidingSeat is { } seat ? DecidingSeatWording.HandCards("Discard", count, seat)
                : $"Discard {count}",
            _ => DecidingSeatWording.Qualify(Commitment(selected, composer.Targets, world), decidingSeat),
        };
    }

    private static string Commitment(Affordance selected, IReadOnlyList<int> targets, WorldDescriptor world) =>
        selected.Verb switch
        {
            "Play" => $"Play {PromptPresentation.Describe(selected.AnchorId, world)}",
            Attack.DefenseVerb => $"Defend with {PromptPresentation.Describe(selected.AnchorId, world)}",
            "Attack" when targets.Count == 1 => $"Attack {PromptPresentation.Describe(targets[0], world)}",
            "Thwart" when targets.Count == 1 => $"Thwart {PromptPresentation.Describe(targets[0], world)}",
            _ => DecisionCopy.GenericCommit(selected.Verb, selected.DisplayLabel ?? selected.Label, PromptPresentation.Describe(selected.AnchorId, world)),
        };
}
