using System.Globalization;
using System.Text;

namespace Marvel.Cards.Dsl;

/// <summary>Reads and fills a macro caption's <c>{parameter}</c> placeholders.</summary>
/// <remarks>
/// The template syntax is ours. A brace opens a placeholder and the next brace
/// closes it; there is no escape, because no caption has needed a literal brace.
/// </remarks>
internal static class AbilityMacroCaption
{
    /// <summary>Every placeholder a caption names, in order.</summary>
    internal static IEnumerable<string> Placeholders(string caption, string what) =>
        Parts(caption, what).Where(part => part.Placeholder).Select(part => part.Text);

    /// <summary>The caption with each placeholder replaced by its literal argument.</summary>
    internal static string Fill(string caption, IReadOnlyDictionary<string, AbilityValue> arguments, AbilityLocation location)
    {
        var text = new StringBuilder();
        foreach (var (part, placeholder) in Parts(caption, "a caption"))
        {
            text.Append(!placeholder ? part : arguments[part] switch
            {
                AbilityValue.Number number => number.Value.ToString(CultureInfo.InvariantCulture),
                AbilityValue.Word word => word.Value,
                _ => throw location.Child(part).Error("the caption reads this argument as text, so it must be a number or a word"),
            });
        }
        return text.ToString();
    }

    private static IEnumerable<(string Text, bool Placeholder)> Parts(string caption, string what)
    {
        int start = 0;
        while (start < caption.Length)
        {
            int open = caption.IndexOf('{', start);
            int close = caption.IndexOf('}', start);
            if (open < 0)
            {
                if (close >= 0) throw new AbilityException($"{what} caption closes a brace it never opened");
                yield return (caption[start..], false);
                yield break;
            }
            if (close < open) throw new AbilityException($"{what} caption has an unmatched brace");
            if (open > start) yield return (caption[start..open], false);
            string name = caption[(open + 1)..close];
            if (!AbilityMacroBodies.IsName(name))
                throw new AbilityException($"{what} caption placeholder '{{{name}}}' is not a parameter name");
            yield return (name, true);
            start = close + 1;
        }
    }
}
