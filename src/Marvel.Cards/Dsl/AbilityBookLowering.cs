using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using System.Collections.Immutable;
using System.Globalization;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

internal static class AbilityBookLowering
{
    /// <summary>Validates all executable syntax before a book can enter gameplay.</summary>
    /// <param name="book">The parsed book.</param>
    /// <param name="areas">What answers each declared area the book names, for this lowering alone.</param>
    internal static AbilityProgram LowerBook(AbilityBook book, Binding.AbilityAreaBinder areas)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(areas);
        var abilities = ImmutableArray.CreateBuilder<CompiledCardAbility>(book.Abilities.Count);
        var effects = ImmutableDictionary.CreateBuilder<AbilityEffectAddress, AbilityEffect>();
        var expansions = ImmutableDictionary.CreateBuilder<AbilityLocation, AbilityExpansion>();
        var ordinals = new Dictionary<string, int>(StringComparer.Ordinal);
        var expandedAbilities = new List<CardAbility>(book.Abilities.Count);
        foreach (var authored in book.Abilities)
        {
            int ordinal = ordinals.GetValueOrDefault(authored.Card);
            ordinals[authored.Card] = ordinal + 1;
            var (ability, expanded) = AbilityMacroExpansion.Expand(authored, ordinal, book.Macros);
            expandedAbilities.Add(ability);
            try
            {
                abilities.Add(CompileAbility(ability, ordinal, effects, book.AttachTo?.ContainsKey(ability.Card) == true, areas));
            }
            catch (AbilityException failure)
            {
                throw AbilityMacroExpansion.Traced(failure, expanded);
            }
            expansions.AddRange(expanded.Select(pair => KeyValuePair.Create(
                new AbilityLocation(ability.Card, ordinal, pair.Key), pair.Value)));
        }

