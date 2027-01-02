using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>
/// Defeating a character or a scheme — <c>rr:defeat</c>.
/// </summary>
/// <remarks>
/// <para>
/// "If a character has zero or fewer remaining hit points, or if a side scheme
/// has no threat on it, it is defeated." Then <c>rr:defeat.1</c> and
/// <c>.2</c> split what happens next by card type: an ally, minion or side
/// scheme is <b>discarded</b>; an identity or stage of the villain is
/// <b>removed from the game</b>.
/// </para>
/// <para>
/// <b>A defeat is not an occurrence of its own.</b>
/// <c>rr:triggering-condition.2</c> uses this very case as its example — "a
/// single attack causing a character to both take damage and be defeated" is
/// handled "with a single interrupt window and a single response window" — so
/// the defeat joins the occurrence that caused it rather than getting windows
/// of its own. <see cref="Record"/> is where that happens, and it is why a
/// card can answer "after an ally is defeated" at all.
/// </para>
/// <para>
/// <b>The interrupt tier is not in that window.</b> <c>rr:damage</c> numbers
/// nine steps and puts "abilities that trigger <i>when [character] is
/// defeated…</i>" at <c>.step.7</c> — after <c>.step.5</c> places the damage,
/// before <c>.step.8</c> discards the card. So it is reached from inside the
/// damage rather than from the window, which closed before <c>.step.1</c>.
/// <c>ICardDamageAbilities.WhenCardDefeated</c> is that step, and it holds a card's
/// own "When Defeated" and another card's forced interrupt on the same defeat
/// alike, because the parenthesis in <c>.step.7</c> says they are one moment.
/// </para>
/// <para>
/// The earlier "would be defeated" interrupt is <c>rr:damage.step.6</c> and
/// resolves in <c>DamagePlacement.Resolve</c> before this class is called. If it changes
/// the imminent defeat, <c>rr:would.1</c> means this class is not reached.
/// </para>
/// </remarks>
public static class Defeat
{
    /// <summary>Moves a defeated card with Victory to the victory display.</summary>
    public static bool ToVictoryDisplay(
        World world, ICardFacts facts, Card card, string trigger, List<GameEvent> events) =>
        VictoryDisplay.ToVictoryDisplay(world, facts, card, trigger, events);

    /// <summary>The victory points currently in the victory display.</summary>
    public static long VictoryPoints(World world, ICardFacts facts) =>
        VictoryDisplay.VictoryPoints(world, facts);

    /// <summary>
    /// Defeats a character that has run out of hit points.
    /// </summary>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="character">Who was defeated.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record what happened.</param>
    /// <param name="how">
    /// What kind of thing did it, in the event stream's verb — an attack,
    /// consequential damage, and so on. Cards ask: Gene Pool answers "after an
    /// ally is defeated <b>by anything other than consequential damage</b>".
    /// </param>
    /// <param name="by">The seat whose character did it, or <c>-1</c>.</param>
    /// <param name="recordOn">
    /// The occurrence the defeat joins when an internal plan is applying it.
    /// Null uses the current agenda occurrence.
    /// </param>
    /// <returns>Whether defeat finalized or is waiting for owned interrupt work.</returns>
    public static Damage.Outcome Character(
        World world, ICardFacts facts, Card character, string trigger, List<GameEvent> events,
        string how = "", int by = -1, Timing.Occurrence? recordOn = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(events);

        var defeated = Record(world, character, by, how, recordOn);
        var owner = world.Agenda.Current;
        var containing = world.Agenda.Occurrence;

        // `rr:damage.step.7` -- "abilities that trigger *when [character] is
        // defeated…* *(including **When Defeated** abilities)*". The card's own
        // and every other card's forced interrupt on the same defeat, in the
        // one place the rule puts them: after `.step.5` has placed the damage
        // and before `.step.8` discards the card.
        //
        // `rr:when-defeated-abilities.2.1` says the same thing from the card's
        // side -- "a defeated card leaves play **after** its When Defeated
        // ability is resolved, if any" -- so this runs while the card is still
        // where it was, which is what lets an ability read its own tokens and
        // what is attached to it.
        //
        // Step seven owns its interrupt batch. Finalization waits for every
        // selected ability and nested procedure before the card leaves play.
        var result = world.DamageAbilities.ExecuteDefeat(world, character, defeated, trigger);
        ActivityBatches.Append(events, result.Events);
        if (!result.IsComplete)
        {
            DefeatScheduling.Finalize(world, owner, containing, character,
                new DefeatCompletionOperation(DefeatCompletionKind.FinalizeCharacterDefeat, trigger, character.Incarnation), result.Invocation);
            return Damage.Outcome.Suspended;
        }

        return FinalizeCharacter(world, facts, character, trigger, events)
            ? Damage.Outcome.Suspended : Damage.Outcome.Defeated;
    }

