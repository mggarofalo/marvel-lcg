using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Flipping a card: <c>rr:flip</c>.</summary>
/// <remarks>
/// <para>
/// A card stores two facts, the side that shows and whether it lies faceup.
/// <see cref="Turn"/> is the one operation that changes either, and it decides
/// what the card keeps. <see cref="CardFlipOperation"/> is a flip an ability
/// instructs: the same turn inside its timing window.
/// </para>
/// <para>What a turned card keeps:</para>
/// <list type="bullet">
/// <item>An identity keeps everything. <c>rr:form-change-form.2</c>: "When a
/// player changes form, only the form changes."</item>
/// <item>A side of the same card type keeps everything. <c>rr:flip.2.1</c>:
/// "the card retains all attached cards, tucked cards, status cards, and
/// tokens."</item>
/// <item>A side of a different card type keeps none of them.
/// <c>rr:flip.2.2</c>: "all attached cards, tucked cards, status cards, and
/// tokens are discarded from the card." The damage on an ally or a minion is
/// tokens (<c>rr:damage.2</c>: "Damage on an ally or minion is tracked by
/// damage tokens"), so it goes too.</item>
/// <item>A card turned facedown or faceup where it lies keeps everything.
/// That is ours: the rule compares the card types of two faces, and a card
/// back has none.</item>
/// </list>
/// <para>
/// Ours as well: the card stays ready or exhausted, and a flip in play is
/// neither entering nor leaving play, so the copy and its lasting effects stay.
/// </para>
/// </remarks>
public static class CardFlip
{
    /// <summary>The event verb of a flip an ability instructs. The spelling is ours.</summary>
    public const string Verb = "Flip";

    /// <summary>What turning a card over arrives at, or null when no rule says.</summary>
    /// <remarks>
    /// <c>rr:flip</c>: "turn that card upside down so that the face that was
    /// faceup is now facedown." A card of two sides shows the other one. A card
    /// of one side has a card back, so it lies the other way up. A card of
    /// three or more sides needs its destination named (<c>rr:flip.1</c>), and
    /// a two-sided card lying facedown shows neither side; both are null.
    /// </remarks>
    public static CardTurn? Over(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Faces.Count switch
        {
            1 => new CardTurn.Facing(!card.FaceUp),
            2 when card.FaceUp => new CardTurn.Side(card.Faces[card.FaceIndex == 0 ? 1 : 0]),
            _ => null,
        };
    }

    /// <summary>Whether a turn would change the card: it has the side, or can lie that way, and does not already.</summary>
    /// <remarks>
    /// A double-sided card has no card back (<c>rr:double-sided-card</c>: "neither
    /// of its sides has a card back"), so it is never turned facedown.
    /// </remarks>
    public static bool Changes(Card card, CardTurn to)
    {
        ArgumentNullException.ThrowIfNull(card);
        return to switch
        {
            CardTurn.Side side => card.FaceId != side.Face && card.Faces.Contains(side.Face, StringComparer.Ordinal),
            CardTurn.Facing facing => card.FaceUp != facing.FaceUp && card.Faces.Count == 1,
            _ => throw new ArgumentOutOfRangeException(nameof(to)),
        };
    }

    /// <summary>Changes the side a card shows or the way it lies, and applies what it keeps.</summary>
    /// <returns>Whether the card changed.</returns>
    public static bool Turn(
        World world, ICardFacts facts, Card card, CardTurn to,
        string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(events);

        if (to is CardTurn.Side { Face: var named } && !card.Faces.Contains(named, StringComparer.Ordinal))
            throw new ArgumentException($"card {card.ObjectId} has no face '{named}'", nameof(to));
        if (!Changes(card, to)) return false;

        if (to is CardTurn.Facing facing)
        {
            if (facing.FaceUp) card.TurnFaceUp();
            else card.TurnFaceDown();
            return true;
        }

        string face = ((CardTurn.Side)to).Face;
        if (!KeepsAll(world, facts, card, face)) DiscardHeld(world, facts, card, trigger, events);
        card.TurnTo(face);
        return true;
    }

