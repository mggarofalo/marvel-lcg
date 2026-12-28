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

    /// <summary>The location of a named child.</summary>
    public AbilityLocation Child(string name) => this with { Path = Path + "/" + name };

    /// <summary>The location of an item in an authored list.</summary>
    public AbilityLocation Item(int index) => Child(index.ToString(CultureInfo.InvariantCulture));

    /// <summary>An authored-data failure at this location.</summary>
    public AbilityException Error(string message) => new(this, message);
}
