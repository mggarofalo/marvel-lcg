using System.Collections.Immutable;
using Marvel.Rules.State;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>{"select": {…}}</c>, the general card selector, and refuses what it cannot evaluate.</summary>
internal static class AbilityCardFilterLowering
{
    internal static AbilityCardFilter Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "kind", "controller", "owner", "trait", "notTrait", "title", "except");
        return new AbilityCardFilter(fields.TryGetValue("kind", out var kinds) ? Kinds(kinds, location.Child("kind")) : [])
        {
            ControlledByYou = fields.TryGetValue("controller", out var controller) && You(controller, location.Child("controller")),
            OwnedByYou = fields.TryGetValue("owner", out var owner) && You(owner, location.Child("owner")),
            Trait = Named(fields, "trait", location),
            NotTrait = Named(fields, "notTrait", location),
            Title = Named(fields, "title", location),
            Except = fields.TryGetValue("except", out var except) ? Binding(except, location.Child("except")) : null,
        };
    }

    private static ImmutableArray<CardKind> Kinds(AbilityValue value, AbilityLocation location)
    {
        var words = value is AbilityValue.List list
            ? [.. list.Values.Select((item, index) => (Value: item, Location: location.Item(index)))]
            : new[] { (Value: value, Location: location) };
        if (words.Length == 0) throw location.Error("expected at least one card kind");
        var kinds = words.Select(word => Kind(word.Value, word.Location)).ToImmutableArray();
        if (kinds.Distinct().Count() != kinds.Length) throw location.Error("a card kind is named twice");
        return kinds;
    }

    // rr:in-play-and-out-of-play.1 and .2 name the kinds that are ever in play. The villain and the
    // main scheme are refused: each is a stack whose top stage is the card in play, and the filter does
    // not follow a stage as it is replaced, which the named villain and scheme relations do.
    private static CardKind Kind(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "hero" => CardKind.Hero,
        "alterEgo" => CardKind.AlterEgo,
        "ally" => CardKind.Ally,
        "support" => CardKind.Support,
        "upgrade" => CardKind.Upgrade,
        "minion" => CardKind.Minion,
        "attachment" => CardKind.Attachment,
        "obligation" => CardKind.Obligation,
        "environment" => CardKind.Environment,
        var name => throw location.Error($"'{name}' is not a card kind the general selector can find in play"),
    };

    private static bool You(AbilityValue value, AbilityLocation location) =>
        Text(value, location) == "you" ? true : throw location.Error("expected 'you'");

    private static string? Named(IReadOnlyDictionary<string, AbilityValue> fields, string name, AbilityLocation location)
    {
        if (OptionalText(fields, name, location) is not { } text) return null;
        return text.Length > 0 ? text : throw location.Child(name).Error("expected a name");
    }

    private static AbilityCardBinding Binding(AbilityValue value, AbilityLocation location) =>
        value is AbilityValue.Word && SelectCards(value, location) is AbilityCardSelection.Bound bound
            ? bound.Binding
            : throw location.Error("expected a card binding");
}
