using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Supported scheme-selection procedures.</summary>
public enum AbilityThwartSelection
{
    /// <summary>Thwart all selected schemes.</summary>
    All,
    /// <summary>Allocate a fixed total among selected schemes.</summary>
    Distributed,
    /// <summary>Discard cards from hand to determine the thwart amount.</summary>
    LegalPractice,
}
