namespace Marvel.Content.Tests.Soundness;

/// <summary>Where the engine decided a cell.</summary>
internal enum SoundnessOutcome
{
    /// <summary>The loader refused the program.</summary>
    RefusedAtLoad,

    /// <summary>Asking for the offers raised <c>RulesNotImplementedException</c>.</summary>
    RaisedBeforeOffer,

    /// <summary>The program loaded and the mover was not offered its Action.</summary>
    NotOffered,

    /// <summary>The Action was offered and executed.</summary>
    Ran,

    /// <summary>A shipped row's card was offered an Action, which is compared and not executed.</summary>
    Offered,

    /// <summary>The producer's game ended without opening the window the program waits in.</summary>
    WindowNotReached,
}
