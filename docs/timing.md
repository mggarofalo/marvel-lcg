# Timing

The order everything in the game happens in, and where the engine stops to ask.

## Scheduled operations

The engine chooses a closed family of typed `AgendaOperation` records for pending
work. Each operation owns the data its procedure needs: an attack carries its
attack context, a threat placement carries its placement, and a defeat window
carries its cause and pending abilities. The operation determines its timing
condition and procedure. Callers cannot retag an operation by assigning a string
or attach another procedure's payload.

`PhaseStep` holds scheduling coordinates, subject, seat and occurrence identity
around that operation. Each enqueued frame has a game-local scheduler identity
that survives payload updates; nested frames sharing an occurrence advance
independently. `Require<T>` checks the procedure's expected operation
type. The compiler rejects unknown operations and mismatched payloads; architecture
probes compile these invalid programs and require them to fail.

Card interpreter continuations are opaque to the Rules scheduler. Their typed
state belongs to the compiled card execution and the current world. A shared
compiled program can serve several worlds; it does not own their pending choices.

## The spine

`rr:ability` opens with a list, and that list is the whole ordering the engine is
expressed in. Every occurrence — placing threat, dealing damage, playing a card,
revealing an encounter card, a scheme completing — is surrounded by it.

| | `TimingPriority` | |
|---|---|---|
| 1 | `Continuous` | constant abilities, delayed effects, lasting effects |
| 2a | `StatusForcedInterrupt` | status card "**Forced Interrupt**" abilities |
| 2b | `ForcedInterrupt` | "**Forced Interrupt**" abilities |
| 2c | `Interrupt` | "**Interrupt**" abilities |
| 3 | `Occurrence` | "**Boost**" and "**When Revealed**" — the occurrence itself |
| 4a | `ForcedResponse` | "**Forced Response**" abilities |
| 4b | `Response` | "**Response**" abilities |
| 5 | `ConsequentialDamage` | consequential damage |

The Rules Reference numbers five items and sub-numbers two of them. The eight
members are that structure flattened, because the sub-items are strict
priorities rather than groupings: a status card's forced interrupt beats an
ordinary one, and a forced response beats an ordinary one.

A ninth member, `Untimed`, is for ability types with a bold trigger and no place
on this list — `Action`, `Forced Action`, `Resource`, `Setup`, `Special`. An
action is taken during a player's turn, a resource ability while a cost is being
paid, a setup ability during setup. Giving them a tier would put them in windows
they do not belong in.

## Two ordering traps

Both produce a board that looks plausible when placed in the wrong tier, so the
distinction is explicit in the model.

**"When Defeated" and "When Completed" are forced interrupts.**
`rr:when-defeated-abilities.1` and `rr:when-completed-abilities.1` define each as
exactly `Forced Interrupt: When this card is defeated…` / `…this scheme is
completed…`. That is tier 2b, and it is what makes
`rr:when-defeated-abilities.2.1` work — the card leaves play *after* its ability
resolves. Grouping them with Boost and When Revealed at tier 3 instead is one
tier too late: a villain's dying ability would resolve after it had already left
play.

**A status card's forced interrupt is its own tier.** `rr:ability.step.2.a`, and
it is what makes Stun, Confuse and Tough beat whatever else wants the same
window. Collapsing 2a into 2b lets an ordinary forced interrupt resolve first and
cancel the attack the status card was there to change.

## An occurrence, not a moment

`Occurrence` is an object because two rules are about an occurrence's *identity*
and cannot be written without one.

`rr:triggering-condition.1` — each interrupt and response may be triggered once
per occurrence of its triggering condition. The key includes the card in play,
the ability, and its triggering instance. Separate defeats retain their own
card, cause, and responsible-player facts through admission and suspended
choices; predicates must all match the same defeat. Two printed copies also
remain distinct under `rr:triggering-condition.1.1`.

`rr:triggering-condition.2` — a single game occurrence that creates several
triggering conditions, such as one attack that both damages a character and
defeats it, gets **a single interrupt window and a single response window**. An
engine opening a window per condition would duplicate that timing opportunity.
One shared window does not collapse separate triggering instances: an ability
can respond separately to two defeats when its text and costs permit it.

## A tier is a decision, not a sort

`AbilityWindow.Tiers` returns groups rather than a sorted list, and that is the
point. `rr:forced.5` gives the first player the order of simultaneous forced
abilities *regardless of who controls the cards*, and
`rr:simultaneous-resolution` says the same of any two effects sharing a bold
trigger. A tier holding more than one ability is a question for a player.
Returning a sorted list would answer it by object id, which is not a rule.

`rr:forced.6` is the other half: each forced ability resolves as completely as
possible before the next one from the same condition may initiate. A tier is
walked one ability at a time with the board re-read between them, never gathered
up and applied together.

## Continuous effects

Tier 1 holds three kinds, and the rulebook puts them together three separate
times — `rr:ability.step.1` lists them, `rr:delayed-effect.1.1` gives delayed
effects "the same timing priority as constant effects", and
`rr:lasting-effects.2` says a lasting effect "is treated as if it was a constant
ability and has the same timing priority".

They are one registered list, walked whenever the game state changes.
`rr:modifiers` describes exactly that: *"The game constantly checks and (if
necessary) updates the count of any variable quantity that is being modified."*
`rr:lasting-effects.3` says the same of lasting effects — they "update whenever
the game state updates". So the loop is the rule, and `ContinuousEffects.Active`
is meant to be cheap and called often rather than cached onto the board.

