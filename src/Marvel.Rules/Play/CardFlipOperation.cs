using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>A flip an ability instructs: <c>rr:flip</c>.</summary>
/// <remarks>
/// <para>
/// A flip that changes the forms a player is in is a form change and answers
/// <see cref="Steps.FormChanged"/> (<c>rr:form-change-form.6.2</c>); every flip
/// answers <see cref="Flipped"/>. The flipped card is the subject, so
/// "after you change to this form" and "after this card flips to this side"
/// are read off the side that then shows. Which of the two the step is named
/// is decided when it is scheduled, by <see cref="CardFlip.ChangesForms"/>.
/// </para>
/// <para>
/// It never writes <see cref="Seat.FormChangedInRound"/>:
/// <c>rr:form-change-form.3</c> and <c>.6.2</c> keep a change an ability causes
/// apart from the one voluntary change.
/// </para>
/// </remarks>
/// <param name="Card">The card that flips.</param>
/// <param name="Incarnation">The copy that was told to flip (<c>rr:leaves-play.1</c>).</param>
/// <param name="To">What the flip arrives at.</param>
/// <param name="Trigger">What caused it.</param>
/// <param name="ChangesForms">Whether the flip was a form change when it was scheduled.</param>
/// <param name="Part">Which assignment of the receipt this card is.</param>
/// <param name="Completion">The receipt of the instruction that flips this card.</param>
public sealed record CardFlipOperation(
    int Card, int Incarnation, CardTurn To, string Trigger, bool ChangesForms, int Part, EffectCompletion Completion)
    : FlipOperation(Completion)
{
    /// <summary>A card finished flipping.</summary>
    /// <remarks>
    /// The condition of every flip, a form change by flipping an identity
    /// included (<c>rr:form-change-form.1</c>: a player changes form "by
    /// flipping their identity card"). The spelling is ours.
    /// </remarks>
    public const string Flipped = "WhenCardFlipped";

    /// <inheritdoc/>
    public override string What => ChangesForms ? Steps.FormChanged : Flipped;

    internal override int Assignment => Part;

    /// <summary>Schedules the flip of one card that <see cref="CanFlip"/> holds of.</summary>
    public static void Schedule(World world, Card card, CardTurn to, string trigger, int part, EffectCompletion completion)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        // An occurrence that concerns no player is offered from the first player's seat; that is ours.
        int player = world.Seats.FirstOrDefault(seat => ReferenceEquals(seat.IdentityCard, card))?.Index
            ?? (card.Owner >= 0 ? card.Owner : card.Area.PlayArea.IsPlayers ? card.Area.PlayArea.Player : world.FirstPlayer);
        world.Agenda.Then(new PhaseStep(
            new CardFlipOperation(card.ObjectId, card.Incarnation, to, trigger,
                CardFlip.ChangesForms(world, world.Facts, card, to), part, completion),
            world.Agenda.Current?.Round ?? 0, 0, Index: player, Subject: card.ObjectId, Seat: player));
    }

    /// <summary>Whether a card in play can be flipped this way now.</summary>
    /// <remarks>
    /// <c>rr:ability.1</c>: "Card abilities only interact with cards that are in
    /// play". <c>rr:cannot.1</c>: an identity that cannot change form cannot
    /// be flipped, since flipping it is changing form
    /// (<c>rr:form-change-form.1</c>).
    /// </remarks>
    public static bool CanFlip(World world, Card card, CardTurn to)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(card);
        return DeckTypes.IsInPlay(card.Area.Type) && CardFlip.Changes(card, to)
            && (!world.Seats.Any(seat => ReferenceEquals(seat.IdentityCard, card) && !seat.Eliminated)
                || FormChangePermissions.CanChange(world, card));
    }

    internal override Prompt? Apply(World world, PhaseStep step, List<GameEvent> events)
    {
        var card = world.Cards[Card];
        // rr:leaves-play.1 makes a returning card a new copy. The engine binds
        // pending work to the copy selected at scheduling.
        if (card.Incarnation != Incarnation || !CanFlip(world, card, To)
            || !CardFlip.Turn(world, world.Facts, card, To, Trigger, events))
        {
            Completion.Complete(Part, 0);
            return null;
        }
        Completion.Complete(Part, 1);
        events.Add(CardFlip.Flipped(card, Trigger, CardFlip.Verb));
        return null;
    }
}
