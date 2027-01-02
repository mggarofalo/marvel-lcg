using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Binding;

/// <summary>Answers each <c>{"area": id}</c> a book writes, for one lowering of that book.</summary>
/// <remarks>
/// <para>
/// The lowering hands over the id, the use its slot needs and where the row wrote it,
/// and compares the id with nothing itself: every lookup and every refusal is here,
/// outside <c>Dsl/</c>, so a declared id can never become a word of the card
/// language. That separation is the engine's choice.
/// </para>
/// <para>
/// A binder made with declarations refuses an id none of them holds and a use that
/// does not fit the kind, at the row's location. One made without
/// (<see cref="Unbound"/>) accepts every id and records no declaration, which is how
/// a row is read on its own, before any setup dataset is known. <see cref="Refused"/>
/// stands wherever no book is being lowered: a trigger's role filter and an
/// <c>attachTo</c> name no declared area, which is our refusal.
/// </para>
/// <para>
/// A binder also records which ids each printed face names, so that creating a game
/// can check that every one is brought by that game.
/// </para>
/// <para>
/// The shared <see cref="Refused"/> holds nothing, and is a record so that the engine's rule
/// against shared mutable state can see that. A recording binder is equal only to itself.
/// </para>
/// </remarks>
public abstract record AbilityAreaBinder
{
    private protected AbilityAreaBinder() { }

    /// <summary>The binder of a place where no declared area may be written.</summary>
    public static AbilityAreaBinder Refused { get; } = new RefusingBinder();

    /// <summary>A binder that accepts every id and attaches no declaration.</summary>
    public static AbilityAreaBinder Unbound() => new UnboundBinder();

    /// <summary>A binder over the areas a setup dataset declares.</summary>
    /// <param name="declarations">Every declaration of the dataset.</param>
    public static AbilityAreaBinder Over(IEnumerable<AreaDeclaration> declarations)
    {
        ArgumentNullException.ThrowIfNull(declarations);
        var byId = new Dictionary<string, AreaDeclaration>(StringComparer.Ordinal);
        foreach (var declaration in declarations)
        {
            byId.Add(declaration.Id, declaration);
            if (declaration.DiscardPile is { } pile) byId.Add(pile.Id, declaration);
        }

        return new BoundBinder(byId);
    }

    /// <summary>Whether every place this binder answered carries its declaration.</summary>
    public abstract bool Binds { get; }

    /// <summary>The declared ids each printed face has named so far, in ordinal order.</summary>
    public abstract ImmutableDictionary<string, ImmutableArray<string>> Named();

    /// <summary>The place a row names.</summary>
    /// <param name="id">The id the row writes.</param>
    /// <param name="use">What the slot needs the place to be.</param>
    /// <param name="location">Where the row writes it.</param>
    /// <exception cref="AbilityException">The id is not declared, or the place does not fit the use.</exception>
    public abstract AbilityDeclaredArea Resolve(string id, AbilityAreaUse use, AbilityLocation location);

    // Holds nothing, so the one shared instance is the same for every lowering.
    private sealed record RefusingBinder : AbilityAreaBinder
    {
        public override bool Binds => true;

        public override ImmutableDictionary<string, ImmutableArray<string>> Named() =>
            ImmutableDictionary<string, ImmutableArray<string>>.Empty;

        public override AbilityDeclaredArea Resolve(string id, AbilityAreaUse use, AbilityLocation location)
        {
            ArgumentNullException.ThrowIfNull(location);
            throw location.Error("a declared area is named only in an ability's effect, cost or condition");
        }
    }

    // One per lowering of one book: it remembers which ids each face named.
    private abstract record RecordingBinder : AbilityAreaBinder
    {
        private readonly SortedDictionary<string, SortedSet<string>> named = new(StringComparer.Ordinal);

        public sealed override ImmutableDictionary<string, ImmutableArray<string>> Named() =>
            named.ToImmutableDictionary(pair => pair.Key, pair => pair.Value.ToImmutableArray(), StringComparer.Ordinal);

        public sealed override AbilityDeclaredArea Resolve(string id, AbilityAreaUse use, AbilityLocation location)
        {
            ArgumentNullException.ThrowIfNull(id);
            ArgumentNullException.ThrowIfNull(location);
            var area = Answer(id, use, location);
            if (!named.TryGetValue(location.Card, out var ids)) named.Add(location.Card, ids = new(StringComparer.Ordinal));
            ids.Add(id);
            return area;
        }

        private protected abstract AbilityDeclaredArea Answer(string id, AbilityAreaUse use, AbilityLocation location);
    }

    private sealed record UnboundBinder : RecordingBinder
    {
        public override bool Binds => false;

        private protected override AbilityDeclaredArea Answer(string id, AbilityAreaUse use, AbilityLocation location) =>
            new(id, null);
    }

    private sealed record BoundBinder : RecordingBinder
    {
        private readonly Dictionary<string, AreaDeclaration> byId;

        internal BoundBinder(Dictionary<string, AreaDeclaration> byId) => this.byId = byId;

        public override bool Binds => true;

        private protected override AbilityDeclaredArea Answer(string id, AbilityAreaUse use, AbilityLocation location)
        {
            if (!byId.TryGetValue(id, out var declaration))
                throw location.Error($"no area '{id}' is declared in the setup dataset");
            var type = declaration.TypeOf(id);
            // rr:deck.1: only a deck has a top card and is shuffled into. A deck is facedown, so
            // no selection reads its cards and no card is put there except by a shuffle; refusing
            // a top or bottom placement is ours.
            if (use == AbilityAreaUse.Deck && type != DeckType.DeclaredDeck)
                throw location.Error($"'{id}' is declared as a {Kind(type)}; only a deck has a top card or is shuffled into");
            if (use == AbilityAreaUse.Open && type == DeckType.DeclaredDeck)
                throw location.Error($"'{id}' is declared as a deck, which is hidden: its cards are not selected, and a card enters it only 'shuffled'");
            return new(id, declaration);
        }

        private static string Kind(DeckType type) => type == DeckType.DeclaredDiscardPile ? "discard pile" : "pile";
    }
}
