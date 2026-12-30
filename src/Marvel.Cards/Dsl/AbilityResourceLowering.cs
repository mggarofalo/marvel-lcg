using static Marvel.Cards.Dsl.AbilityLowering;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>Reads resource types by the names the rules give them.</summary>
/// <remarks>
/// <c>rr:resource.2</c>: "There are four types of resources in the game: energy, mental, and
/// physical, and wild." A row writes those names in every slot that takes a resource type. The
/// letters of <see cref="Resources"/> are the engine's wire format and are not a book spelling;
/// that the book writes the rule's names is our choice.
/// </remarks>
internal static class AbilityResourceLowering
{
    private const string Expected = "expected a resource type: energy, mental, physical or wild";

    /// <summary>One resource type.</summary>
    internal static char ResourceType(AbilityValue value, AbilityLocation location) =>
        Named(Text(value, location)) ?? throw location.Error(Expected);

    /// <summary>One resource of each named type: a name, or a list of two or more names.</summary>
    /// <remarks>Our choice: one resource has one spelling, so a list of one name is refused.</remarks>
    internal static string ResourceTypes(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List list) return ResourceType(value, location).ToString();
        if (list.Values.Count < 2)
            throw location.Error("a list of resource types names two or more; write one type as a word");
        return string.Concat(list.Values.Select((item, index) => ResourceType(item, location.Item(index))));
    }

    /// <summary>The letter of a resource type's name, or null when the word names none.</summary>
    internal static char? Named(string name) => name switch
    {
        "energy" => Resources.Energy,
        "mental" => Resources.Mental,
        "physical" => Resources.Physical,
        "wild" => Resources.Wild,
        _ => null,
    };
}
