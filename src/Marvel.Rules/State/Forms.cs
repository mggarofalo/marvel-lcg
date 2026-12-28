using Marvel.Rules.Play;

namespace Marvel.Rules.State;

/// <summary>
/// What form a player is in — read off the board, never stored.
/// </summary>
/// <remarks>
/// <para>
/// <c>rr:identity</c>: "A player's identity card is a double-sided card that
/// represents their hero on one side and their alter-ego on the other. <b>The
/// side that is face up indicates the form</b> <i>(hero or alter-ego)</i> that
/// player is currently in." So form is a question the board already answers.
/// Anything storing it would be a second copy that can disagree with the card,
/// and <c>rr:form-change-form.3</c> guarantees the two ways of changing it do
/// not go through one place.
/// </para>
/// <para>
/// <b>Not a boolean, and not two options.</b> <c>rr:form-change-form.6</c>
/// permits a card with a "[type] form" keyword to grant a form in addition to
/// hero or alter-ego form. The representation supports that rules pattern
/// without changing the form model.
/// </para>
/// <para>
/// Additional forms are not emitted into the state digest. The reserved
/// <c>f_&lt;name&gt;</c> namespace is a wire-format boundary that must be specified
/// and pinned before a product using it becomes executable.
/// </para>
/// <para>
/// A foldable identity with more than two faces is a different case again.
    /// Its destination must be selected explicitly when more than one is legal.
    /// Selecting a face preserves the same physical identity and its state.
/// </para>
/// </remarks>
public static class Forms
{
    /// <summary>Hero form. <c>rr:hero-hero-form</c>.</summary>
    public const string Hero = "hero";

    /// <summary>Alter-ego form. <c>rr:alter-ego-alter-ego-form</c>.</summary>
    public const string AlterEgo = "alter-ego";

    /// <summary>
    /// The form a single face puts a player in, or null if it is not an
    /// identity face.
    /// </summary>
    /// <param name="faceId">A printed card id.</param>
    /// <param name="facts">The printed card data.</param>
    public static string? OfFace(string faceId, ICardFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts.Kind(faceId) switch
        {
            CardKind.Hero => Hero,
            CardKind.AlterEgo => AlterEgo,
            _ => null,
        };
    }

    /// <summary>
    /// Every form a seat is currently in.
    /// </summary>
    /// <remarks>
    /// The faceup side of the identity card, plus every faceup card in play
    /// this player owns that carries a "[type] form" keyword. Both halves are
    /// read fresh: <c>rr:modifiers</c>'s "the game constantly checks" applies
    /// to this as much as to a variable quantity.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="seat">Whose forms.</param>
    /// <param name="facts">The printed card data.</param>
    public static IReadOnlySet<string> Of(World world, Seat seat, ICardFacts facts)
        => Collect(world, seat, facts, null);

    /// <summary>Forms with a speculative identity face and the live additional-form cards.</summary>
    public static IReadOnlySet<string> OfIdentityFace(World world, Seat seat, ICardFacts facts, string identityFace)
        => Collect(world, seat, facts, identityFace);

    private static SortedSet<string> Collect(World world, Seat seat, ICardFacts facts, string? identityFace)
    {
        // Sorted, and ordinally. Non-negotiable 1 in `AGENTS.md` forbids
        // "iteration over unordered set/dict where order can affect game
        // state", and a form set is read to decide what a card may do -- a hash
        // set would hand two runs of one game different orders.
        var forms = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var grant in GrantsOf(world, seat, facts, identityFace))
        {
            forms.Add(grant.Type);
        }

