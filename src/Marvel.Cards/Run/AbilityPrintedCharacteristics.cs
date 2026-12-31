using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads the value a card prints for one engine field, and refuses a notation it cannot read.</summary>
/// <remarks>
/// rr:base-value: a base value is "a defined value before modifiers are applied. In most cases,
/// it is also the printed value." Ruling b1a5d2cf62e3592f: a value an effect defines for a card
/// "is synonymous with" its printed value, so a temporary profile's value is read here too.
/// </remarks>
internal static class AbilityPrintedCharacteristics
{
    /// <summary>The engine field for maximum hit points, whose base the card prints as HP.</summary>
    internal const string Health = "health";

    private const string Stage = "Stage";

    /// <summary>Whether the field is one a card prints a value for.</summary>
    internal static bool Prints(string field) =>
        field == Health || StateFieldCatalog.FilledFrom.ContainsKey(field);

    /// <summary>The base value of <paramref name="field"/> on <paramref name="faceId"/>, a face of the card.</summary>
    /// <remarks>With no card the face alone is read: what a captured occurrence or a projected face prints.</remarks>
    internal static long Base(World world, Card? card, string field, string faceId)
    {
        RequireReadable(world, card, field, faceId);
        return card is null
            ? world.Facts.PrintedValue(faceId, Attribute(field), world.Players)
            : EffectiveCards.BaseValue(card, world.Facts, Attribute(field), world.Players, faceId);
    }

    /// <summary>Raises when the face prints a value for the field that the card data does not give as a number.</summary>
    /// <remarks>
    /// A dash and an X read zero (rr:dash-value.3, rr:non-numerical-variable). Ruling
    /// c76378de0cc4c207: a villain's stage number is "the roman or arabic numeral in their top
    /// right corner. If a villain does not have either, then they have no stage number", so a
    /// stage printed as a letter alone reads zero, and one printed as a letter and a numeral has
    /// a number the card data does not separate. Hit points printed as unbounded are no number.
    /// Reading either as zero would be a plausible wrong value, so the read raises.
    /// </remarks>
    internal static void RequireReadable(World world, Card? card, string field, string faceId)
    {
        if (!Prints(field) || card is not null && EffectiveCards.HasProfile(card)) return;
        string attribute = Attribute(field);
        if (!world.Facts.Attributes(faceId).TryGetValue(attribute, out string? printed) || Reads(attribute, printed)) return;
        throw new RulesNotImplementedException(
            $"'{faceId}' prints {attribute} as '{printed}', which is not read as a number");
    }

    private static string Attribute(string field) => field == Health ? "HP" : StateFieldCatalog.FilledFrom[field];

    private static bool Reads(string attribute, string printed)
    {
        string value = printed.TrimEnd('*');
        return value is "" or "X" or "-" or "–"
            || long.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture, out _)
            || attribute == Stage && value.All(char.IsLetter);
    }
}
