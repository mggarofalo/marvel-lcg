using System.Globalization;

namespace Marvel.Cards.Dsl;

/// <summary>A deterministic source location for authored ability diagnostics.</summary>
/// <remarks>
/// The engine chooses this diagnostic spelling. It is not a session-ledger
/// address and does not change the existing continuation wire format.
/// </remarks>
public sealed record AbilityLocation(string Card, int Ability, string Path)
{
    /// <summary>Whether this location is inside the effect of an attack.</summary>
    /// <remarks>
    /// rr:attack-player-ability-type.2.1: an ability labeled as an attack "is considered a single attack,
    /// even if that attack deals multiple instances of damage". Damage an attack's effect deals
    /// is that attack's damage, so the lowering reads where it stands.
    /// </remarks>
    public bool InAttack { get; init; }

    /// <summary>Whether this place is inside a thwart's own effect.</summary>
    /// <remarks>
    /// rr:thwart.2.1: an ability labeled as a thwart "is considered a single thwart, even if that
    /// thwart removes multiple instances of threat". What a thwart ignores (rr:ignore) is written
    /// in that thwart's effect, so the lowering reads where it stands.
    /// </remarks>
    public bool InThwart { get; init; }

    /// <summary>The names in scope here that a power with several targets gave them.</summary>
    /// <remarks>
    /// rr:target: a chosen element "becomes the target of that function or ability for the duration
    /// of that function's or ability's resolution". How many cards a name can hold is known from
    /// what bound it: a choice binds one card, a power aimed at a selection binds several. Keeping
    /// that with the place a name is read is ours.
    /// </remarks>
    public System.Collections.Immutable.ImmutableHashSet<string> SeveralNames { get; init; } = [];

    /// <summary>Whether this place is the power of a thwart of several schemes, whose name holds them all.</summary>
    public bool InSchemeGroup { get; init; }

    /// <summary>What answers a declared area written here.</summary>
    /// <remarks>
    /// The lowering of a book sets its own binder on each ability's effect, cost and condition.
    /// Every other location keeps the shared default, so two fresh locations with the same card,
    /// ability and path stay equal, which the macro trace relies on.
    /// </remarks>
    public Binding.AbilityAreaBinder Areas { get; init; } = Binding.AbilityAreaBinder.Refused;

    /// <summary>The location of a named child.</summary>
    public AbilityLocation Child(string name) => this with { Path = Path + "/" + name };

    /// <summary>The location of an item in an authored list.</summary>
    public AbilityLocation Item(int index) => Child(index.ToString(CultureInfo.InvariantCulture));

    /// <summary>An authored-data failure at this location.</summary>
    public AbilityException Error(string message) => new(this, message);
}