A read that changes nothing — the state digest, a turn prompt, the abilities
waiting in a window, a health capture — opens a stable read. The engine chooses
to settle the constant abilities once inside it and to reuse that list while
every card's area and the effect bookkeeping are unchanged, so a preflight that
projects a departure inside the read settles afresh. Nothing is remembered once
the read ends, and nothing about the reuse is visible in a digest or a prompt.

Where the three kinds differ is only in **how an entry leaves**, and that is
stated by the effect itself.

A constant prohibition is read live from that list at the moment it matters,
never copied into an offer. Depowered's `hero_specific_play_prohibited` and
Corrupted Timestream's `obligation_alter_ego_action_prohibited` are checked when
a play or action is offered and again when it is answered or executed, so a
prohibition that arrives or leaves between the two is honoured (`rr:cannot`).

## A duration is a condition, not a timing point

`rr:lasting-effects` describes a duration as what the card says — *"for a
specified duration (such as 'until the end of the phase' or 'until the end of
this attack')"*. Timing points are its examples, not its definition, and
`rr:delayed-effect.1` names both shapes in one sentence: a delayed effect
resolves after its *"specified timing point **or future condition** occurs or
becomes true"*.

So `Duration` carries four nullable bounds:

| | Means | Cited |
|---|---|---|
| `Until` | a timing point — "until the end of the round" | `rr:lasting-effects.5` |
| `OnCondition` | a future condition — "the next time an enemy attacks you" | `rr:delayed-effect.1` |
| `Uses` | how many applications remain — "the next card you play" | |
| `Activity` | the one attack, thwart or activation it was begun in — "for this attack" | `rr:lasting-effects.5` |

**An effect ends at whichever comes first.** "Reduce the cost of the next ally
you play this phase by 1" carries a timing point *and* a use count: play the ally
and it is spent, play nothing and the phase ending takes it. Modelling only one
bound leaves a discount available next round, or spends one that was never used.
That is why these are bounds on one record rather than kinds of effect.

`Activity` names one activity, not a kind of timing point. A player's attack
or thwart is identified by the agenda frame of its operation and an enemy's
activation by its activation id; the ids are an engine choice. An effect bound
to an activity ends when that activity does (`Activities.End`): its normal end,
an abort (`rr:consequential-damage.2`), or a replaced or cancelled activation
(`rr:activation.6`). Activities nest, and the end of one leaves what was begun
for the activity around it. Beside `Until` or `OnCondition`, `Activity` narrows
them: the timing point or condition counts only when it occurs in that
activity.

`Uses` is also the count on a condition — "the next 2 times X happens" is
`OnCondition` with `Uses` of 2.

`Duration.WhileInPlay` is all four absent. A constant ability states no duration
of its own; that its card must stay in play is the general rule from
`rr:ability`, not something the card says.

| Kind | How it ends |
|---|---|
| constant ability | its card leaves play — **derived** |
| lasting effect | `Expire` at its timing point, or `Use` spends its last application |
| delayed effect | `Occur` when its condition happens, or its registration is disposed |

A constant ability is derived rather than deregistered because the rules make it
derivable: `rr:ability` says it "becomes active as soon as its card enters play
and remains active while the card is in play", so being in force is a function of
the board. A forgotten deregistration would be a ghost — an ally's +1 ATK still
counting from the discard pile, on a board that looks entirely normal.

A lasting effect cannot be derived that way and needs the explicit handle. The
event that created it is in the discard pile and the board no longer records that
it was ever played. `rr:lasting-effects.1`.

`rr:lasting-effects.4` is why `Active` takes the world every time instead of
resolving the affected cards at registration: *"If a card enters play after the
creation of a lasting effect, it is still affected by that lasting effect."* An
entry names a condition, and the condition is re-read.

### An entry is data

A lasting effect outlives the card that made it and has to survive a save, so an
entry has to be something that can be written down. Anything holding a delegate
could not be. What an entry *does* is decided by reading its `Kind` and `Amount`,
which is the price of a game that can be put down and picked up. A numeric
lasting modifier can also carry an immutable `ContinuousAmount`. Its captured
player stays bound to the original resolution while current controlled upgrades,
engaged minions with an effective trait, or counters on the current main scheme
are read whenever the stat is evaluated. The card interpreter lowers these
supported relations explicitly and raises for unsupported live numeric forms.
Resolution receipts remain fixed values. Registered effects retain their identity
and source snapshot during these reads; querying does not rewrite the effect.


## Ending a phase

The rules state this twice in the same shape, so `PhaseEnd` implements it once.

| | |
|---|---|
| `rr:villain-phase.step.6` | *End of Villain Phase and Round.* (a) effects bound to the phase or the round end; (b) resolve "when/after the phase ends" and "when/after the round ends" effects |
| `rr:end-of-player-phase.step.4`, `.step.5` | the same two steps for the player phase |

**Ending a phase is an occurrence, so it has an interrupt window before it.**
That is not read into the rules — `rr:temporary.1` states it outright, that the
temporary keyword *"is equivalent to the following triggered ability: **Forced
Interrupt:** When the round ends, discard this card from play"*. A forced
interrupt resolves before its triggering condition (`rr:interrupt.3`), so a
temporary card is discarded **before** step 6a expires anything. The full order:

```
interrupt window   →   6a expire   →   delayed effects come due   →   response window
```

Delayed effects sit in the middle because `rr:delayed-effect.1` puts them
"before responses to that point or condition may be used".

The villain phase's ending is **one occurrence carrying two conditions**, the
phase ending and the round ending. `rr:triggering-condition.2` is why that is one
interrupt window and one response window rather than two of each — an ability
answering "when the round ends" gets a single turn even though both conditions
became true at once.

The player phase ends effects bound to `EndOfPlayerPhase` and **not** those bound
to `EndOfRound`, which outlive it. Expiring both would end a lasting effect half
a round early on a board that looks entirely normal.

## The window stack

Where the game is, when it is part-way through resolving something, is a value
on `World` — `World.Windows`, a stack of open windows.

A stack because windows nest: an interrupt that plays a card is itself an
occurrence with windows of its own, and the outer window is still open
underneath. `rr:initiating-abilities.3` is why the inner sequence outlives its
source — it "does not stop from completing if that card leaves play during this
sequence".

Data, and on the board, because the alternative is to suspend the engine
mid-call and resume it. A suspended iterator or blocked thread cannot be
reconstructed by replaying the decision ledger, diffed against agenda state,
or used to tell a client that the game is two windows deep.

### Offering a window round the table

Three rules, and together they are the whole loop:

- `rr:first-player.4` and `.5` — "the first player has the first opportunity to
  use an interrupt / a response at each appropriate game moment". Not the active
  player, and not whoever the occurrence is happening to.
- `rr:in-player-order` and `.2` — then clockwise, and "next player" always means
  the next clockwise player.
- `rr:interrupt.5` and `rr:response.4` — the window closes once **all** players
  decline any **further** abilities.

Two consequences worth stating, because both are easy to get wrong and neither
shows up in a one-player game:

**A window is not one pass round the table.** `rr:in-player-order.1`: "If a
sequence performed in player order does not conclude after each player has
performed their part of the sequence once, the sequence of opportunities
continues in a clockwise manner until it is complete." A window that closed
after one lap would silently refuse the second interrupt of a player who had
two.

**Using an ability gives everyone another opportunity.** The word doing the work
is "(further)" — a player who passed on an untouched board may have something to
say now that it has changed. So the count of consecutive declines resets, while
the opportunity itself carries on clockwise rather than restarting at the first
player.

`Close` exists for `rr:interrupt.4`: an interrupt that cancels or replaces the
imminent triggering condition ends the window, because there is nothing left to
interrupt.

## What a player is asked

`Question` has one member per kind of question the Rules Reference describes,
and it is **not** a timing. When a question is asked is `TimingPriority`, which
a prompt carries separately. An interrupt and a response are the same question
in two tiers, not two questions.

| | Cited |
|---|---|
| `TurnOption` | `rr:player-turn` |
| `Opportunity` | `rr:first-player.4`, `.5` |
| `Element` | `rr:choose-game-element` |
| `Option` | `rr:choose-option` |
| `Order` | `rr:first-player.3`, `rr:forced.5`, `rr:simultaneous-resolution`, `rr:each-player.1`, `rr:activation.8.1` |
| `Payment` | `rr:initiating-abilities.step.5`, `rr:resource-ability.1` |
| `Discard` | `rr:end-of-player-phase.step.1` |
| `Defender` | `rr:attack-enemy-activation.step.2` |

The question kind and timing priority remain separate because they answer
different things: what decision is being made and when it is being made.

## Working a window

`rr:ability` puts an interrupt window before every occurrence and a response
window after it, so that is the shape of everything the engine does — placing
threat, dealing damage, revealing a card, ending a phase. `Sequence.Work` writes
it once, because a step that forgot its windows would look exactly like a step
that had none to open.

**Almost every one of those windows asks nobody anything**, and that is what
makes wrapping every occurrence cheap enough to be the default. `Offering` keeps
three cases apart:

| | |
|---|---|
| **nothing eligible for a player** | skipped, no prompt — they were never asked, because there was nothing to ask about |
| **a forced ability** | resolved, and the player is *told*: what reaches the client is an event, not a question |
| **an optional ability** | offered, always |

The third is worth being precise about. An interrupt window holding exactly one
ability is still a real choice, because `rr:ability.11` makes declining the other
answer — so the prompt is cancellable. That is a different thing from a question
with one possible answer, which should never be asked at all.

Two forced abilities at one moment are the exception that *is* a question, and a
different one: `rr:forced.5` gives the first player the order, so the prompt is a
`Question.Order` and it is **not** cancellable — they all resolve either way.

Between two forced abilities the board is re-read, never applied from a stale
list: `rr:forced.6`, "each forced ability must resolve as completely as possible
before the next forced ability being triggered by the same triggering condition
may initiate."

## A phase is a list, not a call

`rr:ability` puts a window before and after every occurrence, and any of those
windows may hold an ability somebody has to be asked about. A phase that is a
method call has nowhere to stop, so a phase is not a method call.

`World.Agenda` is what the game still has to do: a list of steps, each part-way
through three parts — `Interrupts`, `Apply`, `Responses`. `Sequence.Work` walks
it until something needs an answer and returns; the next answer picks it up
exactly where it was. Nothing is on a call stack, so deterministic decision
replay reconstructs the same agenda when a session save is restored.

It also makes `rr:villain-phase`'s six steps **visible** rather than leaving the
order implicit in nested calls:

```
PlaceThreat            rr:villain-phase.step.1
EnemiesActivate        rr:villain-phase.step.2   (a heading)
  Attack | Scheme × players     rr:activation.1
    ... the attack's own six    rr:attack-enemy-activation
DealEncounterCards     rr:villain-phase.step.3
  RevealEncounterCard × dealt   rr:villain-phase.step.4
PassFirstPlayerToken   rr:villain-phase.step.5
EndVillainPhase        rr:villain-phase.step.6
```

Steps 2, 3 and the attack **schedule** what happens under them rather than doing
it, so the per-player activations, the per-card reveals and the attack's own six
steps are occurrences with windows of their own. A heading is not an occurrence
and opens no windows.

An attack occurrence carries explicit `Actor` and `Target` roles beside its
`Player` and conditions. `rr:attack-enemy-activation.1.4` turns "when the
villain attacks **you**" into a question about the attacked player, while
`rr:star-icon.2` makes Charge ask which enemy is the actor. A response such as
Shocker asks whether it was the target. Without distinct roles a window can say
that an attack happened but not who acted on whom.

The occurrence is made **once, when its window begins**, and not on every read.
Most steps can create it when scheduled; an attack step waits until it begins
because declaring a defender may change its target first. The occurrence then
snapshots the actor and target: their kind, owner and controller. Those three
stay as first captured, so a change of control or form in the middle of an
attack does not rewrite who attacked whom. `rr:triggering-condition.1` lets
each ability trigger once per occurrence, and the occurrence is what remembers
which have; a fresh one per read would forget across the answer that suspended
the step.

As each of its windows opens, the occurrence also captures what its subject,
actor and target look like: face, title and traits
(`OccurrenceRoleCapture`). A trigger that filters a participant reads these
facts and never the board. `rr:interrupt.3` resolves an interrupt "before that
triggering condition resolves" and `rr:after` makes a response answer "a game
occurrence that just concluded", so an ally that enters play, and gains a
trait a constant ability grants only in play, has that trait for the response
window and not for the interrupt window. A participant that has left play
keeps its last capture: `rr:leaves-play.1` makes the card in the discard pile
"a new copy of the card", and the copy is not the participant. Facts do not
change while a window is open. The capture points, and which facts stay as
first captured, are engine choices. A trigger role that names one card
(`this`, `attachedTo`, `you`, `theVillain`) is resolved when the window asks,
as that binding is wherever else it is written. The exception is ours: when
the active counter moves, every occurrence under way, and the enemy attack
under way, records the villain that held it, and `theVillain` in a role means
that villain for them (`OccurrenceRoleCapture.ActiveVillainMoves`). See
[card-dsl.md](card-dsl.md#triggers).

`Agenda.Then` puts a scheduled step after the current one's *response* window,
not before it: a step that schedules another has not itself finished happening.
`rr:villain-phase.step.3` deals the cards and `.step.4` reveals them, in that
order and not interleaved. Tests assert the resulting queue and discard order.

An Action continuation is the deliberate exception. A choice inside an
accepted Action suspends the ability rather than finishing its occurrence, so
`Agenda.ThenContinuation` carries the same `Occurrence` through the question
and resumes it before the response window. This matters when an Action pays a
lethal self-damage cost or defeats a target after a choice: the added defeat
condition and the original `WhenActionTriggered` condition belong to one
occurrence under `rr:triggering-condition.2`.

The occurrence also carries a resolution ledger. `rr:resolve.2` says an
ability resolves only when at least one of its effects applies; beginning the
ability therefore creates a `Pending` entry, applying an effect marks it, and
finishing turns it into `Resolved` or `Unresolved`. The entry is addressed by
source card, ability type, and same-type ordinal so two printed abilities are
never conflated. A suspended choice, scheduled power, enemy activation, or
threat placement retains that address and the same occurrence. This is state,
not event history: it must still be available when the response window opens
and be reconstructed when a session save replays its decisions.

Event and treachery entries aggregate their abilities as `rr:resolve.3-.4`
requires: one resolved ability resolves the card, while an all-cancelled or
all-no-op set leaves it unresolved under `.7-.8`. No card entry is created for
another card kind, and a constant ability is always unresolved under `.5-.6`.
Keyword-provided When Revealed abilities, including Incite and Surge, have
stable engine-assigned addresses in the same ledger as authored abilities; a
successful keyword effect therefore resolves a treachery even when its printed
When Revealed text cannot change the board.
The address spelling and the three status names are engine choices; the
distinctions they preserve are the rulebook's.

Threat placement carries its assignment on the occurrence: scheme, source,
assigned and remaining amount, player and cause. `rr:prevent.2` changes the
remaining amount in the interrupt window before any token is placed. The
`WhenThreatPlaced` condition joins the occurrence only when a positive amount
actually lands; a replacement removes the step and both of its remaining
windows under `rr:replacement-effect.1`. The villain phase and an enemy scheme
derive and freeze their assignments when their interrupt window begins, after
the preceding steps have updated the board.

The villain winning abandons the rest — `rr:main-scheme-main-scheme-deck.2.1`,
the villain wins the game, and the encounter cards are not dealt.

## Execution ownership and completion

The agenda admits each Action, window ability, resource ability, setup, entry,
reveal, boost, Special, defeat interrupt batch, and activation completion batch
before its implementation can pay costs or schedule work. Individual authored
abilities retain their semantic resolution address; entry batches and delayed
effects own execution without inventing another printed ability address.
An empty event list is not a completion signal. A finished body remains pending
until its registered child procedures and continuations finish.

The registry contains active invocations only. Completion retires an invocation
from its parent and registry; retained external handles cannot resume it. A
continuation has a game-bound, single-use permit and explicit prerequisites.
It may resume only as the current frame after its immediate children complete.
Removing an unanswered continuation cannot silently complete its parent.

Scheduling uses the executing frame's identity, not whichever newly enqueued
child happens to become the first agenda item. Each procedure invocation starts
its own insertion batch. Immediate owned work is ordered with its descendants
before the parent continuation, including entry paths that begin with an empty
agenda. Activation work explicitly deferred under `rr:activation.8` remains
behind the current activation. This permits the current activation to finish
without reporting the deferred ability as complete (`rr:activation.7`, `.8.2`).

Before a procedure opens its response window, it moves its scheduled children
ahead of that window even when they inherit the procedure's execution owner.
Frames owned by another invocation retain their own completion ordering. This
keeps a transferred minion's Quickstrike ahead of optional engagement responses
while the containing interpreted placement remains suspended.

Interrupt and response windows also depend on unfinished invocations for their
exact occurrence. Their prerequisites include every outstanding descendant frame,
even when a finished parent body waits for a child that schedules more work.
The ordering pass preserves the existing order among unrelated frames and rejects
dependency cycles. After each procedure scope disposes and reorders work, a
scheduler iteration must offer a decision, advance the current frame or stage,
or make another frame current. An unchanged frame and stage with no decision is
an explicit invariant failure, rather than an unbounded retry.

These identities, permits, and completion states are engine choices. They do not
change the RNG or state digest format. Replaying accepted decisions reconstructs
them deterministically, including the same pending choice boundaries.

Damage step-one replacement has its own typed receipt. Its amount can be
changed only by an active invocation descended from that replacement batch;
placement cannot read a final amount while a replacement choice remains open.
Forced replacements are re-evaluated after each completed ability and share the
occurrence's once-per-trigger ledger. Enemy attacks finish that forced tier before
opening their optional damage interrupt tier. Dealt and taken amounts remain
separate: prevention at a later damage step does not rewrite damage dealt.

Direct nonattack damage also schedules an optional interrupt window after forced
replacement and Tough, before placement. Its transient `DirectDamagePrevention`
receipt owns the remaining taken amount for one exact target incarnation. An
accepted prevention effect changes that receipt immediately; nested damage cannot
consume it, and a departed recipient cannot pass it to a reentered copy. All
recipients of simultaneous direct damage finish replacement and optional windows
before any of their damage is placed. Existing attack windows retain their owner.
New optional answers change historical decision sequences; replay compatibility
with ledgers that omitted those answers is not claimed. Wire and digest schemas
are unchanged.

Damage paid as a cost separates placement from defeat settlement. The placement
child fixes the amount actually paid, then the cost owner pays the remaining
simultaneous costs (`rr:cost.5`). Only that exact active owner may release the
receipt's settlement, once. A retained completion obligation prevents a dropped
receipt from completing its parent; settlement then owns any would-defeat choices
and final defeat procedures. The post-arrow effect waits for settlement to finish.
Both placement and settlement retain their original execution identities.

Game termination may abandon unfinished executions. Abandonment is not reported
as successful completion and does not authorize a retained continuation to resume.

## A step may ask, as well as a window

Not every question in a phase comes from a window. Declaring a defender is a
step of the attack with a name of its own — `rr:attack-enemy-activation.step.2` —
and nobody is using an ability when it is asked. So the phase-neutral
`AgendaProcedures.Apply` returns a `Prompt?`, the agenda stays on that step's
`Apply`, and the answer is what makes the step happen.

Every authoritative prompt retains an engine-local execution binding: game,
frame, stage, and its specific window when it is a window question. Procedure
questions have no window binding. Answer routing uses this origin, so declaring
a defender inside an interrupt answers the attack procedure while the enclosing
interrupt window remains open. Stale and foreign bindings are rejected before
changing the world's ability ports or any gameplay state. View snapshots remove
the binding; saved decisions reconstruct it by replay rather than serializing
live execution handles.

A triggered ability's direct damage or threat removal owns a separate effect
occurrence. Its defeats belong to that effect, not to the attack or other event
that triggered the ability. The effect's response window finishes before the
ability resumes and before the enclosing window offers another response.
Cancelling a replaced occurrence removes its owning frame while preserving the
accepted ability's continuation, including event disposal.

Being asked follows the same rule either way — **only where there is something
to ask**. A player with no ready character cannot defend (`rr:defend-defense.2`
and `.3` both require exhausting one), so the step passes in silence exactly as
an empty window does.

A direct damage entry without an enclosing game occurrence owns both its damage
procedure and its response window. The entry execution is distinct from the
effect occurrence so its own pending response does not block itself. Its receipt
remains incomplete until replacement, placement, defeat, and responses finish.
Attack overkill retains the exact originating occurrence. Zero or prevented
placement does not invent a damage-taken triggering condition. Callers use the
live typed receipt; there is no scalar damage API that treats pending defeat as
false.

## Supported boundary

`ThreatMovement.Schedule` owns one exact source/destination move. Removal uses
ordinary threat permissions and side-scheme defeat; placement uses the ordinary
interrupt and response windows. The engine chooses removal-first sequencing:
`rr:move.6` and `.7` define removal and placement but do not explicitly order
the halves. Within that choice, reaching zero causes defeat (`rr:side-scheme.2`),
and its When Defeated interrupt resolves before leaving play
(`rr:when-defeated-abilities.1`, `.2.1`), before destination placement begins.
Both move endpoints retain their captured incarnation (`rr:leaves-play.1`);
the destination must still be that live scheme when placement commits, including
after its placement interrupts. Its receipt retains the exact destination
occurrence and observes that scheme's Forced Response initiation independently
of effect application or a subsequent threat reset. Callers wait for the
containing procedure before choosing later text from this fact. Ranked scheme
selection and Surge remain responsibilities of the authored ability. The
bounded self-support destination instead stores actually removed threat after
source defeat finishes. It retains its captured incarnation and resolving
controller, emits token movement, and does not create scheme-placement windows
(`rr:move.7`). Its receipt records stored tokens in `Placed`; a departed or
reentered support receives nothing.

The timing spine, nested windows, agenda continuations, player-phase ending,
and the lasting and delayed effects required by the Core Set are executable.
Ability definitions are data in `datasets/abilities/abilities.json`; the
interpreter raises when a definition reaches an unsupported operation.

The model was shaped to accommodate timing patterns found in later cards, but
only Core Set abilities are admitted to runtime. Adding a later product means
adding its authority, setup, ability rows, behavioral scenes, and any missing
interpreter operations as one coherent boundary. See [scope.md](scope.md) and
[card-dsl.md](card-dsl.md).


## Committed hero defense

`WhenHeroDefends` names the committed defense, separate from the preselection
`WhenDefenderDeclared` stage. Basic defense captures the selected hero after
exhaustion and role transfer. A defense-labeled ability captures its performer
before its effect body; a card instruction declaring a defender captures that
declaration before subsequent text. RR1.8 `rr:defend-defense.4.2` explicitly
allows the labeled path, including a hero already defending. A card declaration establishes basic DEF reduction under `.2.1`. Ally,
noncharacter and outside-attack paths create no hero defense occurrence. Multiple
inner defense bodies within one triggered ability retain one ability performer;
they do not reinitiate its label. This is the DSL authoring convention.

The Rules-owned operation retains both physical incarnations, the defending seat,
role facts and activation id. A fresh dynamic occurrence id distinguishes repeated
defenses. Authored observer presence is declarative; unobserved empty windows are
omitted to preserve existing-content replay identity. The Cards-owned
`DefenseBody` continuation resumes the root or nested body without initiating the
label again. A declaration uses the existing after-procedure continuation.
The window describes the defending hero and attacking enemy explicitly.

## Replaying a recovered event

An event's completed play advances its generation within the triggering
occurrence. Trigger consumption and resolution results retain that generation,
so a recovered physical event can be played again in the still-open outer
window (ruling `b144656def387a1e`). Permanent abilities retain generation zero
and remain consumed for that occurrence. The generation advances only after
the event finishes its effects and reaches its owner's discard pile.

This is runtime bookkeeping reconstructed from the session's accepted decision
trace, not a new save field or card-digest field. Diagnostic ability and
resolution JSON omits generation zero and retains a later generation explicitly.

## Paid event initiation

`WhenEventPlayInitiated` is the engine-selected condition for the point after
printed and arrow costs finish and before the event effect body begins
(`rr:initiating-abilities.step.6`). An observed interrupt suspends the paid event
through the existing cost continuation, including an event played inside another
interrupt or response window. The physical event remains faceup out of play.
Declining or resolving the initiation interrupt resumes the event once. Canceling
the initiation records cancellation on that exact event. Its effects do not run;
its costs remain paid, its resolution remains unresolved, and normal discard and
card-play completion responses still follow (`rr:event.2`).

This condition is separate from `WhenCardPlayed`, whose completion responses
follow the event's effects and discard. The initiation occurrence is omitted
when no interrupt observes it. The condition supplies timing only; event-specific
damage or threat modifiers and their lifetime require their own implementation.

## Simultaneous direct-damage defeat stages

`SimultaneousCharacterDefeats` holds direct-damage recipients at each shared
stage: all step-6 would-be-defeated interrupts, all step-7 when-defeated
interrupts, then step-8 departures. The damage occurrence retains every exact
causal defeat; response opportunities remain after the complete procedure.
This applies the ordered stages in current `rr:damage.step.6` through `.step.8`
to one simultaneous effect (`rr:and`), with simultaneous forced ordering under
`rr:forced.5`. It does not make RR 1.8 overkill simultaneous: overkill now requires
the primary target's actual defeat before the excess is dealt. The older
overkill-specific `ruling:304a4798e0b453b4` does not govern that changed keyword.

Step 6 combines live eligible tiers across exact recipient occurrences. The
first player orders simultaneous forced abilities (`rr:forced.5`); optional
opportunities retain the normal eligible-player choice and can select either
recipient first. Each offered handle resolves against its original occurrence,
so spending one global observer's interrupt does not consume its opportunity for
a second recipient. Healing and departure invalidate only the affected imminent
defeat. A per-occurrence typed shared-window marker lets card entry hooks execute
without scheduling duplicate authored windows; unrelated nested occurrences have
no such marker. Step 7 uses the existing shared defeated-card window, retaining
own When Defeated handles only for the exact defeated incarnation still in play.

The attack-specific simultaneous coordinator remains a separate consumer and is
not covered by this direct-damage repair.

## Faceup boost responses

Each physical boost card opens its own faceup interrupt and response windows before
its star ability executes. Target Acquired's printed Hero Response retains that tier:
local ruling `a66ca21bca34a71f` explicitly permits its cancellation before Boost resolves.
A typed `BoostAbilityOperation` follows the completed faceup window. Its exact-card
cancellation receipt is independent of numeric icon cancellation; cancelling the star
preserves the card's numeric contribution and the next boost card's ability.
A successful cancellation resolves an effect and therefore publishes the usual
completed Preparation receipt after its discard cost. Pending windows and receipts
are reconstructed by accepted-decision replay; no new persisted field is introduced.

## Entering allies with no remaining health

An ally's entry interrupt finishes before movement. Staged counters move with
the ally; its live constant modifiers apply when it enters. If its remaining
health is then zero or less, the entry occurrence owns the normal would-be-
defeated and defeat procedures before entry responses (`rr:hit-points.3`).
Deferred entry initialization retains that exact incarnation. An entering
ally with positive live health follows the ordinary ally-limit procedure.

When zero-health defeat and an excess ally limit apply simultaneously, the
owner adjudicated defeat first (MARVEL-885); this is a project choice, not an
official ruling. If the entering ally survives the defeat lifecycle, the engine
then enforces the ally limit before entry responses.

## Would-ready replacement

Every ready is one engine operation, `CardReadying`. The end of the player phase
(`rr:end-of-player-phase.step.3`), a card effect's `ready` and a delayed ready
each build a `CardReadyBatch`: the cards eligible to ready when the instruction
begins, in resolution order. "Each player simultaneously readies all of their
cards", so a batch is one instruction with one `WhenCardWouldReady` interrupt
window (`rr:triggering-condition.2`). A card is a subject of that window while it
is instructed, still exhausted, permitted to ready, and not replaced.

The window is scheduled only when an interrupt is waiting for it. Engine choice:
an unobserved batch readies inline, so content without a would-ready ability
keeps its events, agenda and decisions. An observed batch schedules a
`CardReadyOperation` step ahead of the instructing step's response window, then
readies the cards it still would ready. A card ability suspends behind that step
and resumes with a receipt counting the cards that actually readied. A "would"
interrupt resolves "before its triggering condition initiates" (`rr:interrupt.3.1`).

Replacement is per card. `rr:replacement-effect.1` says a replaced effect "is no
longer considered imminent and no further interrupts or responses to that effect
can be triggered". Replacing one card's ready removes only that card from the
window's subjects; the batch's other cards still ready. Several forced
would-ready interrupts in one window are ordered by the first player
(`rr:forced.5`), and the board is re-read between them (`rr:forced.6`). An
attachment that leaves play before its turn no longer offers its interrupt.
Status cards have no ready-replacement ability, so `rr:status-cards.2` priority
does not arise in this window.

## Would-discard replacement

`rr:discard`: "Discarding is the act of attempting to move a card from a
non-discard-pile play area to a discard pile." A discard from play has one
triggering condition, `WhenCardWouldBeDiscardedFromPlay`, and `CardDiscarding`
opens its interrupt window in front of the discard. Only a move from play into a
discard pile is that condition (`ruling:6c77632d95782198`): a discard from a hand
or a deck opens nothing, and neither does a move from play to anywhere else,
including the Victory display and a move a defeated card's own ability makes
before the discard is attempted.

The window is a step only when an interrupt is waiting for it. Engine choice: an
unobserved discard commits inline, so content without such an ability keeps its
events, agenda and decisions. An observed discard schedules one
`CardDiscardOperation` step per card, each with its own occurrence
(`rr:triggering-condition.1`). The step's interrupt window is the ordinary one:
one forced interrupt resolves unasked, several are ordered by the first player
(`rr:forced.5`), a forced one precedes an optional one (`rr:forced.4`), and an
optional one is an opportunity its controller may pass.

A replacement is an ordinary effect that moves the card, such as `moveCard` of
`trigger.subject`. The discard is imminent while the same copy is still in play
(`rr:leaves-play.1`). Once an interrupt has moved it, the occurrence answers no
further trigger (`rr:replacement-effect.1`: "no further interrupts or responses
to that effect can be triggered"), the window closes, and the step moves nothing
and emits nothing. An interrupt that discards the same copy again discards it at
once, with no second window; that is the engine's choice, resting on
`rr:triggering-condition.1`.

`ruling:9abcb89111e37613`: "Discarding is the act of attempting to place a card
into a discard pile. Even if the [card] ends up in a different game area, the
cost ... was still paid". A card effect's `discard` therefore counts the card
once it has left play, discarded or redirected, and text after `then` resolves.
Applying that sentence to a discard that is an effect and not a cost is our
reading, not a ruling. A defeat is recorded before its discard is attempted
(`rr:damage.step.7`), so "after [a card] is defeated" resolves for a redirected
card too.

A discard waits for the window when it is a card effect's or the end of a defeat:

- a card effect's `discard` of one card, a discard of each of several cards, and
  a `moveCard` from play to `ownerDiscardPile`, each of which suspends the
  ability behind the steps as a would-ready does;
- a discard paid as a cost, and the discard of a card that lost its last Uses
  counter (`rr:uses-x-type`) as a cost or an effect: the payment waits for the
  step, and the text after the arrow resolves once it is done;
- the discard that ends a defeat (`rr:damage.step.8`), after which the damage or
  threat procedure resumes.

Side schemes one removal defeats together are the cards of one effect
(`rr:discard.3`). When an interrupt waits for the discard of any of them, their
discards are scheduled together by `DefeatedDiscards.Move` and the
ordering below applies: the first player orders them, as encounter cards. A
scheme with Victory, or one that may not leave, is moved at once as it is
unobserved. When a `rr:damage.step.7` ability suspended the defeats, each scheme
is finalized by its own step and has its window in the engine's order; nobody
is asked.

`rr:discard.3`: "If multiple cards are discarded ... from play by a singular
effect, place those cards in the appropriate discard pile in any order." The
clause names nobody. The project owner chose who orders: each player orders the
cards they control and the first player orders the encounter cards. Engine
choices: once an interrupt waits for one card of an instruction, every card of
it that is a discard from play gets a step, so the instruction's discards stay
together; nobody is asked unless an interrupt waits and there is more than one
card; a player with one card is not asked; the first player's own cards and the
encounter cards are one ordering; and the players' orderings follow one another
in player order (`rr:in-player-order`). The question is an `OrderDiscards` step,
asked once per player before any card of the instruction is taken, and a card
an earlier interrupt has already moved is skipped when its turn comes.

### A leaving card's attachments

`rr:leaves-play.2`: "When a non-villain card leaves play: Discard each card
attached to or tucked under that card." `ruling:695437af4f9d0092`: that is
"carried out simultaneously with the card leaving play". An attachment's discard
is therefore imminent only once its host is certain to leave, so the host's own
window resolves first, and a discard waits when an interrupt waits for the card
or for a card attached to it.

- A host whose window closed with the host still to be discarded: each
  attachment that is a discard into a discard pile gets its own step and window,
  and a `PlaceDiscardedCard` step with no window then discards the host. While
  that step is outstanding the host's discard is still the one condition, so an
  effect that discards the host again discards it there and then.
- A host a card effect moves out of play any other way (`moveCard` to a hand, a
  deck, a declared area, removal from the game, beneath or onto a card, and
  `storeBeneath`): the instruction moves nothing, the ability suspends behind the
  attachments' steps, and the same instruction then runs again and finds the
  card without them. This is the path a replacement that moves a host takes, and
  the same forced interrupt answers an attachment's discard while its invocation
  for the host is suspended (`rr:triggering-condition.1`).

Engine choices: attachments before their host, which is the order an unobserved
leaving uses; once one attachment is watched, every attachment that is such a
discard has a step, and the ordering above applies to them as to the cards of
one instruction; the host's constants stay in force until it is placed. A
Permanent attachment that is attached again, a status card and a card beneath
the host (`ruling:b8195014e0f961b8`) are no discard from play into a discard
pile and leave with the host as before. A Victory attachment of a defeated host
goes to the Victory display before the host's window (`rr:victory-x`).

### A replacement that keeps the card in play

`rr:replacement-effect`: "when [triggering condition] would happen, do
[replacement effect] instead." A replacement that moves the card says where it
goes. One that does not is spelt `cancelOccurrence: "trigger"`, and the card
stays in play: the discard "is treated as if it did not occur" and "no further
interrupts or responses to that effect can be triggered"
(`rr:replacement-effect.1`). Engine choices: the discard's step is marked
(`DiscardStanding`, on the step) and not removed from the agenda, because the instruction
that asked for the discard resumes behind that step; the step then applies,
moves nothing and emits nothing; and it completes its part of a card effect's
receipt with zero, as a replaced ready does, so the card is not among the cards
the ability discarded and text after `then` does not resolve (`rr:then.2`). A
later discard of the same copy is a new condition with a new window
(`rr:triggering-condition.1`).

Only a discard that is complete when its card stays may be replaced this way
(`PendingDiscard.MayStay`): a card effect's `discard` of one card or of each of
several, its `moveCard` to `ownerDiscardPile`, and a Temporary card at the end
of the round, which is answered, stays through that ending and is due again at
the next. For every other discard the replacement raises
`RulesNotImplementedException` before anything changes, because no rule or
ruling says what is left behind: a discard paid as a cost
(`ruling:9abcb89111e37613` rules only on a card that left play), the discard
that ends a defeat, a limit's or another game rule's discard, and an
attachment's discard while its host is leaving play.

### A game rule's discard

`rr:discard` makes a rule's discard from play the same condition as an effect's.
These wait through `CardDiscarding.DiscardOrWait`: the card chosen for the ally
limit (`rr:ally-limit`) and for the Restricted limit, after either of which the
player is asked again while still over the limit; a delayed discard
(`rr:delayed-effect.1`); a card that regained a keyword with no uses left when a
constant ended; and a Vulnerable character that became stunned or confused
(`rr:vulnerable.1`). Engine choice: the waiting discard is scheduled where the
agenda stands, ahead of the response window of the step that asked for it, so
whatever else that step did in the same breath has already happened.

The Temporary cards the round's ending discards (`rr:temporary.1`) wait too,
through `TemporaryDiscards.Wait`. The phase-ending step schedules their discards
as one instruction's cards, so the ordering above applies, and puts the rest of
the ending (step 6a's expiry, the delayed effects) in an
`EndRoundAfterTemporaryDiscards` frame of the same occurrence behind them, ahead
of the step's response window. Engine choices: that frame looks again, so a
Temporary card that entered play while the others were answered is discarded
by the same ending, and a copy whose discard was answered is not discarded a
second time; and it settles what an applying step settles after its body. It
raises when Kang's delayed effect is due at the same ending.

### A stage that leaves play

A defeated villain stage whose attachments the next stage does not inherit
(`rr:villain-defeat.4.2`, or no next stage), a separate villain's side scheme
removed with it (`pack:mc03:new-rules`), and a completed main scheme stage as
the deck advances each discard their attachments (`rr:leaves-play.2`). When an
interrupt waits for one of those discards, `LeavingAttachments.Wait` schedules
the attachments' steps, in the order above, and the procedure moves nothing: it
is applied again behind them by a plan step with no window of its own
(`FinalizeCharacterDefeat`, or the main scheme's completion), inside the
occurrence it was applying in, and finds the stage without them. A defeat that
waits reports itself suspended, as one a `rr:damage.step.7` ability suspended
does. A stage of the same title inherits its attachments
(`rr:villain-defeat.3.2`), so nothing is discarded and nothing waits.

### What cannot wait

Every other discard from play goes through `Discard.Card`, and every other
leaving through `Discard.Attachments`; neither can wait, and each raises
`RulesNotImplementedException` before anything moves when an interrupt is
waiting for the card or for an attachment of it: a Temporary card when the
round is ended by `PhaseEnd.EndVillainPhase` outside the agenda, a
main scheme that a card effect advances, a flipped host, Kang and elimination, counters spent from a Uses card to prevent damage, a card
returned to a hand as a cost, and cards stored beneath a host at random. Also
raising: a host discarded again inside its own open window while an interrupt waits
for one of its attachments.
`tests/Marvel.Architecture.Tests/discard-callers.txt` lists every caller of the
entry that cannot wait.

The pending discard lives on the step and its occurrence. Neither is saved or
digested; replay rebuilds both.
