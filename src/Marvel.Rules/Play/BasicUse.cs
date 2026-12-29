using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>One use of a basic power by one incarnation of a character — <c>rr:basic-power.1</c>.</summary>
public sealed class BasicUse(int actor, int incarnation, string field = BasicUse.AttackField)
{
    /// <summary>The name that stands for the statistic a use is made with, where a modifier names "that power".</summary>
    /// <remarks>Not a state field: <see cref="Modified"/> resolves it against one use. The spelling is ours.</remarks>
    public const string InUse = "basicPower";

    private const string AttackField = "attack";
    private const string ThwartField = "thwart";

    /// <summary>The exact physical performer.</summary>
    public int Actor { get; } = actor;
    /// <summary>The performer incarnation when the use began.</summary>
    public int Incarnation { get; } = incarnation;
    /// <summary>The matching modified field for this basic use.</summary>
    public string Field { get; } = field;

    /// <summary>Whether the exact performer remains in play.</summary>
    public bool IsCurrent(World world) => world.Cards[Actor] is var card
        && card.Incarnation == Incarnation && DeckTypes.IsInPlay(card.Area.Type);

    /// <summary>The activity this use is: an attack or a thwart (rr:attack-player-ability-type.1, rr:thwart.1).</summary>
    public ActivityKind Kind => Field == ThwartField ? ActivityKind.Thwart : ActivityKind.Attack;

    /// <summary>The statistic this use is made with on the board as it stands: <c>attack</c> or <c>thwart</c>.</summary>
    /// <remarks>
    /// An attack uses ATK. A thwart uses THW, unless its scheme has assault — rr:assault.1: "a
    /// character must use its ATK instead of its THW when thwarting that scheme", and
    /// rr:assault.3: "Abilities that increase a character's 'basic power' can be used to
    /// increase that character's ATK when that character thwarts a scheme with assault" — or an
    /// ability has substituted ATK for this thwart (<see cref="ThwartStatSubstitution"/>).
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence that carries this use.</param>
    public string Statistic(World world, Occurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        if (Kind != ActivityKind.Thwart) return Field;
        foreach (var (step, _, owner) in world.Agenda.items)
            if (ReferenceEquals(owner, occurrence) && step.Operation is CharacterThwartOperation { Thwart: var thwart })
                return thwart.UsesAttack || BasicPowerStatus.Assaulted(world, world.Facts, world.Cards[thwart.Scheme])
                    ? AttackField : ThwartField;
        return Field;
    }

    /// <summary>The statistic a modifier of <paramref name="field"/> changes for the use this occurrence carries, and whether it follows that use.</summary>
    /// <remarks>
    /// A named statistic is itself. <see cref="InUse"/> is the one the use is made with now
    /// (<see cref="Statistic"/>), and follows the use: ruling:9cfb9119e5c7f0d7, such an ability
    /// "boosts the stat currently being used to perform the associated action".
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence the modifier is made in.</param>
    /// <param name="field">The statistic as the ability names it.</param>
    public static (string Field, bool Follows) Modified(World world, Occurrence occurrence, string field)
    {
        ArgumentNullException.ThrowIfNull(occurrence);
        if (!string.Equals(field, InUse, StringComparison.Ordinal)) return (field, false);
        return occurrence.BasicUse is { } use ? (use.Statistic(world, occurrence), true)
            : throw new RulesNotImplementedException("the basic power in use was named outside a use of one");
    }

    /// <summary>The power <see cref="InUse"/> names for a character, read in the use this occurrence carries.</summary>
    /// <remarks>
    /// For the character making the use it is the statistic the use is made with
    /// (<see cref="Statistic"/>). For any other character it is its "matching power": the one the
    /// basic power names, THW for a thwart even of a scheme with assault. rr:assault.1 binds only
    /// "a character ... thwarting that scheme", so that second half is ours. rr:modifiers.4: "if a
    /// value is below zero, it is treated as zero".
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence that carries the use.</param>
    /// <param name="character">Whose power.</param>
    public static long Power(World world, Occurrence occurrence, Card character)
    {
        return Math.Max(0, StateFields.Modified(world, character, PowerField(world, occurrence, character), world.Facts, world.Players));
    }

    /// <summary>The statistic <see cref="Power"/> reads for a character: <c>attack</c> or <c>thwart</c>.</summary>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">The occurrence that carries the use.</param>
    /// <param name="character">Whose power.</param>
    public static string PowerField(World world, Occurrence occurrence, Card character)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(character);
        if (occurrence.BasicUse is not { } use)
            throw new RulesNotImplementedException("the basic power in use was read outside a use of one");
        return use.Actor == character.ObjectId ? use.Statistic(world, occurrence) : use.Field;
    }

    internal static BasicUse? ForAttack(World world, ICardFacts facts, CharacterAttack attack) =>
        attack.Amount < 0 && attack.Source < 0 && attack.Continuation is null
            ? new(attack.Attacker, world.Cards[attack.Attacker].Incarnation) : null;

    internal static BasicUse? ForThwart(World world, CharacterThwart thwart) =>
        thwart.Amount < 0 && thwart.Source < 0 && thwart.Continuation is null
            ? new(thwart.Thwarter, world.Cards[thwart.Thwarter].Incarnation, ThwartField) : null;

    // A basic attack or thwart is also a use of a basic power (rr:basic-power.1), so its
    // occurrence carries that condition beside its own. Heroes and allies have these powers.
    internal static IReadOnlyList<string> ThwartConditions(World world, ICardFacts facts,
        CharacterThwart thwart, IReadOnlyList<string> ordinary) =>
        ForThwart(world, thwart) is not null && Uses(world, facts, thwart.Thwarter)
            ? [.. ordinary, BasicPowerTiming.Initiated] : ordinary;

    internal static IReadOnlyList<string> AttackConditions(World world, ICardFacts facts,
        CharacterAttack attack, IReadOnlyList<string> ordinary) =>
        ForAttack(world, facts, attack) is not null && Uses(world, facts, attack.Attacker)
            ? [.. ordinary, BasicPowerTiming.Initiated] : ordinary;

    private static bool Uses(World world, ICardFacts facts, int character) =>
        EffectiveCards.Kind(world.Cards[character], facts) is CardKind.Hero or CardKind.Ally;
}
