using System.Text.Json;
using System.Text.Json.Serialization;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Session;

/// <summary>The non-game identity and durable lifecycle of one hosted table.</summary>
public sealed record SessionIdentity(
    [property: JsonRequired] string StorageId,
    [property: JsonRequired] string Label,
    [property: JsonRequired] SessionLifecycle Lifecycle)
{
    /// <summary>The same table after its owner closes it.</summary>
    /// <exception cref="InvalidOperationException">The table is already retired.</exception>
    public SessionIdentity Retire() => Lifecycle == SessionLifecycle.Active
        ? this with { Lifecycle = SessionLifecycle.Retired }
        : throw new InvalidOperationException("a retired table cannot be retired again");
}
