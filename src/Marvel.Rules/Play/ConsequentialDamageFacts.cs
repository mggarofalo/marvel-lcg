using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>What an ally did that it now takes consequential damage for.</summary>
/// <param name="Ally">The ally that attacked or thwarted.</param>
/// <param name="Attacked">Whether it attacked; otherwise it thwarted.</param>
/// <param name="ByAttack">Whether the field used was <c>ATK</c>, as it is for a thwart of a scheme with assault.</param>
/// <param name="Basic">Whether it used its basic power (rr:basic-power.1).</param>
/// <param name="Target">The one enemy or scheme it attacked or thwarted, or null when none is recorded.</param>
/// <param name="Source">The card whose labelled ability it attacked or thwarted with, or null when none is recorded.</param>
public readonly record struct ConsequentialDamageFacts(Card Ally, bool Attacked, bool ByAttack, bool Basic, Card? Target, Card? Source = null);
