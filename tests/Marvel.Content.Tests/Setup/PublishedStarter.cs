using Marvel.Content.Setup;
using Marvel.Rules.Setup;

namespace Marvel.Content.Tests.Setup;

/// <summary>One hero's published starter, as its divider or deck list prints it.</summary>
/// <remarks>
/// The setup dataset is authored, so nothing regenerates it. This is the second
/// transcription its hero rows are held to: the identity, obligation and nemesis set in
/// printed order, and the signature and starter cards as quantities of consecutive
/// collector numbers.
/// </remarks>
/// <param name="Key">The <c>heroes</c> key.</param>
/// <param name="Identity">The one physical identity card, its faces joined by commas.</param>
/// <param name="Obligations">The obligation cards, one entry for each copy.</param>
/// <param name="NemesisSet">The nemesis set, one entry for each copy, in printed order.</param>
/// <param name="NemesisSetIcon">The set code the nemesis cards print.</param>
/// <param name="Signature">The hero-specific cards: the first collector number and each number's copies.</param>
/// <param name="Starter">The aspect and basic cards: the first collector number and each number's copies.</param>
public sealed record PublishedStarter(
    string Key,
    string Identity,
    string[] Obligations,
    string[] NemesisSet,
    string NemesisSetIcon,
    (int First, int[] Copies) Signature,
    (int First, int[] Copies) Starter)
{
    /// <summary>The separate Invocation deck, for the one identity that prints one.</summary>
    public string[]? Invocations { get; init; }

    /// <summary>Whether a hero row is this starter, card for card.</summary>
    public bool Matches(HeroSetup hero) =>
        hero.Hero.SequenceEqual([Identity])
        && hero.Obligations.SequenceEqual(Obligations)
        && hero.NemesisSet.SequenceEqual(NemesisSet)
        && hero.NemesisSetIcon == NemesisSetIcon
        && hero.AspectRule == DeckAspectRule.Standard
        && Quantities(hero.HeroDeck, Signature)
        && Quantities(hero.PlayerDeck, Starter)
        && (Invocations is null
            ? hero.InvocationDeck is null
            : hero.InvocationDeck is not null && hero.InvocationDeck.Cards.SequenceEqual(Invocations));

    /// <inheritdoc />
    public override string ToString() => Key;

    // A deck is a multiset: the divider prints quantities, not an order.
    private bool Quantities(IReadOnlyList<string> actual, (int First, int[] Copies) printed) =>
        actual.Order(StringComparer.Ordinal).SequenceEqual(printed.Copies.SelectMany((copies, index) =>
            Enumerable.Repeat($"{Identity[..2]}{printed.First + index:000}", copies)));
}
