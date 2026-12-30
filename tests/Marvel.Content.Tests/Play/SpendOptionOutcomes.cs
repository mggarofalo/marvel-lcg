using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Every board a shipped spend-or choice can end on, for one hand and one board.</summary>
/// <remarks>
/// The row's own effect is run from a When Revealed trigger on the same card, and every offered
/// answer is followed: each option, and for a spend each set of hand cards the engine accepts.
/// An outcome is a digest of the final board, so it does not depend on how the prompts are
/// shaped. The hands, the boards and this way of reaching the choice are ours.
/// </remarks>
internal sealed class SpendOptionOutcomes : ChoosingCardsTestBase
{
    internal static readonly string[] Rows =
        ["01123", "01144a", "01144b", "01144c", "04091", "02035", "02046", "13028", "14028", "16145", "16146", "16147"];

    // One printed icon each: energy, mental, physical, wild.
    private const string E = "01060", M = "01005", P = "01003", W = "01043d";

    internal static readonly (string Name, string[] Faces)[] Hands =
    [
        ("none", []), ("e", [E]), ("m", [M]), ("p", [P]), ("w", [W]),
        ("ee", [E, E]), ("mm", [M, M]), ("pp", [P, P]), ("mp", [M, P]), ("ew", [E, W]), ("emp", [E, M, P]),
    ];

    internal static readonly string[] Boards = ["ready", "exhausted"];

    private static readonly string[] SideSchemes = ["04091", "02046"];

    private const int Resolving = 1;
    private const int Depth = 8;

    internal static string Key(string card, string hand, string board) => $"{card} {hand} {board}";

