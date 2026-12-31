using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads the value a card prints for one engine field.</summary>
/// <remarks>
/// rr:base-value: a base value is "a defined value before modifiers are applied. In most cases,
/// it is also the printed value." Ruling b1a5d2cf62e3592f: a value an effect defines for a card
/// "is synonymous with" its printed value, so a temporary profile's value is read here too.
/// </remarks>
internal static class AbilityPrintedCharacteristics
{
    /// <summary>The engine field for maximum hit points, whose base the card prints as HP.</summary>
    internal const string Health = "health";

    /// <summary>Whether the field is one a card prints a value for.</summary>
    internal static bool Prints(string field) =>
        field == Health || StateFieldCatalog.FilledFrom.ContainsKey(field);

    /// <summary>The base value of <paramref name="field"/> on <paramref name="faceId"/>, a face of the card.</summary>
    internal static long Base(World world, Card card, string field, string faceId)
    {
        return EffectiveCards.BaseValue(card, world.Facts, Attribute(field), world.Players, faceId);
    }

    private static string Attribute(string field) => field == Health ? "HP" : StateFieldCatalog.FilledFrom[field];
}
