namespace Marvel.Content.Tests.Cards;

/// <summary>Writes the engine's resource letters the way a book row names them.</summary>
internal static class ResourceSpelling
{
    /// <summary>The JSON a row writes for these resources: one name, or a list of names.</summary>
    internal static string Json(string letters)
    {
        string[] names = letters.Select(letter => letter switch
        {
            'Y' => "\"energy\"",
            'B' => "\"mental\"",
            'R' => "\"physical\"",
            'G' => "\"wild\"",
            _ => throw new ArgumentOutOfRangeException(nameof(letters), letters, "not a resource letter"),
        }).ToArray();
        return names.Length == 1 ? names[0] : "[" + string.Join(",", names) + "]";
    }
}
