using System.Collections.Immutable;
using Marvel.Rules.State;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>{"select": {…}}</c>, the general card selector, and refuses what it cannot evaluate.</summary>
internal static class AbilityCardFilterLowering
{
    /// <summary>A selection outside play, if <paramref name="value"/> is a <c>select</c> with <c>in</c>, for an action that takes its cards.</summary>
    internal static AbilityCardSelection.Filtered? TryLowerTaken(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map { Entries.Count: 1 } map
            || !map.Entries.TryGetValue("select", out var argument)
            || argument is not AbilityValue.Map { } fields || !fields.Entries.ContainsKey("in")) return null;
        return new(Lower(argument, location.Child("select"), taken: true));
    }

    /// <summary>The filter <paramref name="value"/> states.</summary>
    /// <param name="value">The filter's fields.</param>
    /// <param name="location">Where the filter is written.</param>
    /// <param name="taken">
    /// Whether an action takes the cards. Only one may read a hidden area; a selection there is
    /// read once, by that action, so no check reads a hidden card before it (rr:search). Any
    /// position reads an open area, whose cards are public (rr:discard-pile.2).
    /// </param>
    /// <param name="reference">Whether the filter is itself the reference of a relation, which states no selection in a relation of its own.</param>
    internal static AbilityCardFilter Lower(AbilityValue value, AbilityLocation location, bool taken = false, bool reference = false)
    {
        var fields = Fields(value, location, "in", "kind", "controller", "owner", "engagedWith", "trait", "notTrait", "title", "form", "faceUp", "set", "class", "resource", "playArea", "except", "attachedTo", "correspondingTo", "same", "notSame", "notHosts", "value");
        ImmutableArray<AbilitySearchArea> areas = !fields.TryGetValue("in", out var place) ? [] : AbilityDeclaredAreaLowering.Names(place, location.Child("in")) ? [AbilitySearchArea.Declared] : Areas(place, location.Child("in"), beneath: true);
        return Build(fields, areas, taken, location, reference: reference) with { DeclaredArea = AbilityDeclaredAreaLowering.In(fields, areas, location) };
    }

    /// <summary>The filter a <c>search</c> states: its own <c>in</c>, and the criteria of its <c>for</c>.</summary>
    /// <remarks>
    /// rr:search: a search looks through the areas it names, hidden or open, and the take that
    /// resolves it is the only reader of them. Control and engagement are refused as for any
    /// selection outside play.
    /// </remarks>
    internal static AbilityCardFilter Searched(
        AbilityValue areas, AbilityLocation areasLocation, AbilityValue criteria, AbilityLocation location) =>
        Build(Fields(criteria, location, "kind", "owner", "trait", "notTrait", "title", "set", "class", "except", "same", "notSame", "value"),
            Areas(areas, areasLocation), taken: true, location);

    /// <summary>The filter a <c>discardUntil</c> states: the deck discarded from, and the criteria that end the discard.</summary>
    /// <remarks>Each card is read once discarded, so the criteria are those a card outside play can meet.</remarks>
    internal static AbilityCardFilter Discarded(
        AbilityValue deck, AbilityLocation deckLocation, AbilityValue criteria, AbilityLocation location) =>
        Build(Fields(criteria, location, "kind", "trait", "notTrait", "title", "set", "class", "same", "notSame"),
            Areas(deck, deckLocation), taken: true, location);

    /// <summary>The filter a trigger states for one role of its occurrence: the criteria alone, with no areas.</summary>
    /// <remarks>
    /// The role's card is given by the occurrence, not searched for, so <c>in</c> is refused; so are
    /// the relations the occurrence holds no fact for (<c>engagedWith</c>, <c>playArea</c>,
    /// <c>except</c>). An event or a treachery is never in play (rr:in-play-and-out-of-play.7) and
    /// can still be what was played or revealed, so a role names both kinds.
    /// </remarks>
    internal static AbilityCardFilter Role(AbilityValue value, AbilityLocation location) =>
        Build(Fields(value, location, "kind", "controller", "owner", "trait", "notTrait", "title", "set", "class", "value"), [], taken: false, location, role: true);

    /// <summary>The filter a class of activities states for the card its activities are made with: criteria read of one card wherever it is.</summary>
    /// <remarks>
    /// The card is given by the activity, not searched for, and may be an event out of play, so only
    /// what a card is printed as and its traits are asked: no area, no controller, no relation.
    /// </remarks>
    internal static AbilityCardFilter Source(AbilityValue value, AbilityLocation location) =>
        Build(Fields(value, location, "kind", "trait", "notTrait", "title", "set", "class", "value"), [], taken: false, location, role: true);

    private static AbilityCardFilter Build(
        IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<AbilitySearchArea> areas, bool taken, AbilityLocation location,
        bool role = false, bool reference = false)
    {
        RefuseAreas(fields, areas, taken, location);
        var kinds = fields.TryGetValue("kind", out var kind) ? Kinds(kind, areas, location.Child("kind"), role) : [];
        return new AbilityCardFilter(kinds)
        {
            Areas = areas,
            NemesisMinion = NamesNemesisMinion(fields, role, location),
            ControlledByYou = fields.TryGetValue("controller", out var controller) && You(controller, location.Child("controller")),
            OwnedByYou = fields.TryGetValue("owner", out var owner) && You(owner, location.Child("owner")),
            EngagedWith = fields.TryGetValue("engagedWith", out var engaged)
                ? Engaged(engaged, kinds, location.Child("engagedWith")) : null,
            Trait = Named(fields, "trait", location),
            NotTrait = Named(fields, "notTrait", location),
            Title = Named(fields, "title", location),
            Form = AbilityCardFaceCriteria.Form(fields, areas, location),
            FaceUp = AbilityCardFaceCriteria.Facing(fields, areas, location),
            Set = Named(fields, "set", location),
            Classes = fields.TryGetValue("class", out var classes) ? Classes(classes, location.Child("class")) : [],
            Resource = PrintedResource(fields, location),
            Value = fields.TryGetValue("value", out var printed) ? AbilityCardValueLowering.Lower(printed, location.Child("value")) : null,
            PlayArea = fields.TryGetValue("playArea", out var playArea) ? PlayArea(playArea, location.Child("playArea")) : null,
            Except = fields.TryGetValue("except", out var except) ? Excepted(except, location.Child("except")) : null,
            AttachedTo = fields.TryGetValue("attachedTo", out var host) ? Reference(host, location.Child("attachedTo")) : null,
            CorrespondingTo = Corresponding(fields, kinds, location),
            Relations = AbilityCardRelationLowering.Lower(fields, location, reference),
        };
    }

    // rr:resource.2 names the types; the slot takes one, by the rule's name for it.
    private static char? PrintedResource(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location) =>
        fields.TryGetValue("resource", out var resource) ? AbilityResourceLowering.ResourceType(resource, location.Child("resource")) : null;

    // What a selection outside play may not say. A status card is chosen, then discarded or replaced
    // where it lies; that no action moves or reveals one is our refusal, since no printed card does.
    private static void RefuseAreas(
        IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<AbilitySearchArea> areas, bool taken, AbilityLocation location)
    {
        if (areas.IsEmpty) return;
        RefuseOutOfPlay(fields, taken || !areas.Any(AbilityCardFilter.IsHidden), location);
        if (taken && areas.Contains(AbilitySearchArea.StatusCards))
            throw location.Child("in").Error("a status card is chosen and discarded or replaced; no action takes one");
    }

    // rr:nemesis-encounter-set.3: the nemesis minion is the minion its set designates. The kind
    // word lowers to a minion, and this says the filter keeps only the designated one. The
    // criterion covers the whole filter and only a selection reads it, so the word stands alone
    // and a trigger role does not take it; both refusals are ours.
    private static bool NamesNemesisMinion(IReadOnlyDictionary<string, AbilityValue> fields, bool role, AbilityLocation location)
    {
        if (!fields.TryGetValue("kind", out var kind)) return false;
        var at = location.Child("kind");
        var words = Words(kind, at);
        if (!words.Any(word => word.Value is AbilityValue.Word { Value: "nemesisMinion" })) return false;
        if (role) throw at.Error("'nemesisMinion' is a kind of a card selection, not of a trigger role");
        return words.Length == 1 ? true : throw at.Error("'nemesisMinion' is not listed with another kind");
    }

    // pack:mc03:additional-setup pairs each side scheme with "its corresponding villain", and nothing
    // else with anything, so the criterion keeps a villain or a side scheme and says which.
    private static AbilityCardSelection? Corresponding(
        IReadOnlyDictionary<string, AbilityValue> fields, ImmutableArray<CardKind> kinds, AbilityLocation location)
    {
        if (!fields.TryGetValue("correspondingTo", out var value)) return null;
        return kinds is [CardKind.EncounterVillain] or [CardKind.EncounterSideScheme]
            ? Reference(value, location.Child("correspondingTo"))
            : throw location.Child("correspondingTo").Error("only a villain and a side scheme correspond; expected kind 'villain' or 'sideScheme'");
    }

    // rr:ownership-and-control.8: "you control" refers "only to cards in play"; rr:engage: only a
    // minion in play engages a player.
    private static void RefuseOutOfPlay(IReadOnlyDictionary<string, AbilityValue> fields, bool readable, AbilityLocation location)
    {
        if (!readable)
            throw location.Child("in").Error("a deck is hidden: its cards are selected only by search, or by a moveCard that takes each of them");
        if (fields.ContainsKey("controller"))
            throw location.Child("controller").Error("only cards in play are controlled; a card outside play is selected by owner");
        if (fields.ContainsKey("engagedWith"))
            throw location.Child("engagedWith").Error("only a minion in play is engaged with a player");
        // rr:play-area.1 puts a player's hand, deck and discard pile in that player's play area,
        // so the criterion would say nothing of a card there; it keeps cards in play.
        if (fields.ContainsKey("playArea"))
            throw location.Child("playArea").Error("playArea keeps cards in play; a card outside play is selected by its area");
        // The pairs are of cards in play: a side scheme "above its corresponding villain".
        if (fields.ContainsKey("correspondingTo"))
            throw location.Child("correspondingTo").Error("only cards in play correspond; a card outside play is selected by its area");
        // rr:attach-to.1: an attached card is in play, and so is what it is attached to.
        if (fields.ContainsKey("notHosts"))
            throw location.Child("notHosts").Error("notHosts keeps cards in play; no card is attached to a card outside play");
        RefuseAttachment(fields, location);
    }

    // rr:attach-to.1: an attached card "remains in play" while what it is attached to does.
    // rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are out of play":
    // those are the cards beneath one, and the criterion says which card that is.
    private static void RefuseAttachment(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        bool beneath = fields.TryGetValue("in", out var place) && Words(place, location.Child("in")).Any(word => word.Value is AbilityValue.Word { Value: "beneath" });
        if (beneath && Words(place!, location.Child("in")).Length > 1)
            throw location.Child("in").Error("the cards beneath a card are selected alone");
        if (beneath && !fields.ContainsKey("attachedTo"))
            throw location.Child("in").Error("'beneath' needs attachedTo, naming the card they are beneath");
        if (!beneath && fields.ContainsKey("attachedTo"))
            throw location.Child("attachedTo").Error("only a card in play, or one stored beneath a card, is attached to another");
    }

    private static AbilityCardPlayArea PlayArea(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "you" => AbilityCardPlayArea.You,
        "aPlayer" => AbilityCardPlayArea.APlayer,
        "villain" => AbilityCardPlayArea.Villain,
        _ => throw location.Error("expected 'you', 'aPlayer' or 'villain'"),
    };

    private static ImmutableArray<CardKind> Kinds(AbilityValue value, ImmutableArray<AbilitySearchArea> areas, AbilityLocation location, bool role)
    {
        var words = Words(value, location);
        if (words.Length == 0) throw location.Error("expected at least one card kind");
        var kinds = words.Select(word => Kind(word.Value, word.Location, role)).ToImmutableArray();
        if (kinds.Distinct().Count() != kinds.Length) throw location.Error("a card kind is named twice");
        // An identity, a villain and a main scheme are never in a hand, deck, discard pile or set
        // aside as a scenario names them, so a selection there refuses them: our reading of
        // rr:in-play-and-out-of-play.1 and .2, which keep them in play while the game lasts.
        if (!areas.IsEmpty && kinds.Any(kept => kept is CardKind.Hero or CardKind.AlterEgo
                or CardKind.EncounterVillain or CardKind.MainScheme))
            throw location.Error("an identity, a villain and a main scheme are not selected outside play");
        // rr:in-play-and-out-of-play.7: "Event cards and treachery cards implicitly resolve from an
        // out-of-play area", so an event is found in a hand, deck or discard pile and never in play.
        if (areas.IsEmpty && !role && kinds.Contains(CardKind.Event))
            throw location.Error("an event is never in play; it is selected in an area outside play");
        return kinds;
    }

    // rr:classifications names the groups; the names are the card dataset's printed ones, matched as
    // text like a trait or a title, so a class a new card prints needs no new word. That is ours.
    private static ImmutableArray<string> Classes(AbilityValue value, AbilityLocation location)
    {
        var words = Words(value, location);
        if (words.Length == 0) throw location.Error("expected at least one classification");
        var classes = words.Select(word => Text(word.Value, word.Location)).ToImmutableArray();
        if (classes.Any(string.IsNullOrWhiteSpace)) throw location.Error("expected a classification name");
        if (classes.Distinct(StringComparer.Ordinal).Count() != classes.Length) throw location.Error("a classification is named twice");
        return classes;
    }

    // rr:in-play-and-out-of-play.8 and .9: a player's hand, deck and discard pile, and the encounter
    // deck and discard pile, are out of play; rr:set-aside-set-aside: so are set-aside cards. The resolving
    // player's own are the only player areas named, which is ours: no printed card yet reads another's.
    private static ImmutableArray<AbilitySearchArea> Areas(AbilityValue value, AbilityLocation location, bool beneath = false)
    {
        var words = Words(value, location);
        if (words.Length == 0) throw location.Error("expected at least one area");
        // Only the general selector names the cards beneath a card; a search looks through no such area.
        var areas = words.Select(word => word.Value switch
        {
            AbilityValue.Word { Value: "beneath" } when beneath => AbilitySearchArea.Beneath,
            // rr:status-cards: the status cards on the characters in play, which a search never looks through.
            AbilityValue.Word { Value: "statusCards" } when beneath => AbilitySearchArea.StatusCards,
            // rr:nemesis-encounter-set: a nemesis set is set aside, out of play. A selection and a
            // search name it; no deck effect (shuffle, discardTop) does, so the word is read here.
            AbilityValue.Word { Value: "yourNemesisSetAside" } => AbilitySearchArea.YourNemesisSetAside,
            _ => AbilitySelectorLowering.SearchArea(word.Value, word.Location),
        }).ToImmutableArray();
        if (areas.Distinct().Count() != areas.Length) throw location.Error("an area is named twice");
        return areas;
    }

    private static (AbilityValue Value, AbilityLocation Location)[] Words(AbilityValue value, AbilityLocation location) =>
        value is AbilityValue.List list
            ? [.. list.Values.Select((item, index) => (Value: item, Location: location.Item(index)))]
            : [(Value: value, Location: location)];

    // rr:in-play-and-out-of-play.1 and .2 name the kinds that are ever in play. A villain or main
    // scheme is the top stage of its stack; the filter keeps whichever stage is in play when it reads.
    // pack:mc56:leaders: a leader functions exactly like a villain, so "villain" keeps leaders too.
    // rr:player-side-scheme.5: effects that refer to "side schemes" also refer to player side schemes.
    // rr:treachery: a treachery is revealed and resolved, never in play or in a player's areas, so
    // only a trigger role, which is handed the revealed card, names the kind.
    private static CardKind Kind(AbilityValue value, AbilityLocation location, bool role) => Text(value, location) switch
    {
        "treachery" when role => CardKind.Treachery,
        "villain" => CardKind.EncounterVillain,
        "mainScheme" => CardKind.MainScheme,
        "sideScheme" => CardKind.EncounterSideScheme,
        "hero" => CardKind.Hero,
        "alterEgo" => CardKind.AlterEgo,
        "ally" => CardKind.Ally,
        "support" => CardKind.Support,
        "upgrade" => CardKind.Upgrade,
        "minion" => CardKind.Minion,
        // rr:nemesis-encounter-set.3: the nemesis minion is a minion; the filter holds which (NemesisMinion).
        "nemesisMinion" => CardKind.Minion,
        "attachment" => CardKind.Attachment,
        "obligation" => CardKind.Obligation,
        "environment" => CardKind.Environment,
        "event" => CardKind.Event,
        var name => throw location.Error($"'{name}' is not a card kind the general selector can find"),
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

    internal static string? Named(IReadOnlyDictionary<string, AbilityValue> fields, string name, AbilityLocation location)
    {
        if (OptionalText(fields, name, location) is not { } text) return null;
        return !string.IsNullOrWhiteSpace(text) ? text : throw location.Child(name).Error("expected a name");
    }

    // One card, never a set: a binding, or the villain or main scheme a card's text means.
    private static AbilityCardSelection Reference(AbilityValue value, AbilityLocation location) =>
        (value is AbilityValue.Word || value is AbilityValue.Map map && (map.Entry("bound") ?? map.Entry("inForm")) is not null)
            && SelectCards(value, location) is var reference
            and (AbilityCardSelection.Bound or AbilityCardSelection.Named
                or AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme })
            ? reference
            : throw location.Error("expected a card binding, a bound name, 'theVillain' or 'theMainScheme'");

    private static AbilityCardSelection Excepted(AbilityValue value, AbilityLocation location) =>
        SelectCards(value, location) is var reference
            and (AbilityCardSelection.Bound or AbilityCardSelection.Named or AbilityCardSelection.Receipt)
            ? reference
            : throw location.Error("expected a card binding, a bound name or a receipt");
}