    /// <summary>Damage step 8: move or eliminate a defeated card.</summary>
    /// <remarks>
    /// This remains a separate operation because a step-7 ability may insert
    /// an occurrence that can ask a player a question. In that case
    /// <see cref="Character"/> or <see cref="Scheme(World, ICardFacts, ThreatRemovalRequest, List{GameEvent})"/> schedules this as a
    /// plan after the nested work. With no suspension it is called inline, so
    /// ordinary defeat retains its existing synchronous result.
    /// </remarks>
    /// <returns>True when mandatory defeat consequences suspended the causing operation.</returns>
    public static bool FinalizeCharacter(
        World world, ICardFacts facts, Card card, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(events);

        var kind = EffectiveCards.Kind(card, facts);
        if (CardKinds.IsVillain(kind))
        {
            if (KangFirstSplit.IsFirstStage(card))
            {
                world.Agenda.KangSplit.FinalizeDefeat(world, card, trigger, events);
                return false;
            }
            if (KangPhaseTransitions.IsSecondStage(card))
            {
                world.Agenda.KangTransitions.FinalizeDefeat(world, card, trigger, events);
                return false;
            }
            if (world.EncounterTopology is not null)
                return EncounterVillainDefeat.Apply(world, card, trigger, events);
            VictoryDisplay.VillainStage(world, facts, card, trigger, events);
            return false;
        }

        switch (kind)
        {
            case CardKind.Ally:
            case CardKind.Minion:
                // `rr:defeat.1` -- discarded, to its owner's pile, which for a
                // minion is the encounter discard. Unless it is worth points.
                return VictoryDisplay.MoveDefeatedCard(world, facts, card, trigger, events);

            case CardKind.Hero:
            case CardKind.AlterEgo:
                // `rr:hit-points.2.1` -- "if a player's hit point dial is
                // reduced to zero, that player is defeated and eliminated from
                // the game." What that costs is `rr:player-elimination`.
                Elimination.Eliminate(world, facts, card.Owner, trigger, events);
                return false;

            default:
                throw new RulesNotImplementedException(
                    $"a {kind} was defeated, and rr:defeat does not "
                    + "say what happens to one");
        }
    }

    /// <summary>
    /// A side scheme with no threat left on it — <c>rr:defeat</c>,
    /// <c>rr:side-scheme.2</c>.
    /// </summary>
    /// <remarks>
    /// "If a character has zero or fewer remaining hit points, <b>or if a side
    /// scheme has no threat on it</b>, it is defeated", and <c>rr:defeat.1</c>
    /// discards it. The same two destinations as a character: the victory
    /// display if it is worth points, and the discard pile otherwise.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="facts">The printed card data.</param>
    /// <param name="scheme">The side scheme.</param>
    /// <param name="trigger">What caused it, for the event stream.</param>
    /// <param name="events">Where to record what happened.</param>
    /// <param name="by">The seat whose character did it, or -1.</param>
    /// <param name="recordOn">The cause of this defeat, or the current occurrence.</param>
    public static Damage.Outcome Scheme(
        World world, ICardFacts facts, Card scheme, string trigger, List<GameEvent> events,
        int by = -1, Timing.Occurrence? recordOn = null) =>
        Scheme(world, facts, new ThreatRemovalRequest(scheme, 0, trigger, BasicPowers.ThwartVerb, by)
            { RecordDefeatOn = recordOn }, events);