        var attachments = LowerAttachments(book.AttachTo);
        var program = new AbilityProgram(AbilityLimit.Share(expandedAbilities, abilities.MoveToImmutable()), book.Authored.ToImmutableHashSet(StringComparer.Ordinal),
            attachments, book.ControlledByFirstPlayer?.ToImmutableHashSet(StringComparer.Ordinal)
                ?? ImmutableHashSet.Create<string>(StringComparer.Ordinal),
            book.PlacementOnly?.ToImmutableHashSet(StringComparer.Ordinal) ?? ImmutableHashSet.Create<string>(StringComparer.Ordinal),
            book.CounterPools?.ToImmutableDictionary(StringComparer.Ordinal)
                ?? ImmutableDictionary.Create<string, CardCounterPool>(StringComparer.Ordinal), effects.ToImmutable())
        {
            SchemeDestinations = LowerSchemeDestinations(book),
            HandResourceForms = AbilityHandResourceForms.Lower(book),
            Expansions = expansions.ToImmutable(),
            AreasNamed = areas.Named(),
            AreasBound = areas.Binds,
        };
        ValidateProfileReferences(book with { Abilities = expandedAbilities }, program);
        AbilityPrintedTextLowering.Validate(program);
        AbilityAllyLimitExclusionLowering.Validate(program);
        return program;
    }

    // Profile references and bound names are read from the expanded rows, so a reference a
    // macro body writes is checked like one a row writes, and named at its use site.
    private static void ValidateProfileReferences(AbilityBook expanded, AbilityProgram program)
    {
        try
        {
            AbilityProfileReferences.Validate(expanded, program.Profiles);
            AbilityNameScopes.Validate(expanded);
        }
        catch (AbilityException failure) when (failure.Location is { } location)
        {
            throw AbilityMacroExpansion.Traced(failure, program.Expansions
                .Where(pair => pair.Key == location with { Path = pair.Key.Path })
                .ToDictionary(pair => pair.Key.Path, pair => pair.Value, StringComparer.Ordinal));
        }
    }

    private static ImmutableDictionary<string, AbilitySchemeDestination> LowerSchemeDestinations(AbilityBook book)
    {
        var destinations = book.SchemeDestinations?.ToImmutableDictionary(StringComparer.Ordinal)
            ?? ImmutableDictionary.Create<string, AbilitySchemeDestination>(StringComparer.Ordinal);
        foreach (var (card, destination) in destinations.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!book.Authored.Contains(card) || !Enum.IsDefined(destination))
                throw new AbilityException($"card '{card}' has an unauthored or unsupported schemeDestination");
        }
        return destinations;
    }

    private static CompiledCardAbility CompileAbility(
        CardAbility ability, int ordinal,
        ImmutableDictionary<AbilityEffectAddress, AbilityEffect>.Builder effects, bool hasPhrase,
        Binding.AbilityAreaBinder areas)
    {
        var location = new AbilityLocation(ability.Card, ordinal, "effect");
        // Only what is lowered into the ability reads the binder; every validator keeps the
        // plain location, which equals a fresh one of the same card, ability and path.
        var lowered = location with { Areas = areas };
        var effect = LowerEffect(Syntax(ability.Effect), lowered);
        AbilityPowerChoiceLowering.ValidatePlacement(effect, location);
        var address = new AbilityEffectAddress(ability.Card, ordinal, "effect");
        // This ability's nodes are indexed apart first, so its validators read
        // them without scanning every earlier ability's nodes.
        var own = ImmutableDictionary.CreateBuilder<AbilityEffectAddress, AbilityEffect>();
        Index(effect, address, own);
        effects.AddRange(own);
        List<AbilityEffect> nodes = [.. own.Values];
        AbilityStoragePermissionLowering.Validate(ability, effect, location, nodes);
        AbilitySelfPlayCostLowering.Validate(ability, effect, location, nodes);
        AbilityAllyCostLowering.Validate(ability, effect, location, nodes);
        AbilityBasicUseLowering.Validate(ability, effect, location);
        ValidateTargetedSentences(nodes, location);
        AbilityActivityClassLowering.Validate(ability, ordinal, own, location);
        AbilityActivityPlacement.Validate(ability, effect, location);
        AbilityExcessDamageLowering.Validate(ability, effect, location, nodes);
        var compiledCost = ability.Cost is { } syntaxCost
            ? LowerCost(Syntax(syntaxCost), lowered with { Path = "cost" }) : [];
        // The number is the payer's answer to an offer of this ability. A resource ability is
        // paid inside another card's payment and a forced ability is paid unasked, so neither
        // has an answer to carry it.
        if (compiledCost.Any(part => part is AbilityCostEffect.RemoveChosenCounters)
            && (ability.Trigger.Timing == AbilityType.Resource || AbilityTypes.IsMandatory(ability.Trigger.Timing)))
            throw new RulesNotImplementedException(
                $"'{location.Card}' chooses a number of counters as the cost of a resource or forced ability, which no payment decision asks for");
        AbilityDiscardChoiceLowering.Validate(ability, compiledCost, effect, location);
        AbilityPaymentMeasureLowering.Validate(ability, compiledCost, location, nodes);
        AbilityTallyLowering.Validate(compiledCost, location, nodes);
        AbilityActivationMeasureLowering.Validate(ability, effect, location, nodes);
        AbilitySchemeChoiceLowering.Validate(ability, compiledCost, effect, location);
        AbilityScopedPlayLowering.Validate(ability, compiledCost, effect, location, nodes);
        AbilityRevealMemoryLowering.Validate(ability, location, nodes);
        AbilityAttachmentLowering.RequirePhrase(nodes, hasPhrase, location);
        AbilitySearchLowering.Validate(effect, location);
        AbilitySubjectAreaLowering.Validate(effect, location);
        // rr:when-revealed-abilities: "When a player reveals a card ... all 'When Revealed'
        // abilities on the card resolve." Nothing gates their resolution, so a condition on
        // one is an if inside its effect.
        if (ability.When is not null && ability.Trigger.Timing == AbilityType.WhenRevealed)
            throw (location with { Path = "when" }).Error("a When Revealed ability tests a condition with if");
        return new CompiledCardAbility(ability.Card, ability.Name, ability.Trigger, effect,
        compiledCost,
        ability.When is { } when ? LowerCondition(Syntax(when), lowered with { Path = "when" }) : null,
        ability.Limit, ability.AnyPlayer, ability.Labels?.ToImmutableArray() ?? [],
        ability.PrintedResources, ability.Maximum, address)
    {
        LimitPeriod = AbilityLimit.Validate(ability),
        ResourceRestriction = AbilityResourceRestriction.Validate(ability),
        PrintedCostResource = AbilityPrintedCostResource.Validate(ability),
    };
    }

    // seqEachTargeted describes one listed option of a choice; anywhere else it
    // would claim a legality rule nothing reads.
    private static void ValidateTargetedSentences(List<AbilityEffect> nodes, AbilityLocation location)
    {
        var options = nodes.OfType<AbilityEffect.Choose>().SelectMany(choose => choose.Options).ToHashSet();
        if (nodes.OfType<AbilityEffect.Sequence>().Any(sequence => sequence.EverySentenceTargeted
            && !options.Any(option => ReferenceEquals(option, sequence))))
            throw location.Error("seqEachTargeted is admitted only as a listed choice option");
    }

    private static ImmutableDictionary<string, AbilityCardSelection> LowerAttachments(
        IReadOnlyDictionary<string, AbilityValue>? attachTo)
    {
        var attachments = ImmutableDictionary.CreateBuilder<string, AbilityCardSelection>(StringComparer.Ordinal);
        if (attachTo is null) return attachments.ToImmutable();
        foreach (var (card, target) in attachTo.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            attachments.Add(card, AbilityPlacementLowering.Lower(target, new AbilityLocation(card, 0, "attachTo")));
        }
        return attachments.ToImmutable();
    }

    internal static AbilityValue.Map Syntax(AbilityNode node) => new(
        new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [node.Kind] = node.Argument });

    internal static void Index(AbilityEffect effect, AbilityEffectAddress address,
        ImmutableDictionary<AbilityEffectAddress, AbilityEffect>.Builder effects)
    {
        effects.Add(address, effect);
        void Child(AbilityEffect child, string path) => Index(child, address with { Path = address.Path + "/" + path }, effects);
        void Children(ImmutableArray<AbilityEffect> children, string prefix)
        {
            for (int index = 0; index < children.Length; index++)
            {
                Child(children[index], prefix + "/" + index.ToString(CultureInfo.InvariantCulture));
            }
        }
        if (IndexCollections(effect, Child, Children)) return;
        if (IndexBranches(effect, Child)) return;
        IndexPowers(effect, Child);
    }

    private static bool IndexCollections(
        AbilityEffect effect, Action<AbilityEffect, string> child,
        Action<ImmutableArray<AbilityEffect>, string> children)
    {
        switch (effect)
        {
            case AbilityEffect.Sequence sequence:
                children(sequence.Effects, "seq"); return true;
            case AbilityEffect.Simultaneous simultaneous:
                children(simultaneous.Effects, "and"); return true;
            case AbilityEffect.Choose choose:
                children(choose.Options, "choose/options"); return true;
            default: return false;
        }
    }

    private static bool IndexBranches(
        AbilityEffect effect, Action<AbilityEffect, string> child)
    {
        if (effect is AbilityEffect.Conditional conditional)
        {
            IndexConditional(conditional, child);
            return true;
        }
        switch (effect)
        {
            case AbilityEffect.Dependent dependent:
                string kind = dependent.OnFull ? "then" : "otherwise";
                child(dependent.Effect, kind + "/effect");
                child(dependent.Continuation, kind + "/" + kind); return true;
            case AbilityEffect.EachPlayer eachPlayer:
                child(eachPlayer.Effect, "eachPlayer/effect"); return true;
            case AbilityEffect.ForEach forEach:
                child(forEach.Effect, "forEach/effect"); return true;
            case AbilityEffect.EachTime eachTime:
                child(eachTime.Effect, "eachTime/effect");
                child(eachTime.Then, "eachTime/then"); return true;
            case AbilityEffect.ChooseCard chooseCard:
                child(chooseCard.Effect, "chooseCard/effect"); return true;
            case AbilityEffect.Search search:
                child(search.Then, "search/then"); return true;
            case AbilityEffect.AfterActivation afterActivation:
                child(afterActivation.Effect, "afterActivation/effect"); return true;
            default: return false;
        }
    }

    private static void IndexConditional(
        AbilityEffect.Conditional conditional, Action<AbilityEffect, string> child)
    {
        if (conditional.Then is { } then) child(then, "if/then");
        if (conditional.Else is { } otherwise) child(otherwise, "if/else");
    }

    private static void IndexPowers(
        AbilityEffect effect, Action<AbilityEffect, string> child)
    {
        switch (effect)
        {
            case AbilityEffect.Power power:
                string powerKind = power.Kind switch
                {
                    AbilityPowerKind.Attack => "attack",
                    AbilityPowerKind.Defense => "defense",
                    AbilityPowerKind.Thwart => "thwart",
                    _ => throw new AbilityException("unknown compiled power kind"),
                };
                child(power.Effect, powerKind + "/effect");
                break;
            case AbilityEffect.ThwartGroup group:
                string groupKind = group.Selection switch
                {
                    // A thwart aimed at a selection: of each scheme, or dividing a total among them.
                    AbilityThwartSelection.All or AbilityThwartSelection.Distributed => "thwart",
                    AbilityThwartSelection.LegalPractice => "legalPractice",
                    _ => throw new AbilityException("unknown compiled thwart selection"),
                };
                child(group.Thwart, groupKind + "/power");
                break;
        }
    }
}
