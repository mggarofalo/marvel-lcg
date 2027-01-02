using Marvel.Content.Setup;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>A game factory whose dataset identities make durable replay meaningful.</summary>
public interface IDurableGameFactory : IGameFactory
{
    /// <summary>The replay contracts of this factory, and every content source it has loaded.</summary>
    /// <remarks>A save is checked against this: each source the save names must be loaded, unchanged.</remarks>
    SessionCompatibility Compatibility { get; }

    /// <summary>What a save of these games records: the replay contracts, and only the sources the games use.</summary>
    /// <remarks>A factory that deals every game from the same content records all of it.</remarks>
    SessionCompatibility CompatibilityOf(IReadOnlyList<SessionSetup> games) => Compatibility;
}
