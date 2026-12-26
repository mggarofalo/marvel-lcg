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
        var fields = Fields(value, location, "kind", "controller", "owner", "engagedWith", "trait", "notTrait", "title", "except");
        var kinds = fields.TryGetValue("kind", out var kind) ? Kinds(kind, location.Child("kind")) : [];
        return new AbilityCardFilter(kinds)
        {
            ControlledByYou = fields.TryGetValue("controller", out var controller) && You(controller, location.Child("controller")),
            OwnedByYou = fields.TryGetValue("owner", out var owner) && You(owner, location.Child("owner")),
            EngagedWith = fields.TryGetValue("engagedWith", out var engaged)
                ? Engaged(engaged, kinds, location.Child("engagedWith")) : null,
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

    // rr:in-play-and-out-of-play.1 and .2 name the kinds that are ever in play. A villain or main
    // scheme is the top stage of its stack; the filter keeps whichever stage is in play when it reads.
    // pack:mc56:leaders: a leader functions exactly like a villain, so "villain" keeps leaders too.
    // rr:player-side-scheme.5: effects that refer to "side schemes" also refer to player side schemes.
    private static CardKind Kind(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "villain" => CardKind.EncounterVillain,
        "mainScheme" => CardKind.MainScheme,
        "sideScheme" => CardKind.EncounterSideScheme,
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

    // rr:engage: a minion engages a player, and only a minion does (rr:player-s-play-area.3).
    private static AbilityPlayer Engaged(AbilityValue value, ImmutableArray<CardKind> kinds, AbilityLocation location)
    {
        if (kinds is not [CardKind.Minion]) throw location.Error("only minions engage a player; expected kind 'minion'");
        return Text(value, location) switch
        {
            "you" => AbilityPlayer.You,
            "chosenPlayer" => AbilityPlayer.ChosenPlayer,
            _ => throw location.Error("expected 'you' or 'chosenPlayer'"),
        };
    }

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