    // rr:form-change-form.2 for an identity, rr:flip.2.1 for a side of the same card type.
    private static bool KeepsAll(World world, ICardFacts facts, Card card, string face) =>
        world.Seats.Any(seat => ReferenceEquals(seat.IdentityCard, card))
        || EffectiveCards.Kind(card, facts) == facts.Kind(face);

    // rr:flip.2.2. The whole hosted tree is preflighted before the side or any
    // attachment moves, so an unsupported permanent attachment cannot leave a
    // half-flipped board behind.
    private static void DiscardHeld(World world, ICardFacts facts, Card card, string trigger, List<GameEvent> events)
    {
        Discard.PreflightAttachments(world, card);
        Discard.Attachments(world, card, trigger, events);

        // "All ... tokens are discarded from the card." Zero is the engine's
        // representation of an empty registered token pool.
        foreach (var (kind, held) in card.Tokens.ToList())
        {
            if (held <= 0) continue;
            card.PlaceTokens(kind, -held);
            events.Add(new FieldSet(card.ObjectId, kind, held, 0) { Trigger = trigger, Verb = Verb });
        }

        // rr:damage.2: an ally's or a minion's damage is damage tokens. A dial
        // (rr:damage.1) is not a token and stays where it is set.
        if (card.Damage > 0 && EffectiveCards.Kind(card, facts) is CardKind.Ally or CardKind.Minion)
        {
            long printed = DamagePlacement.Health(world, facts, card);
            long before = Math.Max(0, printed - card.Damage);
            card.TakeDamage(-card.Damage);
            events.Add(new FieldSet(card.ObjectId, "health", before, printed) { Trigger = trigger, Verb = Verb });
        }
    }

    /// <summary>Turns a card to a named side and reports it.</summary>
    public static void To(
        World world, ICardFacts facts, Card card, string face,
        string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(face);
        Turn(world, facts, card, new CardTurn.Side(face), trigger, events);
        events.Add(Flipped(card, trigger, Verb));
    }

    /// <summary>Whether a turn would change the forms a player is in.</summary>
    /// <remarks>
    /// Such a flip is a form change: <c>rr:form-change-form.1</c> for an
    /// identity, and <c>.6.2</c> for a card whose keyword grants a form, whose
    /// change "does count as changing form for the purpose of triggering card
    /// effects". It is read before the card turns, off the same facts
    /// <see cref="Forms.Grants"/> reads after it.
    /// </remarks>
    public static bool ChangesForms(World world, ICardFacts facts, Card card, CardTurn to)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(card);
        if (!Changes(card, to) || !DeckTypes.IsInPlay(card.Area.Type)) return false;
        var (face, faceUp) = to is CardTurn.Side side ? (side.Face, card.FaceUp) : (card.FaceId, ((CardTurn.Facing)to).FaceUp);
        if (world.Seats.Any(seat => ReferenceEquals(seat.IdentityCard, card)))
            return Forms.OfFace(card.FaceId, facts) != Forms.OfFace(face, facts) || facts.Title(card.FaceId) != facts.Title(face);
        return card.Owner >= 0 && Granted(facts, card.FaceId, card.FaceUp) != Granted(facts, face, faceUp);
    }

    // The form a faceup face grants by keyword, with the title that names it.
    private static (string Type, string Title)? Granted(ICardFacts facts, string face, bool faceUp) =>
        faceUp && facts.FormKeyword(face) is { } type ? (type, facts.Title(face)) : null;

    /// <summary>The event of a card that has flipped.</summary>
    /// <remarks>A card lying facedown exposes no face (<see cref="OccurrenceFaces"/>).</remarks>
    public static CardsFlipped Flipped(Card card, string trigger, string verb) => new([card.ObjectId], card.FaceUp)
    {
        SubjectFaces = OccurrenceFaces.For(card),
        Trigger = trigger,
        Verb = verb,
    };
}
