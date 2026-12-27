using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Whether a card is a copy of a card an ability names.</summary>
/// <remarks>
/// rr:copy: "A copy of a card is defined by title. A second copy of a card is any other card that
/// shares the same title and subtitle (if any), regardless of card's type, text, artwork, or any
/// other differing characteristics between the cards."
/// </remarks>
internal static class AbilityCardCopies
{
    /// <summary>Whether <paramref name="card"/> is a copy of a card <paramref name="binding"/> names; false when it names none.</summary>
    /// <remarks>
    /// <see cref="AbilityCardBinding.Revealed"/> names here every card the resolution has revealed,
    /// so "a different" card differs from each of them; that reading of the binding is ours.
    /// </remarks>
    internal static bool IsCopyOfNamed(AbilityCardBinding? binding, Card card, AbilityQueryContext context)
    {
        if (binding is not { } name) return false;
        var facts = context.World.Facts;
        return Named(name, context).Any(named =>
            string.Equals(facts.Title(named.FaceId), facts.Title(card.FaceId), StringComparison.Ordinal)
            && string.Equals(facts.Subtitle(named.FaceId), facts.Subtitle(card.FaceId), StringComparison.Ordinal));
    }

    private static IEnumerable<Card> Named(AbilityCardBinding binding, AbilityQueryContext context) =>
        binding == AbilityCardBinding.Revealed
            ? (context.RevealedThisResolution ?? throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' names the revealed cards outside an ability invocation"))
                .Select(id => context.World.Cards[id])
            : AbilityCardQueries.Named(binding, context) is { } card ? [card] : [];
}
