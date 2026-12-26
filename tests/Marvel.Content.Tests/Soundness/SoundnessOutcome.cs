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
}
