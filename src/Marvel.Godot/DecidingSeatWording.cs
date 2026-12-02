using Marvel.View;

namespace Marvel.Godot;

/// <summary>Names the deciding seat on the table's decision controls while another seat's workspace is shown.</summary>
/// <remarks>
/// The table's hand row belongs to the expanded seat, so while another seat is expanded a plain "Keep hand"
/// would sit beside that seat's cards. The words are our choice: hand commitments take the possessive
/// ("Keep Spider-Man's hand"); every other control is prefixed with the seat, as decision receipts are
/// ("Spider-Man: End turn"). The name is the prompt's public seat name, never a private fact.
/// </remarks>
internal static class DecidingSeatWording
{
    /// <summary>The deciding seat's public name while another seat is shown, or null when its controls need no name.</summary>
    internal static string? Elsewhere(PromptPresentation prompt, bool anotherSeatShown) =>
        anotherSeatShown && prompt.Frame.SeatName is { Length: > 0 } name ? name : null;

    /// <summary>A control's label, prefixed with the deciding seat when one is named.</summary>
    internal static string Qualify(string label, string? seat) => seat is null ? label : $"{seat}: {label}";

    /// <summary>Keeps the deciding seat's hand unchanged.</summary>
    internal static string KeepHand(string? seat) => seat is null ? "Keep hand" : $"Keep {seat}'s hand";

    /// <summary>Acts on <paramref name="count"/> of the named deciding seat's hand cards.</summary>
    internal static string HandCards(string verb, int count, string seat) => $"{verb} {count} of {seat}'s cards";
}
