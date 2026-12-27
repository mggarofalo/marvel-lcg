using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Rules.Timing;

/// <summary>
/// Working a window: resolving what is forced, and asking only where there is
/// something to ask.
/// </summary>
/// <remarks>
/// <para>
/// <b>Most windows ask nobody anything.</b> Every occurrence in the game opens
/// two, and on an ordinary board almost none of them has an eligible ability in
/// it. A window that finds nothing closes in silence: an engine that asked "any
/// interrupts?" before every threat token would be asking a question that cannot
/// be answered any way but one.
/// </para>
/// <para>
/// So the three cases are kept apart:
/// </para>
/// <list type="bullet">
///   <item>
///     <description>
///       <b>Nothing eligible for a player</b> — that player is skipped, with no
///       prompt. This is not the same as declining: they were never asked,
///       because there was nothing to ask about.
///     </description>
///   </item>
///   <item>
///     <description>
///       <b>A forced ability</b> — resolved, and the player is <i>told</i> rather
///       than asked. <c>rr:forced.1</c>: forced interrupts and responses "must be
///       resolved when their triggering conditions are met". There is no choice
///       to present, so what reaches the client is an event: this happened.
///     </description>
///   </item>
///   <item>
///     <description>
///       <b>An optional ability</b> — offered, always. An interrupt with one
///       ability in it is still a real choice, because <c>rr:ability.11</c>
///       makes declining the other answer. The prompt is cancellable for exactly
///       that reason.
///     </description>
///   </item>
/// </list>
/// </remarks>
public static class Offering
{
    /// <summary>
    /// Carry a window as far as it goes without a player's answer.
    /// </summary>
    /// <remarks>
    /// Returns the prompt the window is waiting on, or <c>null</c> when it
    /// finished on its own — which is the common case by a wide margin.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="abilities">What the cards are waiting to do.</param>
    /// <param name="occurrence">What is happening.</param>
    /// <param name="kind">Which window.</param>
    /// <param name="events">Where to record what resolved.</param>
    /// <param name="scope">Which cards may contribute abilities.</param>
    /// <param name="priorityResolved">
    /// Rechecked before each ability is considered. Returns true when a
    /// higher-priority rules effect has replaced the occurrence, so no further
    /// abilities in this window may initiate.
    /// </param>
    public static Prompt? Work(
        World world,
        IWindowAbilities abilities,
        Occurrence occurrence,
        WindowKind kind,
        List<GameEvent> events,
        WindowAbilityScope scope = WindowAbilityScope.AllCards,
        Func<bool>? priorityResolved = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(abilities);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(events);

        OpenWindow(world, occurrence, kind);

        // A window is walked until nothing more happens, not once: resolving a
        // forced ability changes the board, and rr:interrupt.5 is about
        // *further* abilities.
        while (true)
        {
            // A forced authored ability can create a status-card replacement.
            // Status cards have priority over the remaining authored tier, so
            // the caller must get a chance to consume that replacement before
            // this loop re-reads and offers another ability.
            if (PriorityResolved(priorityResolved)) return null;

            if (world.Agenda.Executions.Blocks(occurrence)) return null;
            var waiting = WaitingInScope(world, abilities, occurrence, kind, scope);

            var tiers = AbilityWindow.Tiers(waiting, kind, occurrence);

            var forced = Forced(tiers);
            if (forced.Count == 1)
            {
                ResolveForced(world, abilities, occurrence, kind, events, forced[0]);
                if (world.Agenda.Executions.Blocks(occurrence)) return null;
                continue;
            }

            if (forced.Count > 1)
            {
                // rr:forced.5 -- the first player decides the order, regardless
                // of who controls the cards.
                return PromptExecutionBinding.BindWindow(world,
                    Ordering(world, abilities, occurrence, kind, forced));
            }

            if (Ask(world, abilities, occurrence, kind, tiers) is { } prompt)
            {
                return PromptExecutionBinding.BindWindow(world,
                    WindowPromptContext.Describe(world, occurrence, kind, prompt));
            }

            return null;
        }
    }

