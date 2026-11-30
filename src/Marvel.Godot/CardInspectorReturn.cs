using Godot;

namespace Marvel.Godot;

/// <summary>
/// Where focus returns when a pinned inspection closes: a non-card reference control,
/// a payment control within the same draft, or the board card with the target id.
/// </summary>
internal sealed record CardInspectorReturn(
    int? TargetId,
    Control? Reference,
    string? PaymentControl,
    Marvel.Decisions.DecisionComposer? PaymentDraft);
