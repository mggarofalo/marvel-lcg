using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

#pragma warning disable CS1591

namespace Marvel.Rules.Play;

/// <summary>Card text that resolves a labelled basic power.</summary>
/// <remarks>
/// Each method reports whether the power's effect finished. rr:attack-player-ability-type.2 and
/// rr:thwart.2: "resolving that ability is considered to" attack or thwart, so an effect that
/// stopped part-way, for a choice or for work it scheduled, leaves its attack or thwart in
/// progress. The caller ends the activity on true. On false the implementation ends it with
/// <see cref="CharacterAttackEnd.CompleteResumed"/> when the resumed effect finishes. Reporting
/// it as a return value is an engine choice.
/// </remarks>
public interface ICardPowerAbilities
{
    bool ResolveCardAttack(World world, CharacterAttack attack, Occurrence occurrence, List<GameEvent> events);
    bool ResolveCardThwart(World world, CharacterThwart thwart, Occurrence occurrence, List<GameEvent> events);
}
#pragma warning restore CS1591
