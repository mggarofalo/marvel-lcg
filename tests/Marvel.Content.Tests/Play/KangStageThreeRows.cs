using System.Text.Json.Nodes;
using Marvel.Tests;

namespace Marvel.Content.Tests.Play;

/// <summary>The shipped stage 3A rows (11009a–11012a), so a synthetic Kang fixture splits through the authored data.</summary>
internal static class KangStageThreeRows
{
    private static readonly Lazy<JsonNode[]> Rows = new(Read);

    /// <summary>A copy of the shipped row for stage 3A number <paramref name="index"/>, counted from 11009a.</summary>
    internal static JsonNode Row(int index) => Rows.Value[index].DeepClone();

    private static JsonNode[] Read()
    {
        var book = JsonNode.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")))!;
        var rows = book["cards"]!.AsArray().ToDictionary(row => row!["card"]!.GetValue<string>(), row => row!);
        return [.. Enumerable.Range(0, 4).Select(index => rows[$"{11009 + index}a"])];
    }
}
