using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Holds the shipped spend-or choices to the outcomes recorded before spend became an option of choose.</summary>
/// <remarks>
/// <c>spend-option-baseline.txt</c> holds, for each row, hand and board, every board the choice
/// could end on under <c>payOrEffect</c> and <c>payOrExhaust</c>. <c>spend-option-changes.txt</c>
/// names each cell that differs now, with the rule or ruling that says the earlier outcome was
/// wrong. Every other cell must match the baseline.
/// </remarks>
public sealed class SpendOptionDifferentialTests
{
    private static readonly string[] Authorities =
        ["rr:choose-option.1", "ruling:304a4798e0b453b4", "ruling:83a89ecd98c0099b"];

    [Fact]
    [Rule("rr:choose-option.1")]
    public void EveryShippedSpendChoiceEndsWhereItDidOrWhereAnAuthoritySaysItMust()
    {
        var now = SpendOptionOutcomes.All();
        if (Environment.GetEnvironmentVariable("MARVEL_RECORD_SPEND_OUTCOMES") is { Length: > 0 } record)
            File.WriteAllLines(record, now.Select(cell => cell.Key + " => " + cell.Value));
        var baseline = Read("spend-option-baseline.txt").ToDictionary(line => line.Key, line => line.Value.Outcomes);
        var changes = Read("spend-option-changes.txt").ToDictionary(line => line.Key, line => line.Value);

        Assert.Equal(baseline.Keys.Order(StringComparer.Ordinal), now.Keys);
        var wrong = now.Where(cell => cell.Value != (changes.TryGetValue(cell.Key, out var change) ? change.Outcomes : baseline[cell.Key]))
            .Select(cell => $"{cell.Key} => {cell.Value}").ToArray();
        Assert.True(wrong.Length == 0, "These cells end on boards neither file records:\n" + string.Join("\n", wrong));
        // A change that no longer differs, or cites nothing, does not stay in the file.
        Assert.All(changes, change => Assert.NotEqual(baseline[change.Key], change.Value.Outcomes));
        Assert.All(changes, change => Assert.Contains(change.Value.Authority, Authorities));
    }

    private static IEnumerable<KeyValuePair<string, (string Outcomes, string Authority)>> Read(string file) =>
        File.ReadLines(RepositoryPaths.Repository("tests", "Marvel.Content.Tests", "Play", file))
            .Where(line => line.Length > 0 && line[0] != '#')
            .Select(line => line.Split(" => "))
            .Select(parts => KeyValuePair.Create(parts[0], (parts[1], parts.Length > 2 ? parts[2] : "")));
}
