using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Identifies a player thwart while its effect and response windows resolve.</summary>
public static class PlayerThwartScope
{
    /// <summary>The begun player thwart whose initiation is exactly <paramref name="occurrence"/>, or null.</summary>
    /// <param name="agenda">The work in progress.</param>
    /// <param name="occurrence">The occurrence a thwart was initiated with.</param>
    public static CharacterThwart? PlayerThwartOf(this Agenda agenda, Occurrence? occurrence)
    {
        ArgumentNullException.ThrowIfNull(agenda);
        return agenda.items.Where(item => occurrence is not null && ReferenceEquals(item.Occurrence, occurrence))
            .Select(item => item.Step.Operation).OfType<CharacterThwartOperation>().FirstOrDefault()?.Thwart;
    }
}