    private static void OpenWindow(World world, Occurrence occurrence, WindowKind kind)
    {
        if (world.Windows.Current is not { } open
            || !ReferenceEquals(open.Occurrence, occurrence) || open.Kind != kind)
        {
            OccurrenceRoleCapture.Refresh(world, occurrence);
            world.Windows.Open(occurrence, kind);
        }
    }

    private static bool PriorityResolved(Func<bool>? resolve) => resolve is not null && resolve();

    private static IReadOnlyList<PendingAbility> WaitingInScope(
        World world, IWindowAbilities abilities, Occurrence occurrence,
        WindowKind kind, WindowAbilityScope scope)
    {
        var waiting = abilities.Waiting(world, occurrence, kind);
        if (scope != WindowAbilityScope.EncounterCardsOnly) return waiting;
        return [.. waiting.Where(ability => ability.Card >= 0
            && ability.Card < world.Cards.Count
            && world.Cards[ability.Card].Owner == World.Scenario)];
    }

    private static void ResolveForced(
        World world, IWindowAbilities abilities, Occurrence occurrence,
        WindowKind kind, List<GameEvent> events, PendingAbility ability)
    {
        ActivityBatches.Append(events, abilities.ResolveWindow(world, occurrence, ability,
            new Decision(ability.Card, [], []), () => occurrence.Trigger(kind, ability)).Events);
    }

    /// <summary>
    /// The abilities in this window one seat may take.
    /// </summary>
    /// <remarks>
    /// <c>rr:interrupt.1</c> and <c>rr:response.1</c>: "Players can only trigger
    /// interrupt / response abilities on cards they control or on encounter
    /// cards." An ability with no controller is on an encounter card, and
    /// <c>rr:ability.8</c> lets any player use it.
    /// </remarks>
    /// <param name="world">The board.</param>
    /// <param name="occurrence">What is happening.</param>
    /// <param name="tiers">The window's tiers.</param>
    /// <param name="seat">Whose opportunity it is.</param>
    public static IReadOnlyList<PendingAbility> Eligible(
        World world, Occurrence occurrence, IReadOnlyList<AbilityTier> tiers, int seat)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        ArgumentNullException.ThrowIfNull(tiers);

        // `rr:peril`, first clause: "while a player is resolving this card,
        // that player cannot consult other players, and **other players cannot
        // trigger abilities**." Not "cannot trigger abilities on this card" --
        // *any* ability. A peril card is resolved alone, including the
        // occurrences nested in its resolution (Peril.Resolver).
        if (seat != occurrence.Player && occurrence.Player >= 0 && Perilous(world, occurrence)
            || Timing.Peril.Resolver(world) is { } resolver && seat != resolver)
        {
            return [];
        }

