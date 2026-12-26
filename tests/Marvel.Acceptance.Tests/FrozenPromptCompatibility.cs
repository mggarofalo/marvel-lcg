using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Session;

namespace Marvel.Acceptance.Tests;

/// <summary>
/// The two prompt-spelling differences these research journals tolerate. The Power of
/// Justice (01062): "Double the number of resources this card generates while paying for
/// a Justice (yellow) card." The current replay records that as one {G} with a conditional {G};
/// the journals record the unconditional "GG". And a target's detail words the effect
/// with the effect record's phrase, where the journals hold the earlier wording; both
/// sides keep only the card each detail names. Only prompts are projected; events, RNG
/// and state fingerprints remain strict.
/// </summary>
internal static class FrozenPromptCompatibility
{
    public static void Require(PromptRecord recorded, Prompt actual, World world, string context) =>
        JournalReplay.RequirePromptRecords(Named(recorded), Named(Recorded(PromptRecord.From(actual), world)), context);

    // A detail reads "<card>: <effect>"; the card is compared and the effect's words are not.
    private static PromptRecord Named(PromptRecord prompt) => prompt with
    {
        Affordances = [.. prompt.Affordances.Select(affordance => affordance.Targets?.Details is not { } details
            ? affordance
            : affordance with { Targets = affordance.Targets with { Details = details.ToDictionary(pair => pair.Key,
                pair => pair.Value.IndexOf(": ", StringComparison.Ordinal) is var colon and >= 0
                    ? pair.Value[..colon] : pair.Value) } })],
    };

    private static PromptRecord Recorded(PromptRecord prompt, World world) => prompt with
    {
        Affordances = [.. prompt.Affordances.Select(affordance => affordance with
        {
            Costs = [.. affordance.Costs.Select(cost => cost with
            {
                Sources = cost.Sources?.Select(source => Recorded(source, world)).ToList(),
            })],
        })],
    };

    private static ResourceSourceRecord Recorded(ResourceSourceRecord source, World world) =>
        source is { Generates: "G", ConditionalBonus.Generates: "G" }
            && world.Cards[source.Effect].FaceId == "01062"
            ? source with { Generates = "GG", ConditionalBonus = null }
            : source;
}
