using Marvel.Session;

namespace Marvel.Server;

/// <summary>One folder of added content as it was read from disk: its id, its files' text and their fingerprints.</summary>
/// <param name="Id">The folder's name, which is the source's id.</param>
/// <param name="Identity">What a save of a game that uses this source records.</param>
/// <param name="Cards">The text of its <c>cards.json</c>, or null.</param>
/// <param name="Setup">The text of its <c>setup.json</c>, or null.</param>
/// <param name="Abilities">The text of its <c>abilities.json</c>, or null.</param>
internal sealed record ContentSource(string Id, ContentSourceIdentity Identity, string? Cards, string? Setup, string? Abilities);
