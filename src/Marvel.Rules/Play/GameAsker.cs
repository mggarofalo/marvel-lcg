namespace Marvel.Rules.Play;

/// <summary>Who put the pending question, which decides who takes its answer.</summary>
/// <remarks>
/// Not derivable from the prompt. A turn option and a step's own question
/// can both be a <c>Question.TurnOption</c> asked of the same player in the
/// same phase, and only one of them is answered by
/// <see cref="Sequence.Answer"/>. "The agenda has a current step" is not
/// "the agenda asked this": a turn prompt is put while the agenda still has
/// steps left on it.
/// </remarks>
internal enum GameAsker
{
    /// <summary>The game built the prompt — a turn option, a mulligan, an end phase.</summary>
    Game,

    /// <summary>A step or a window asked, through <see cref="Sequence.Work"/>.</summary>
    Sequence,
}
