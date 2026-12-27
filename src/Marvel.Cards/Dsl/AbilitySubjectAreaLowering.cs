using Marvel.Cards.Run;
using In = Marvel.Cards.Dsl.AbilitySubjectArea;

namespace Marvel.Cards.Dsl;

/// <summary>Refuses an effect that is written to act on cards outside play and may not.</summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards
/// that are in play (unless the ability text specifically refers to an out-of-play area)."
/// <see cref="AbilitySubjectAreas"/> says which records may; this refuses the rest wherever the
/// selection itself names an area outside play, or names <c>chosen</c> straight after a choice or
/// search among cards outside play. A card that leaves play while an ability resolves is known
/// only on the board, where admission refuses it.
/// </remarks>
internal static class AbilitySubjectAreaLowering
{
    internal static void Validate(AbilityEffect effect, AbilityLocation location) =>
        Check(effect, chosenOutsidePlay: false, location with { Path = "effect" });

    private static void Check(AbilityEffect node, bool chosenOutsidePlay, AbilityLocation location)
    {
        foreach (var subject in AbilitySubjectAreas.Of(node))
        {
            if (subject.Area == In.Play && AbilitySubjectAreas.OutsidePlay(subject.Cards, chosenOutsidePlay))
                throw location.Error($"'{node.OperationName()}' acts only on cards in play "
                    + "(rr:in-play-and-out-of-play.4), and its cards are outside play");
        }
        switch (node)
        {
            case AbilityEffect.ChooseCard choice:
                Check(choice.Effect, AbilitySubjectAreas.OutsidePlay(choice.From, chosenOutsidePlay), location);
                break;
            // rr:search: the card found is in the searched area, which is outside play.
            case AbilityEffect.Search search:
                Check(search.Then, chosenOutsidePlay: true, location);
                break;
            case AbilityEffect.Sequence or AbilityEffect.Dependent:
                // An earlier step that takes the chosen card may put it into play for a later one.
                foreach (var child in AbilityEffectStructure.AllEffectChildren(node))
                {
                    Check(child, chosenOutsidePlay, location);
                    chosenOutsidePlay &= !TakesChosen(child);
                }
                break;
            default:
                // Every other frame resolves its children in an order the board decides.
                bool unmoved = chosenOutsidePlay && !TakesChosen(node);
                foreach (var child in AbilityEffectStructure.AllEffectChildren(node)) Check(child, unmoved, location);
                break;
        }
    }

    // Whether any step takes the chosen card from where it is, as only a record that may act outside play can.
    private static bool TakesChosen(AbilityEffect node) =>
        AbilitySubjectAreas.Of(node).Any(subject => subject is
        {
            Area: In.AnyArea, Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
        }) || AbilityEffectStructure.AllEffectChildren(node).Any(TakesChosen);
}