        return forms;
    }

    /// <summary>
    /// Every form a seat is in, with the card whose faceup face grants it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The one reading of the board every form question is answered from. The
    /// identity's faceup face grants hero or alter-ego form (<c>rr:identity</c>),
    /// and <c>rr:form-change-form.6</c>: "Cards with the '[type] form' keyword
    /// grant an identity unique forms." Printed text names such a form by the
    /// granting face's title and the keyword's type, "Dense mass form", so a
    /// grant carries both.
    /// </para>
    /// <para>
    /// The identity first, then the form cards in the order the board holds
    /// them. That a keyword form is granted to the card's owner is ours: the
    /// rule says "an identity" and no more.
    /// </para>
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="seat">Whose forms.</param>
    /// <param name="facts">The printed card data.</param>
    public static IReadOnlyList<FormGrant> Grants(World world, Seat seat, ICardFacts facts) =>
        GrantsOf(world, seat, facts, null);

    private static List<FormGrant> GrantsOf(World world, Seat seat, ICardFacts facts, string? identityFace)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(facts);
        if (identityFace is not null && (seat.IdentityCard is null
            || !seat.IdentityCard.Faces.Contains(identityFace, StringComparer.Ordinal)))
            throw new ArgumentException("Face must belong to the identity.", nameof(identityFace));

        var grants = new List<FormGrant>();
        if (seat.IdentityCard is { } identity && OfFace(identityFace ?? identity.FaceId, facts) is { } own)
        {
            // `rr:identity.4` -- the faceup side is in play and the facedown
            // side is out of play, so there is no question of being in both.
            grants.Add(new(identity, own, facts.Title(identityFace ?? identity.FaceId)));
        }

        grants.AddRange(KeywordGrants(world, seat, facts, identityFace));
        return grants;
    }

    // The forms the seat's faceup cards in play grant by keyword, in board order.
    private static IEnumerable<FormGrant> KeywordGrants(World world, Seat seat, ICardFacts facts, string? identityFace)
    {
        foreach (var card in world.Areas.Where(area => DeckTypes.IsInPlay(area.Type)).SelectMany(area => area.Cards))
        {
            string face = card == seat.IdentityCard ? identityFace ?? card.FaceId : card.FaceId;
            if (card.Owner == seat.Index && card.FaceUp && facts.FormKeyword(face) is { } granted)
            {
                yield return new(card, granted, facts.Title(face));
            }
        }
    }

    /// <summary>Whether a seat is in one particular form.</summary>
    /// <param name="world">The board.</param>
    /// <param name="seat">Whose form.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="form">The form's name.</param>
    public static bool In(World world, Seat seat, ICardFacts facts, string form) =>
        Of(world, seat, facts).Contains(form);

    /// <summary>Whether a seat is in one form, and if a title is given, the form a face of that title grants.</summary>
    /// <remarks>
    /// "Play only if Vision is in Dense mass form" asks for the mass form the
    /// face titled Dense grants, and no other mass form.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="seat">Whose form.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="form">The form's type: hero, alter-ego or a keyword's.</param>
    /// <param name="title">The granting face's title, or null for any.</param>
    public static bool In(World world, Seat seat, ICardFacts facts, string form, string? title) =>
        Grants(world, seat, facts).Any(grant => string.Equals(grant.Type, form, StringComparison.Ordinal)
            && (title is null || string.Equals(grant.Title, title, StringComparison.Ordinal)));

    /// <summary>Flips a keyword-form card and schedules the form-change window.</summary>
    /// <remarks>
    /// <c>rr:form-change-form.6.2</c> makes this a form change for triggered
    /// effects but excludes it from the identity's once-per-turn flip limit.
    /// Accordingly this schedules <see cref="Steps.FormChanged"/> and never
    /// writes <see cref="Seat.FormChangedInRound"/>.
    /// </remarks>
    public static void ChangeAdditional(
        World world, Seat seat, ICardFacts facts, Card formCard,
        bool faceUp, int round, string trigger, List<Events.GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(formCard);
        ArgumentNullException.ThrowIfNull(events);

        if (!DeckTypes.IsInPlay(formCard.Area.Type)
            || formCard.Owner != seat.Index
            || facts.FormKeyword(formCard.FaceId) is null)
        {
            throw new Play.RulesNotImplementedException(
                $"card {formCard.ObjectId} does not grant '{seat.Name}' an additional form");
        }

        if (formCard.FaceUp == faceUp)
        {
            return;
        }

        if (faceUp)
        {
            formCard.TurnFaceUp();
        }
        else
        {
            formCard.TurnFaceDown();
        }

        events.Add(new Events.CardsFlipped([formCard.ObjectId], faceUp)
        {
            Trigger = trigger,
            Verb = "Change_Form",
        });
        world.Agenda.Then(new PhaseStep(
            new LifecycleOperation(LifecycleKind.FormChanged),
            round,
            0,
            Index: seat.Index,
            Subject: formCard.ObjectId,
            Seat: seat.Index
        ));
    }

    /// <summary>
    /// Flip a seat's identity card to its other side.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>rr:form-change-form.2</c>: "When a player changes form, <b>only the
    /// form changes.</b> The character retains their sustained damage, status
    /// cards, lasting effects, attached cards, tucked cards, tokens, and
    /// current state <i>(ready or exhausted)</i>." Nothing here touches any of
    /// them, and that is the implementation — a face change on one card, with
    /// every other field of that card left alone.
    /// </para>
    /// <para>
    /// <b>This is the specific rule beating a general one.</b>
    /// <c>rr:flip.2.2</c> says a card whose new face has a <i>different card
    /// type</i> discards its attached cards, tucked cards, status cards and
    /// tokens — and hero and alter-ego are different card types. Applied here
    /// it would throw away exactly what <c>rr:form-change-form.2</c> says is
    /// kept. The form rule is the specific one and wins.
    /// </para>
    /// </remarks>
    /// <param name="seat">Whose identity flips.</param>
    /// <param name="facts">The printed card data.</param>
    /// <returns>The face that was showing before the change.</returns>
    /// <exception cref="RulesNotImplementedException">
    /// The identity has more than two faces.
    /// </exception>
    public static string Change(Seat seat, ICardFacts facts)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(facts);

        var identity = seat.IdentityCard;
        if (identity.Faces.Count != 2)
        {
            // `rr:flip.1` -- "a foldable, 'three-sided' card is considered to
            // have flipped any time the faceup side of the card changes". The
            // general rule does not settle which face a change arrives at.
            throw new RulesNotImplementedException(
                $"'{seat.Name}' has an identity of {identity.Faces.Count} faces "
                + $"({string.Join(", ", identity.Faces)}), and which one a flip arrives at "
                + "is not implemented");
        }

        return Change(seat, facts, identity.Faces[identity.FaceIndex == 0 ? 1 : 0]);
    }

    /// <summary>Other identity faces, in deterministic printed-face order.</summary>
    /// <remarks>mc12/mc13 permit alter-ego to either hero and hero to either other face.</remarks>
    public static IReadOnlyList<string> Destinations(Seat seat, ICardFacts facts) =>
        seat.IdentityCard.Faces.Where(face => face != seat.IdentityCard.FaceId
            && OfFace(face, facts) is not null).ToArray();

    /// <summary>Change to the explicitly selected face of this physical identity.</summary>
    public static string Change(Seat seat, ICardFacts facts, string destination)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(facts);
        if (!Destinations(seat, facts).Contains(destination, StringComparer.Ordinal))
            throw new ArgumentException("the destination must be another face of this identity", nameof(destination));
        string was = seat.IdentityCard.FaceId;
        seat.IdentityCard.TurnTo(destination);
        return was;
    }

    /// <summary>Change form and schedule the occurrence that follows the flip.</summary>
    /// <remarks>
    /// <c>rr:after</c> makes a response wait until the form change has
    /// concluded. The flip is applied first and the agenda step supplies the
    /// interrupt and response windows, so an ability on the newly showing face
    /// is active when the response window is read.
    /// </remarks>
    public static string ChangeAndSchedule(World world, Seat seat, ICardFacts facts, int round,
        string? destination = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        FormChangePermissions.Require(world, seat.IdentityCard);
        string was = destination is null ? Change(seat, facts) : Change(seat, facts, destination);
        world.Agenda.Then(new PhaseStep(
            new LifecycleOperation(LifecycleKind.FormChanged),
            round,
            0,
            Index: seat.Index,
            Subject: seat.IdentityCard.ObjectId,
            Seat: seat.Index
        ));
        return was;
    }
}
