namespace Marvel.Cards.Dsl;

/// <summary>The DSL sort a macro parameter accepts, checked by the lowering for that position.</summary>
/// <remarks>
/// The sorts are ours: the rulebook says nothing about macros. Each is the
/// position an argument can stand in, and an argument is checked by lowering it
/// there, so a macro admits nothing the kernel words would refuse.
/// </remarks>
public enum AbilityMacroSort
{
    /// <summary>A number or numeric operation.</summary>
    Amount,

    /// <summary>A condition.</summary>
    Condition,

    /// <summary>A card selection.</summary>
    Selector,

    /// <summary>An effect.</summary>
    Effect,

    /// <summary>A timing point that ends a lasting effect.</summary>
    Duration,

    /// <summary>A bare word.</summary>
    Word,

    /// <summary>A player relation.</summary>
    Player,
}