    /// <summary>Defeats a scheme retaining both identity credit and the responsible player.</summary>
    public static Damage.Outcome Scheme(
        World world, ICardFacts facts, ThreatRemovalRequest request, List<GameEvent> events)
    {
        var scheme = request.Scheme;
        string trigger = request.Trigger;
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(events);

        ArgumentNullException.ThrowIfNull(facts);

        // ruling:25a8a46bc9925963: "If a side scheme cannot leave play, then it cannot be defeated."
        if (!SideSchemeDeparture.Allowed(world, scheme)) return Damage.Outcome.NotDefeated;
        var defeated = Record(world, scheme, request.By, BasicPowers.ThwartVerb, request.RecordDefeatOn, request.ResponsiblePlayer);
        var owner = world.Agenda.Current;
        var containing = world.Agenda.Occurrence;

        // `rr:when-defeated-abilities.2` lists a side scheme among the cards
        // this happens to, and `.2.1` puts it before the card goes.
        var result = world.DamageAbilities.ExecuteDefeat(world, scheme, defeated, trigger);
        ActivityBatches.Append(events, result.Events);
        if (!result.IsComplete)
        {
            DefeatScheduling.Finalize(world, owner, containing, scheme,
                new DefeatCompletionOperation(DefeatCompletionKind.FinalizeSchemeDefeat, trigger, scheme.Incarnation), result.Invocation);
            return Damage.Outcome.Suspended;
        }

        return FinalizeScheme(world, facts, scheme, trigger, events)
            ? Damage.Outcome.Suspended : Damage.Outcome.Defeated;
    }

    /// <summary>Move a defeated side scheme after its step-7 abilities resolve.</summary>
    /// <returns>True when the scheme's discard waits behind its would-be-discarded window.</returns>
    public static bool FinalizeScheme(
        World world, ICardFacts facts, Card scheme, string trigger, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(events);

        return VictoryDisplay.MoveDefeatedCard(world, facts, scheme, trigger, events);
    }

    /// <summary>
    /// Hangs the defeat on the occurrence that caused it —
    /// <c>rr:triggering-condition.2</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "If a single game occurrence creates multiple triggering conditions
    /// <i>(such as a single attack causing a character to both take damage and
    /// be defeated)</i>, those triggering conditions are handled with a single
    /// interrupt window and a single response window." The parenthesis is this
    /// method's whole job: the defeat is a second condition of the occurrence
    /// that caused it, and joining it there is what opens a window for a card
    /// answering "after an ally is defeated" — while <b>not</b> opening a
    /// second one that would let an ability fire twice against one moment.
    /// </para>
    /// <para>
    /// <b>A defeat outside any occurrence is refused.</b> Not defensiveness:
    /// every way a card can be defeated is something happening in the game, and
    /// something happening in the game is a step on the agenda. If this throws,
    /// the missing piece is the <i>cause</i> — some way of doing damage or
    /// removing threat that this engine still performs as a call rather than as
    /// a step, and whose own windows are therefore missing too. Silence here
    /// would hide that, and hide it precisely in the cards that were written to
    /// notice.
    /// </para>
    /// </remarks>
    internal static Defeated Record(
        World world, Card card, int by, string how,
        Timing.Occurrence? recordOn = null, int? responsiblePlayer = null)
    {
        var defeated = new Defeated(card.ObjectId, by, how)
        {
            ResponsiblePlayer = responsiblePlayer ?? by,
            Kind = EffectiveCards.Kind(card, world.Facts),
            Title = EffectiveCards.Title(card, world.Facts),
            Incarnation = card.Incarnation,
            Controller = card.Area.PlayArea.IsPlayers ? card.Area.PlayArea.Player : -1,
            ProfileId = card.InstanceState.Profile?.Id,
            WasFaceDown = !card.FaceUp,
        };

        if (recordOn is null && world.Agenda.Occurrence is not { })
        {
            throw new RulesNotImplementedException(
                $"card {card.ObjectId} was defeated by '{how}' and nothing is happening on the "
                + "agenda for rr:triggering-condition.2 to join the defeat to, so no window "
                + "opens around it. Whatever caused the defeat is a call in this engine and "
                + "the rules make it an occurrence");
        }

        var happening = recordOn ?? world.Agenda.Occurrence!;
        happening.Also(defeated, deferResponse: world.Attack?.Defeats.Record(happening, defeated) == true);
        return defeated;
    }

}
