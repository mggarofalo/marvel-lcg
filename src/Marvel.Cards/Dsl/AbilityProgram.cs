using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>An immutable, validated ability book with deterministic effect addresses.</summary>
public sealed class AbilityProgram
{
    internal AbilityProgram(
        ImmutableArray<CompiledCardAbility> abilities,
        ImmutableHashSet<string> authored,
        ImmutableDictionary<string, AbilityCardSelection> attachTo,
        ImmutableHashSet<string> controlledByFirstPlayer,
        ImmutableHashSet<string> placementOnly,
        ImmutableDictionary<string, CardCounterPool> counterPools,
        ImmutableDictionary<AbilityEffectAddress, AbilityEffect> effects)
    {
        Abilities = abilities;
        Authored = authored;
        AttachTo = attachTo;
        ControlledByFirstPlayer = controlledByFirstPlayer;
        PlacementOnly = placementOnly;
        CounterPools = counterPools;
        Effects = effects;
        Profiles = AbilityProfileDefinitions.Compile(abilities, effects);
        AbilityBaseDefinitions.Validate(abilities, effects);
        AbilityEnvironmentTraits.Validate(abilities, effects);
        AbilityConstantGrants.Validate(abilities, effects);
        EnclosingThwarts = Run.AbilityIgnores.Index(abilities);
        byCard = abilities.GroupBy(ability => ability.Card, StringComparer.Ordinal)
            .ToImmutableDictionary(group => group.Key, group => group.ToImmutableArray(), StringComparer.Ordinal);
    }

    private readonly ImmutableDictionary<string, ImmutableArray<CompiledCardAbility>> byCard;

    /// <summary>Abilities in their authored order.</summary>
    public ImmutableArray<CompiledCardAbility> Abilities { get; }
    /// <summary>Faces known to be authored, including those with no abilities.</summary>
    public ImmutableHashSet<string> Authored { get; }
    /// <summary>Checked attachment relations by printed face.</summary>
    public ImmutableDictionary<string, AbilityCardSelection> AttachTo { get; }
    /// <summary>Faces whose setup controller is the first player.</summary>
    public ImmutableHashSet<string> ControlledByFirstPlayer { get; }
    /// <summary>Faces with known placement and reveal silence only.</summary>
    public ImmutableHashSet<string> PlacementOnly { get; }
    /// <summary>Starting counter pools by printed face.</summary>
    public ImmutableDictionary<string, CardCounterPool> CounterPools { get; }
    /// <summary>Validated printed scheme destinations; omission preserves the main-scheme rule.</summary>
    public ImmutableDictionary<string, AbilitySchemeDestination> SchemeDestinations { get; internal init; }
        = ImmutableDictionary.Create<string, AbilitySchemeDestination>(StringComparer.Ordinal);
    /// <summary>Validated form restrictions on hand resource generation.</summary>
    public ImmutableDictionary<string, string> HandResourceForms { get; internal init; }
        = ImmutableDictionary.Create<string, string>(StringComparer.Ordinal);
    /// <summary>Which macro each expanded position came from, by its location in the expanded book.</summary>
    /// <remarks>
    /// For captions and diagnostics only: execution and legality read the kernel
    /// nodes in <see cref="Abilities"/> and never this.
    /// </remarks>
    public ImmutableDictionary<AbilityLocation, AbilityExpansion> Expansions { get; internal init; }
        = ImmutableDictionary<AbilityLocation, AbilityExpansion>.Empty;
    /// <summary>The declared area ids each printed face names, in ordinal order; a face that names none is absent.</summary>
    /// <remarks>Creating a game checks each against the areas that game brings.</remarks>
    public ImmutableDictionary<string, ImmutableArray<string>> AreasNamed { get; internal init; }
        = ImmutableDictionary.Create<string, ImmutableArray<string>>(StringComparer.Ordinal);
    /// <summary>Whether every declared area the book names carries its declaration.</summary>
    /// <remarks>A book lowered alone does not, and cannot phrase or run an ability that names one.</remarks>
    public bool AreasBound { get; internal init; } = true;
    /// <summary>The macro an ability's effect, cost or a part of them came from, or null.</summary>
    /// <param name="card">The printed face.</param>
    /// <param name="ability">The ability's ordinal on that face.</param>
    /// <param name="path">The position in the expanded ability, such as <c>cost/and/1</c>.</param>
    public AbilityExpansion? ExpansionAt(string card, int ability, string path) =>
        Expansions.GetValueOrDefault(new AbilityLocation(card, ability, path));
    /// <summary>Every effect and its stable structural address.</summary>
    public ImmutableDictionary<AbilityEffectAddress, AbilityEffect> Effects { get; }
    /// <summary>Temporary identities declared by authored constant definitions.</summary>
    public ImmutableDictionary<string, EffectiveCardProfile> Profiles { get; }

    /// <summary>Each effect node standing in a thwart's effect, by identity, with that thwart.</summary>
    /// <remarks>What a removal's thwart ignores is asked before the thwart is resolving (<see cref="Run.AbilityIgnores"/>).</remarks>
    internal System.Collections.Frozen.FrozenDictionary<AbilityEffect, AbilityEffect.Power> EnclosingThwarts { get; }

    /// <summary>The abilities on one printed face, in authored order.</summary>
    public ImmutableArray<CompiledCardAbility> On(string card) => byCard.GetValueOrDefault(card, []);

    /// <summary>Every effect node, grouped by the card ability that holds it.</summary>
    /// <remarks>Each group keeps the order in which <see cref="Effects"/> enumerates its nodes.</remarks>
    internal ILookup<(string Card, int Ability), AbilityEffect> EffectsByAbility() =>
        Effects.ToLookup(pair => (pair.Key.Card, pair.Key.Ability), pair => pair.Value);

    /// <summary>Whether the program defines this card's reveal, including known silence.</summary>
    public bool KnowsWhenRevealed(string card) => Authored.Contains(card) || PlacementOnly.Contains(card);
}
