using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>The words for a measure over finished enemy activations. The wording is ours.</summary>
internal static class AbilityActivationPhrase
{
    internal static string Of(AbilityNumber.Activations number)
    {
        bool made = number.Of == AbilityActivationReceipt.Activated;
        string whose = made ? "the activations made this way" : "this activation";
        return number.Fact switch
        {
            AbilityActivationFact.Made when number.AgainstYou => "the number of activations made against you this way",
            AbilityActivationFact.Made => made ? "the number of activations made this way" : "whether this activation was made",
            AbilityActivationFact.Damage => $"the damage dealt by the attacks of {whose}",
            AbilityActivationFact.Threat => $"the threat placed by the schemes of {whose}",
            AbilityActivationFact.Undefended => $"the number of undefended attacks of {whose}",
            AbilityActivationFact.Defeats => $"the number of {Kinds(number)} defeated by the attacks of {whose}",
            _ => throw new InvalidOperationException("Unknown compiled activation fact"),
        };
    }

    private static string Kinds(AbilityNumber.Activations number) => number.Kinds.IsEmpty ? "characters"
        : string.Join(" or ", number.Kinds.Select(kind => AbilityValuePhrase.Words(kind.ToString()))) + " characters";
}
