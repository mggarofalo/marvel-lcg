using System.Collections.Immutable;
using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

// Initiation evidence belongs to the enclosing resolution and survives its continuations.
internal sealed class AbilityInitiationEvidence
{
    internal bool LabelsPreflighted { get; set; }
}