        return
        [
            .. tiers
                .SelectMany(tier => AbilityWindow.Split(tier).Optional)
                .Where(ability => ability.Player == seat || ability.Player < 0)

                // `rr:peril`, second clause: "while this card is in a player's
                // play area, other players cannot trigger abilities **on this
                // card**." A narrower rule than the first and a longer-lived
                // one: the first lasts while the card resolves, this one for as
                // long as the card sits there.
                .Where(ability => !SomebodyElsesPeril(world, ability.Card, seat)),
        ];
    }

    /// <summary>Whether the card being resolved has the peril keyword.</summary>
    private static bool Perilous(World world, Occurrence occurrence) =>
        occurrence.Subject >= 0
        && occurrence.Subject < world.Cards.Count
        && Peril(world, world.Cards[occurrence.Subject]);

    /// <summary>Whether this ability is on a peril card in another player's area.</summary>
    private static bool SomebodyElsesPeril(World world, int card, int seat)
    {
        if (card < 0 || card >= world.Cards.Count)
        {
            return false;
        }

        var area = world.Cards[card].Area;
        return area.PlayArea.IsPlayers
            && area.PlayArea.Player != seat
            && Peril(world, world.Cards[card]);
    }

    private static bool Peril(World world, Card card) => Timing.Peril.Has(world, card);

    internal static IReadOnlyList<PendingAbility> CurrentlyAvailable(
        World world, IWindowAbilities abilities, Window window, int player)
    {
        world.Agenda.Executions.RequireWindowComplete(window.Occurrence);
        var tiers = AbilityWindow.Tiers(abilities.Waiting(world, window.Occurrence, window.Kind),
            window.Kind, window.Occurrence);
        var forced = Forced(tiers);
        return forced.Count > 0 ? forced : Eligible(world, window.Occurrence, tiers, player)
            .Where(ability => OfferedInStage(ability, window, tiers)).ToArray();
    }

    private static IReadOnlyList<PendingAbility> Forced(IReadOnlyList<AbilityTier> tiers)
    {
        // Only the earliest tier that has anything forced in it: rr:forced.4
        // orders the tiers, and a later tier does not initiate while an earlier
        // one still has something waiting.
        foreach (var tier in tiers)
        {
            var mandatory = AbilityWindow.Split(tier).Mandatory;
            if (mandatory.Count > 0)
            {
                return mandatory;
            }
        }

        return [];
    }

    private static Prompt? Ask(
        World world,
        IWindowAbilities abilities,
        Occurrence occurrence,
        WindowKind kind,
        IReadOnlyList<AbilityTier> tiers)
    {
        // Every player in turn, starting wherever the window's opportunity
        // currently sits. A seat with nothing eligible is skipped rather than
        // asked -- being asked a question with one possible answer is not being
        // given a choice.
        for (int asked = 0; asked < world.Players; asked++)
        {
            if (world.Windows.Current is not { } window)
            {
                return null;
            }

            var eligible = Eligible(world, occurrence, tiers, window.Asking)
                .Where(ability => OfferedInStage(ability, window, tiers)).ToArray();
            if (eligible.Length > 0)
            {
                return new Prompt(
                    Player: window.Asking,
                    Asking: Question.Opportunity,
                    When: eligible.Min(ability => AbilityTypes.PriorityOf(ability.Type)),
                    Trigger: occurrence.Conditions[0],
                    Label: Label(kind, occurrence),

                    // rr:ability.11 -- declining is the other answer, which is
                    // what makes an offer of one ability a real choice.
                    Cancellable: true,
                    Affordances: [.. eligible.Select(ability => abilities.Describe(world, ability))])
                {
                    ContextCardIds = occurrence.Subject >= 0 ? [occurrence.Subject] : [],
                };
            }

            if (world.Windows.Pass(WouldStage(window, tiers)))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Whether the window is still offering optional "would" interrupts first.</summary>
    /// <remarks>
    /// rr:would: a "would" interrupt has "a higher timing priority" than an
    /// interrupt to the same condition without it. Forced abilities already
    /// resolve by tier; this keeps the optional ones in the same order.
    /// </remarks>
    internal static bool WouldStage(Window window, IReadOnlyList<AbilityTier> tiers) =>
        !window.PastWould && tiers.Any(tier => AbilityWindow.Split(tier).Optional.Any(ability => ability.Would));

    /// <summary>Whether the decline of this window ends its "would" stage.</summary>
    internal static bool WouldStage(World world, IWindowAbilities abilities, Window window) =>
        WouldStage(window, AbilityWindow.Tiers(abilities.Waiting(world, window.Occurrence, window.Kind),
            window.Kind, window.Occurrence));

    private static bool OfferedInStage(PendingAbility ability, Window window, IReadOnlyList<AbilityTier> tiers) =>
        WouldStage(window, tiers) ? ability.Would : !(window.PastWould && ability.Would);

    private static Prompt Ordering(
        World world,
        IWindowAbilities abilities,
        Occurrence occurrence,
        WindowKind kind,
        IReadOnlyList<PendingAbility> forced) =>
        new(
            Player: world.FirstPlayer,
            Asking: Question.Order,
            When: AbilityTypes.PriorityOf(forced[0].Type),
            Trigger: occurrence.Conditions[0],
            Label: $"{Label(kind, occurrence)}: in what order?",

            // rr:forced.1 -- they must all resolve. The choice is the order and
            // nothing else, so declining is not an answer.
            Cancellable: false,
            Affordances: [.. forced.Select(ability => abilities.Describe(world, ability))]);

    private static string Label(WindowKind kind, Occurrence occurrence) =>
        $"{kind} to {string.Join(" and ", occurrence.Conditions)}";
}
