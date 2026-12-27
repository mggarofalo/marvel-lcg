using Marvel.Cards.Run;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Whether the effect of a program with a cost changed anything its payment alone did not.</summary>
/// <remarks>
/// Paying a cost changes the state whatever the effect then does, so a board that differs from
/// the dealt one shows nothing. The same cost is paid on a second deal for an effect that only
/// places one counter of a kind nothing else reads; with that counter added to the first board,
/// two equal boards mean the program's effect changed nothing. ruling:342e7b62e13a6806: "you
/// cannot trigger an ability that has no effect (assuming you know it will have no effect)",
/// asked of an ability whose cost could be paid.
/// </remarks>
internal static class SoundnessPayment
{
    private const string Counter = "payment";

    private const string Mark = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"" + Counter + "\",\"count\":1}}";

    /// <summary>Files an admission failure when the resolved board equals the board the payment alone leaves.</summary>
    internal static void Check(string scene, string cost, World resolved, List<SoundnessFailure> failures)
    {
        var runner = new AbilityRunner(SoundnessBook.Program(Mark, cost: cost));
        var paid = SoundnessScenes.Deal(scene, runner);
        var (offer, _) = SoundnessProbe.Offer(paid, runner, [], out _);
        if (offer is null || !SoundnessProbe.Execute(paid, runner, offer.Value, [])) return;
        var marked = paid.World.Seats[0].IdentityCard;
        foreach (var (kind, count) in marked.Tokens.Where(pair => pair.Key.Contains(Counter, StringComparison.Ordinal)).ToList())
            resolved.Seats[0].IdentityCard.PlaceTokens(kind, count);
        if (SoundnessProbe.Observed(paid.World) == SoundnessProbe.Observed(resolved))
            failures.Add(new("admission", "offered, and resolving it changed nothing but what its payment did"));
    }
}