    /// <summary>The sorted outcomes of every scenario, one line each.</summary>
    internal static SortedDictionary<string, string> All()
    {
        var table = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string card in Rows)
        foreach (var (hand, faces) in Hands)
        foreach (string board in Boards)
            table[Key(card, hand, board)] = string.Join(",", Outcomes(card, faces, board));
        return table;
    }

    private static SortedSet<string> Outcomes(string card, string[] faces, string board)
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse(Book(card)));
        var outcomes = new SortedSet<string>(StringComparer.Ordinal);
        var pending = new Stack<Decision[]>();
        pending.Push([]);
        while (pending.Count > 0)
        {
            var path = pending.Pop();
            var (world, hand, prompt, failure) = Run(runner, card, faces, board, path);
            if (failure is not null) { if (path.Length == 0 || failure != "refused") outcomes.Add(failure); continue; }
            if (prompt is null) { outcomes.Add(Hash(world!.Digest().Canonical())); continue; }
            if (path.Length >= Depth) { outcomes.Add("deep"); continue; }
            foreach (var answer in Answers(prompt, hand!)) pending.Push([.. path, answer]);
        }
        return outcomes;
    }

    private static IEnumerable<Decision> Answers(Prompt prompt, IReadOnlyList<int> hand)
    {
        foreach (var offer in prompt.Affordances)
        {
            if (offer.Costs is { Count: > 0 })
            {
                // Each set of generators that pays one of the offered prices, with the engine's own allocation.
                foreach (var cost in offer.Costs)
                foreach (int[] spent in Subsets([.. cost.Generators.Select(source => source.Effect).Take(6)]))
                {
                    if (ResourcePayment.Allocate(cost, spent) is { } allocation)
                        yield return new Decision(offer.Id, [], spent, Allocations: allocation);
                }
            }
            else if (offer.Targets is { Min: > 0 } targets)
            {
                yield return new Decision(offer.Id, [.. targets.Legal.OrderByDescending(id => id).Take(targets.Min)], []);
            }
            else
            {
                yield return Decision.Take(offer.Id);
            }
        }
    }

    private static IEnumerable<int[]> Subsets(IReadOnlyList<int> hand) =>
        Enumerable.Range(0, 1 << hand.Count).Select(mask => hand.Where((_, index) => (mask & (1 << index)) != 0).ToArray());

    private static (World? World, IReadOnlyList<int>? Hand, Prompt? Prompt, string? Failure) Run(
        AbilityRunner runner, string card, string[] faces, string board, Decision[] path)
    {
        World world = Deal("spider_man", "she_hulk");
        world.Abilities = runner;
        var seat = world.Seats[Resolving];
        foreach (var held in seat.Hand.Cards.ToList()) Discard.Card(world, held, "fixture", []);
        int[] hand = [.. faces.Select(face => world.CreateCard(face, seat.Hand).ObjectId)];
        var milano = world.CreateCard("16142", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        if (board == "exhausted")
        {
            milano.Exhaust();
            foreach (var each in world.Seats) each.IdentityCard.Exhaust();
        }
        // A side scheme is in play while its When Revealed ability resolves; a treachery is being revealed.
        var source = world.CreateCard(card, world.AreaOf(SideSchemes.Contains(card) ? DeckType.SideSchemesArea : DeckType.RevealingArea));
        try
        {
            runner.ExecuteReveal(world, source, Resolving);
            Prompt? prompt = Sequence.Work(world, world.Facts, runner, []);
            for (int step = 0; step < path.Length; step++)
            {
                if (prompt is null) return (null, null, null, "ended early");
                try { Sequence.Answer(world, world.Facts, runner, prompt, path[step], []); }
                catch (Exception refused) when (step == path.Length - 1 && refused is RulesNotImplementedException or InvalidOperationException or ArgumentException)
                {
                    // An answer the engine does not accept is not an outcome.
                    return (null, null, null, "refused");
                }
                prompt = Sequence.Work(world, world.Facts, runner, []);
            }
            return (world, hand, prompt, null);
        }
        catch (Exception raised)
        {
            return (null, null, null, "raise:" + raised.GetType().Name);
        }
    }

    /// <summary>The board and the first prompt after <paramref name="card"/>'s choice is reached.</summary>
    internal static (World World, AbilityRunner Runner, IReadOnlyList<int> Hand, Prompt? Prompt) Reached(
        string card, string hand, string board)
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse(Book(card)));
        var (world, held, prompt, failure) = Run(runner, card, Hands.Single(each => each.Name == hand).Faces, board, []);
        Assert.Null(failure);
        return (world!, runner, held!, prompt);
    }

    private static string Hash(string canonical) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))[..12];

    // The shipped book cut down to this row, whose spend-or effect is its one When Revealed
    // ability; what the book defines beside its rows (profiles, macros) stays.
    private static string Book(string card)
    {
        var book = JsonNode.Parse(AuthoredCards.Text)!.AsObject();
        var row = book["cards"]!.AsArray().Single(each => each!["card"]!.GetValue<string>() == card)!.AsObject();
        var effect = row["abilities"]!.AsArray()
            .Single(ability => Spends(ability!["effect"]!.ToJsonString()))!["effect"]!.DeepClone();
        // A row that defines a profile stays: the Drone a facedown card becomes.
        JsonNode[] profiles = [.. book["cards"]!.AsArray()
            .Where(each => each!.ToJsonString().Contains("\"defineProfile\"", StringComparison.Ordinal) && each["card"]!.GetValue<string>() != card)
            .Select(each => each!.DeepClone())];
        var rows = new JsonArray(new JsonObject
        {
            ["card"] = card,
            ["abilities"] = new JsonArray(new JsonObject
            {
                ["trigger"] = new JsonObject { ["event"] = "WhenCardRevealed", ["timing"] = "WhenRevealed", ["subject"] = "this" },
                ["effect"] = effect,
            }),
        });
        foreach (var profile in profiles) rows.Add(profile);
        book["cards"] = rows;
        return book.ToJsonString();
    }

    private static bool Spends(string effect) =>
        effect.Contains("\"payOr", StringComparison.Ordinal) || effect.Contains("\"spend\"", StringComparison.Ordinal);
}
