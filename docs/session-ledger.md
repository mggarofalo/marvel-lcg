# Deterministic session ledger

The session ledger is the server-owned authority for a playable game. It records
setup and accepted player decisions, reconstructs the mutable rules engine by
deterministic replay, and commits a versioned save before acknowledging a state
change.

The ledger supports 5 related jobs:

- save and restore;
- replay and divergence diagnosis;
- undo and redo;
- legal reordering of committed actions; and
- structured observation of session work.

These jobs share one trace, but they do not share authority. The save and its
verified replay are canonical. Logs, metrics, traces, client snapshots and
semantic-event presentation are consumers.

This document specifies project choices. The tabletop rules do not define save
files, revisions, durable command ids, undo, telemetry or atomic file writes.
The rules remain authoritative for which replayed decisions are legal.

## Delivery status

The engine already has the determinism, stable decision selectors and replay
checks needed by this design. `Marvel.Sim` records setup, prompts, decisions,
events and digests, then deals and resolves the game again to find divergence.

Schema 8 save, atomic generation commit, strict load, verified replay, the
information frontier, linear undo and redo, legal action reordering, and the
redacted structured operational-log boundary are implemented for hosted
sessions. The embedded desktop host uses the same durable ledger and replay
path in its private local application-data directory. Memory stores remain
available for isolated tests. Opt-in bounded metrics and correlated traces consume the
same redacted operational signals. A configured private diagnostics volume now
retains rotated copies, and a read-only incident manifest correlates those
records with hashes of the opaque save generations. Neither is replay or save
authority. No client snapshot, incident record or simulation record is a player
save. The desktop client presents visibility-safe completed units at their
server-advertised cursor boundaries and can undo the latest unit or choose an
eligible earlier point without learning the frontier signal that excluded any
other boundary.

## Boundary

The ledger lives in a Godot-free shared project above `Marvel.Rules` and
below its consumers. `Marvel.Server`, `Marvel.Sim` and the embedded local host
use the same records and replay implementation. Rules, cards, content and
view projects must not reference the session layer.

```text
Marvel.Godot → Marvel.Desktop → Marvel.Server ─┐
Marvel.Server.Host → Marvel.Server ───────────┼→ Marvel.Session
Marvel.Sim ──────────────────────────────────┘       ↓
                                    Marvel.Content / Marvel.Cards / Marvel.Rules
```

The server owns one ledger and one reconstructed `Game` for each game label.
Clients submit decisions and session-edit commands. They never submit a `World`,
a descriptor, an event list, an RNG state or a replacement save.

`World.Digest()` remains a hidden-truth comparison format. It may verify a
server replay but must never cross the client boundary. A visibility-safe
`WorldDescriptor` remains the client snapshot.

## Terms

| Term | Meaning |
|---|---|
| Decision record | One durable answer to one prompt. |
| History unit | One root game operation and every dependent answer needed before the next root menu. It may be open or complete. |
| Active prefix | The units before the ledger cursor. They produce the live game. |
| Redo suffix | Previously committed units at or after the cursor. They are inactive but may be replayed. |
| Edit frontier | The earliest cursor position to which the current table may move. |
| Candidate | A new game reconstructed off to the side from a proposed trace. |
| Revision | The server concurrency token. It changes after every accepted gameplay or history command. |

## The save is a decision trace

A save is one strict UTF-8 JSON document. Schema 8 has these top-level members
in this order:

```json
{
  "format": "marvel-session",
  "schema": 8,
  "compatibility": {},
  "session": {},
  "setup": {},
  "initial": {},
  "revision": 0,
  "cursor": 0,
  "edit_frontier": 0,
  "current_prompt": {},
  "units": []
}
```

The runtime reads and writes schema 8 only. The setup record includes ordered
explicit player deck recipes, or null to select each hero's authored starter,
and a required nullable `campaign` member containing exact carry-over setup.
Unknown members, missing members and other schemas fail loading. Unsupported
save generations are refused and left untouched; no compatibility adapter
supplies missing gameplay meaning. When a save under another schema still has a
readable authority file and label, its holders receive `save_incompatible`.

`session` contains a server-generated storage id and the bounded display label
used to open the table. The storage id uses operating-system entropy outside
gameplay and never enters the seed, RNG stream, prompt, event list or digest.
Only that validated fixed-alphabet id names the save file. A user-supplied game
label is data inside the envelope and is never interpreted as a path.

It also records the durable lifecycle state, `active` or `retired`. A retired
session is a tombstone: startup does not publish it, and its display label may
be reused. Retention policy may later delete its save and protected metadata,
but deletion is not the operation that makes a close durable.

### Compatibility

`compatibility` records everything that can change replay meaning:

- the application version;
- the session schema;
- the engine replay-contract id;
- the RNG contract id;
- the state-digest version;
- `content`: the content sources the game was dealt from.

`content` is an ordered list. The first entry is always the `shipped` source,
the datasets the runtime ships with, with the SHA-256 of the raw bytes of its
card, setup and ability files. Any other source the game used follows in
ordinal order of its id, with the SHA-256 of each file it has and null for a
file it does not have. The list names the sources this game used and no
others. The fingerprints are save identity: they tell a save whether the files
its game was dealt from are still the files on disk, and they say nothing else
about those files. The list and its order are the engine's choice.

```json
"content": [
  { "source": "shipped", "cards_sha256": "…", "setup_sha256": "…", "abilities_sha256": "…" }
]
```

The application version records where the save came from; equality is not a
load requirement. The replay-contract id and dataset identities decide whether
the current application can attempt a replay. Protocol version is not replay
authority. It may be recorded for diagnosis, but a save is not invalid merely
because a newer client protocol can carry the same session commands.

A save loads only when its replay-contract, RNG and state-digest identities
equal the running server's, every source its `content` names is loaded with the
same fingerprints, and its application version is not newer. Anything else is
refused before dealing a game. A changed shipped dataset is refused as
`cards_dataset_mismatch`, `setup_dataset_mismatch` or
`abilities_dataset_mismatch`. Another source the save names is refused as
`content_changed` when one of its files differs and `content_missing` when the
runtime has not loaded it. A source the save does not name cannot refuse it. There is no migration, adapter or
upgrade route from an earlier identity (MARVEL-896): a save written under another
identity is never replayed, rewritten or published. The server leaves its files
unchanged and logs the mismatch category. A request carrying that save's own
capability, invitation or entry claim receives the typed `save_incompatible`
error with session-unavailable disposition, so the client can say why the game
cannot continue; see [release-policy.md](release-policy.md#save-and-dataset-compatibility).

### Setup

`setup` records the complete authored input to a game:

- scenario key and mode;
- ordered hero keys, which are seat order;
- null, empty or ordered modular-set selection without collapsing those cases;
- the unsigned 32-bit game seed;
- ordered explicit deck recipes per seat, or null for authored starters; and
- any later setup choice that can affect dealing or rules behavior.

The ledger deals from this record. It does not deserialize card objects.

`initial` records setup semantic events, cumulative RNG words consumed and the
complete canonical initial state digest. Replay verifies all 3 before accepting
the first unit.

`current_prompt` is the stable server-side prompt at the active cursor, or null
for a terminal game. It is written on open and after every accepted gameplay or
history command. It pins the initial mulligan prompt in a zero-unit save and the
pending payment, target, interrupt, response or forced-effect prompt at the end
of an open unit. It is not a visibility-safe client menu: publication still
projects separate authorized views for each seat.

### Durable decisions

An affordance id is a live-session handle and never enters a save. A taken
decision records the stable selector already proven by `Marvel.Sim`:

```text
(anchor_kind, anchor_id, anchor_player, verb, label, occurrence among exact matches)
```

It also records:

- the seat authorized to answer the prompt;
- ordered targets;
- ordered resource generators;
- defined numerical values;
- per-icon resource allocations;
- a stable prompt record before resolution;
- semantic events after resolution;
- the cumulative gameplay RNG words consumed after resolution; and
- the state fingerprint after resolution; and
- the engine result after resolution, which is null until the game is terminal
  and otherwise includes the outcome and terminal round.

Occurrence-time event `subjects` are presentation evidence rather than semantic
gameplay state. The session journal omits them, so adding or improving a safe
description does not change deterministic replay or invalidate an older save.
Fresh replay reconstructs that evidence for the response being presented.

The state fingerprint combines `World.Digest()` with the recorded engine result.
The card digest alone cannot distinguish a win from a loss on an otherwise
identical terminal board. Replay verifies both parts after every decision.

A decline records no selector. Replay resolves a taken selector against the
newly generated prompt and requires exactly one legal match. It then validates
targets, payment, values and allocations before calling `Game.Resolve` once.
There is no fallback to label matching, an old handle or the nearest legal
choice.

Object ids are durable only inside one deterministically dealt and replayed
game. They are not global ids and cannot identify a card across unrelated saves.

Unit ids are their zero-based positions in `units`; they are not random values.
A unit records its role, `open` or `complete` status, initiating seat, active
seat, round, phase, ordered decision records and derived frontier signals. The
serializer pins each nested record's exact member set and order with schema
tests.

Durable prompts have one canonical engine-chosen persistence shape. Each
affordance retains `anchor_kind` with its `anchor_id`; card and area ids have
separate namespaces, so replay never infers one by probing either collection.
Target records keep `legal`, `min`, `max`, `groups`, `must_include_traits`,
`rule`, `is_search`, `allow_repeated`, `maximum_occurrences`, and `details`; the
derived `is_grouped` alias is not stored. Cost records keep `target`, `cost`,
`rule`, `or_cost`, `or_rule`, `sources`, `variables`, `components`, and
`declaration_sensitive`; the derived `has_alternative`, `generators`,
`variable_requests`, and `resource_costs` aliases are not stored. Null, empty,
and populated source collections remain distinct. The tabletop rules define
none of these JSON member choices, so this canonical shape is an engine wire
format decision rather than a rules-derived result.

## History units

One UI action can open several prompts. Playing a card may choose targets and
payment, then open interrupts, responses or forced effects. Reordering only the
first answer would split one operation into an invented history.

A history unit starts when the engine accepts a root menu decision, or the
first decision in an initial setup sequence before any history exists. It ends
when the game reaches the next root menu, a phase boundary or a terminal state:
that is, when the next prompt is one the game builds itself
(`Game.IsRootPrompt`) rather than one a step or window asks, or there is none.
Every dependent answer between those points belongs to the same unit, including
answers from another seat.

Initial campaign recovery therefore belongs to one setup unit through the
opening-hand boundary, including recovery decisions from every participating
seat. This is a ledger grouping choice, not a tabletop rule. It uses schema 8
and the current replay contract unchanged: setup, accepted decisions, outcomes
and replay verification retain their existing formats and meaning. The host initializes
the active prefix at cursor zero, including after an authorized undo; later
dependent decisions still require an open unit.

The first accepted root decision creates an `open` unit and commits that save
before acknowledgement. Every later dependent answer appends to the same open
unit and is also committed before acknowledgement. Reaching the next root menu,
phase boundary or terminal state changes the unit to `complete` in the same
commit as the decision that reached it.

Every such commit also writes the prompt returned after the accepted decision
as `current_prompt` before acknowledgement.

An open unit is canonical and replayable, but not editable. Undo, redo and
reorder are unavailable until it completes. A server restart replays every
decision in the open unit and restores its exact pending payment, target,
interrupt, response, ordering or forced-effect prompt. The server never rolls
an open unit back merely because the process stopped between its decisions.

Units have one of these roles:

| Role | Examples | Reorderable |
|---|---|---|
| `turn_action` | play, printed Action, basic power | yes, when every other rule permits |
| `turn_control` | change form, end turn | no |
| `phase_step` | mulligan, discard to hand size, defense | no |
| `forced_resolution` | mandatory ability or ordering choice | no by itself |
| `terminal` | the decision that ends the game | no |

Dependent decisions move with their root unit. A unit may still be rejected in
a new position because its dependent selector no longer exists or is no longer
legal.

The active player, round, phase and turn identity are recorded for diagnosis and
verified from replay. They are not commands that can force the reconstructed
game into a phase.

## Multiplayer action authority

The Rules Reference defines the legal distinction:

- `rr:player-turn.2` permits ordinary card play during that player's turn.
- `rr:player-turn.3` and `.4` permit identity and ally basic powers during that
  player's turn.
- `rr:player-turn.5` permits printed Action abilities.
- `rr:player-turn.6` lets another player trigger an Action they could use on
  their own turn after a request, and lets that player offer the Action.
- `rr:action.1` and `rr:ownership-and-control` limit which cards and abilities a
  player controls.

The product collapses an accepted request or offer into the Action itself. It
does not add `Ask`, `Offer` or `Accept` decisions. During a player turn, every
non-eliminated seat may directly submit a currently legal printed Action for
that seat while the engine is at the root turn menu. An untimed Action is not
available while another action, payment, target choice, interrupt, response or
forced effect is being resolved.

This does not grant the other turn options. Off turn, a seat cannot:

- play an ally, upgrade, support or player side scheme through the ordinary
  play option;
- change form;
- end the active player's turn;
- use an identity's basic attack, thwart or recovery; or
- use an ally's basic attack or thwart.

An Action event is reached by triggering the Action printed on the event, as
`rr:player-turn.5.d` specifies. Interrupt and Response events remain governed by
their own timing windows.

Each seat receives a visibility-safe menu containing only commands it may
submit at the current revision. The selected affordance retains the acting seat
even when another seat is active. The server validates capability, actor,
selector and revision before replay. Two simultaneous menus cannot produce 2
commits at one revision: the first accepted command advances the revision and
the other becomes stale.

“Belongs to a player” is not a sufficient authorization rule. The Rules
Reference distinguishes ownership from current control. Ordinary play comes
from the active seat's hand. An in-play Action belongs to the seat that may
currently trigger it under ownership, control, card text and encounter-card
rules. The engine derives that seat; the client does not assign it.

## Multiplayer basic-defense authority

Engine replay v4 gives each eligible defending controller their own step-2
prompt: helper seats in player order, then the attacked seat. A restricted
capability cannot spend another seat's hero or ally readiness. A cooperative
operator may answer each presented seat directly, without an additional consent
modal. Passing records only that controller's opportunity and retains the other
legal choices. A required defender cannot be declined by the final eligible
controller. Once accepted, one defense exhausts its character and transfers the
attack target. Existing host revision checks reject stale or competing answers.

This scheduling policy is ours; control and target transfer come from
`rr:attack-enemy-activation.step.2` and `rr:defend-defense.5`. Initiation
interrupts retain their original attacked-player facts. The save retains each
prompt owner and decline in its ordinary decision trace; replay reconstructs
passed seats before resuming the same declaration occurrence. The schema and
protocol do not change, and old replay identities are refused.

## Transactional mutation

Resolve, undo, redo and reorder follow one gameplay transaction:

1. Authenticate the session and acting seat.
2. Require the expected live revision.
3. Build a proposed ledger at the next revision without changing the live
   session.
4. Deal a fresh game and replay the complete proposed active prefix.
5. Validate prompts, selectors, events, RNG consumption and state digests.
6. Construct the visibility-safe response from the verified candidate.
7. Write the complete proposed save and its authority metadata as a new
   generation: each to a sibling temporary file, flushed and moved into place.
8. Atomically move the manifest to name the new generation. That move is the
   commit point; the prior generation stays authoritative until it.
9. Swap the candidate ledger, game and next revision into the live session.
10. Return the already-projected authorized response.

If validation, replay, projection or persistence fails, the candidate is
discarded and the live session remains unchanged. No fallible response
projection remains after a successful commit. If delivery fails after commit,
the mutation remains authoritative and the client recovers with `sync`; a
response never claims success before its canonical save is committed.

The server application boundary assigns these jobs to concrete owners.
`SessionAuthorityRegistry` owns capabilities, invitations and lifecycle
publication. `SessionTransaction` owns projection-before-commit and
commit-before-live-publication for gameplay and history mutations.
`AuthorizedSessionProjector` owns visibility-safe snapshots and retained-history
descriptions. `RequestExecution` owns one request's replay, persistence and
completion telemetry. `EngineHost` remains the synchronous protocol dispatcher
that applies operation-specific validation and candidate construction.

Session lifecycle commands have the same save-before-ack rule:

- `open` creates the initial ledger and protected owner authentication metadata
  as one durable persistence transaction, then publishes the live session and
  returns its credential. A crash cannot leave an acknowledged game without a
  recoverable save or leave an unpublished active save that startup later
  exposes without its owner authority.
- `attach` consumes the invitation and durably records the new resumable seat
  authority before returning it. One-time invitation state and resumable
  credentials remain protected metadata, never deterministic game data.
- `close` carries the revision it was composed for, and a stale one changes
  nothing. A non-owner `close` durably revokes only that credential before
  acknowledging; it does not retire the game.
- owner `withdraw` names a seat and durably removes that seat's pending
  invitation before acknowledging; the table and every redeemed seat are
  unchanged. Only the owner may withdraw, and a seat whose invitation was
  already redeemed or withdrawn reports `invitation_not_pending`.
- every accepted table response to the owner lists `pending_invitations`, the
  seats whose invitation is still pending; the owner-only `invitations`
  operation reads that list alone. Neither changes the table or names an
  invitation's secret, and no other seat receives the list.
- owner `close` atomically marks the ledger `retired`, revokes every associated
  credential and invitation, and removes the live session before acknowledging.
  Recovery completes either the old active bundle or the new retired bundle;
  it never republishes a successfully closed game.

The persistence abstraction treats a ledger and its protected authentication
metadata as one recoverable bundle even when the operating system stores them
in separate files. A small committed manifest or equivalent journal identifies
the complete generation. Startup ignores incomplete generations.

A commit has three outcomes, and the server reports each as itself. A failure
before the manifest rename, including a rename that leaves its source in place,
is not committed: the prior generation stays authoritative and the client hears
`save_failed`. A failure once the source has moved, such as the directory flush
after the rename, may have committed: the client hears `session_recovery_required`
with the commit-uncertain disposition, and the session it addressed (or, for an
`open`, its entry claim) refuses every later request the same way until a
restart reads the generation the manifest names. The disposition keeps the
client's capability and retained entry claim, which work again after the restart. A live game that cannot be rebuilt after a failed
change, and so would stay ahead of its save, freezes its session the same way.
These are the server's storage choices; the rulebook is silent on them.

Candidate replay has 2 modes:

- verification mode compares every recorded prompt, event list, RNG count,
  frontier signal and digest with the reproduced value. Load, restore and redo
  use this mode, and compare the reconstructed prompt at the active cursor with
  `current_prompt` before publication;
- construction mode verifies the unchanged prefix, then treats decisions as
  inputs and regenerates every derived prompt, event list, RNG count, frontier
  signal and digest after the edit point. A new decision and an accepted reorder
  use this mode.

Construction mode is not permission to repair an input. Every durable selector,
actor, target, payment, value and allocation must still resolve exactly and be
legal. Reordering can change derived damage and healing, so comparing those
records with their old order would reject the feature by definition. The newly
derived records replace the old suffix only after the complete candidate is
verified.

The initial implementation favors this full replay over serializing internal
continuations or maintaining inverse mutations. Verified checkpoints improve
performance, but they are caches held in memory and never saved. Losing a
checkpoint cannot lose or change the canonical game.

An accepted new decision constructs on a verified checkpoint when the live
session holds one for its current save, and otherwise deals and replays the
live save exactly once. The construction-mode replay also collects the active
history, and the candidate observes its new decision the same way, so the
published history equals a fresh `InspectActiveHistory` of the committed save
without a second replay. History descriptions project the world once and
describe each unit's events against it; `ProjectedWorldTests` holds that
description equal to a fresh projection.

The checkpoint is the construction-mode game that derived the save's newest
decision, kept private together with the history facts its replay collected.
Nothing else reads it, and it answers only the exact save object it was made
for, so open, attach, close, undo, redo, reorder, load and a failed candidate
each leave the next decision to replay from setup. Before a decision is
projected or committed, the published game must reproduce it in verification
mode: prompt, events, RNG count, digest, result, unit position, completion,
role, exposures, frontier and the next prompt. Presentation reads the published
game inside reads that allocate nothing (`World.BeginRead`, see
[places.md](places.md#areas-are-made-by-the-game-never-by-a-read)), so the
published game makes only what a fresh replay makes. Should the published game
still fail to reproduce the decision, the host publishes instead a fresh game
that verifies the whole committed save from setup. A committed decision is therefore one that an
independent game reproduces. When that replacement, the projection or the
commit fails, the host restores the published game by verifying the live save
and reports the failure; the save is unchanged.
`ResolutionReplayBudgetTests` holds that a game in progress deals no replay
after its first decision and that the published history equals a fresh
replay's through an ending. The durable commit rewrites the whole save, so its
serialization grows with the journal, though at current game sizes its cost is
dominated by the platform flush.

The file operation must leave either the previous valid save or the proposed
valid save after interruption. Platform-specific replacement and directory
flush behavior belongs behind one persistence abstraction and receives crash
tests on every supported server platform.

## Cursor and branch behavior

`cursor` is the number of units in the active prefix. A normal game has
`cursor == units.length`.

The active prefix may end with one open unit. No other unit may be open, and a
redo suffix may contain only complete units. History editing requires every
unit in the active prefix to be complete. Since the decision that opens a unit
first removes any redo suffix, and no edit runs while a unit is open, an open
unit is always the last unit in the save; save validation admits the wider
shape above, but the server never writes it.

Undo decrements the cursor to an allowed unit boundary and replays the shorter
prefix. Redo increments it and replays the retained suffix. Neither operation
reverses an event or mutates the live `World` backward.

Committing a new gameplay decision while a redo suffix exists removes that
suffix before appending the new unit. The save is a linear history, not a branch
graph. Reordering replaces the selected active range and also clears any redo
suffix.

The host revision never moves backward and is not the cursor. Resolve, undo,
redo and accepted reorder each advance it exactly once. Loading restores the
saved revision; issuing new runtime capabilities does not alter gameplay state.
Seat authority changes — an attach redeeming an invitation, a non-owner close
revoking its credential, an owner withdrawing an invitation — commit a new authority generation but leave the
revision where it is. This is the engine's choice: the revision versions the
journal that a decision or history edit is composed against, and a seat change
leaves that journal unchanged, so advancing it would make every other seat's
in-flight answer stale whenever a seat joined or left. The store's committed
manifest, not the revision, orders authority generations.

Capabilities, invitations and plaintext bearer secrets never enter the game
save. Restart-safe authentication needs separate protected server metadata,
such as a verifier for a resumable credential. That metadata is operational
authority, not deterministic gameplay input.

## Information and randomness frontier

Players must not use history editing to act on information learned from a line
they then erase. The server therefore persists `edit_frontier` in unit space.
Undo and reorder cannot cross it. Replay also derives the frontier and requires
it to equal the saved value.

The shared ledger derives internal signals from authoritative rules-resolution
metadata, prompts, semantic events and gameplay RNG consumption when a
transition:

- draws a card;
- looks at or searches concealed cards;
- reveals a card or hidden face;
- makes a random selection;
- shuffles or otherwise consumes gameplay RNG for hidden state; or
- performs an equivalent operation added later.

Each signal records one of the bounded reasons `draw`, `search`, `reveal` or
`random`, plus a sorted set of seats for whom information became knowable. The
current cooperative product makes player-controlled cards readable to the
table, so every current signal names every seat. The explicit audience remains
part of the save so a later concealed-hand PvP policy can narrow it without
changing the frontier model. The server does not trust a client claim that
nobody looked, and disconnecting a client does not weaken the boundary.

RNG consumption advances the frontier even when its result remains concealed.
This is deliberately conservative. It prevents a trace edit from becoming a
way to reroll hidden state by changing which earlier operation consumed the
stream.

A unit is indivisible. Playing a card with no exposure remains on the editable
side of the frontier. If that play also draws, searches, reveals or randomly
selects, the complete unit advances the frontier and cannot be undone.

These internal signals are not public semantic events. Public events explain
board changes and pass through visibility filtering. Frontier signals protect
server history and may name information that must never reach a client. Rules
primitives record a bounded signal without concealed card identities when an
operation such as a no-result search or a transient deck-to-discard-to-hand
sequence cannot be recovered safely from the final board and public event
stream alone.

## Undo and redo

An undo request names the current revision and the desired earlier cursor. The
server accepts it only when:

- the requester has the configured table-edit authority;
- the cursor is on a unit boundary;
- it is not before the edit frontier; and
- complete replay of the prefix succeeds.

The first product policy lets a seat edit only units it initiated and whose
dependent decisions were all submitted by that same seat. A range containing a
unit initiated or answered by another seat requires a later explicit table-wide
authorization policy. This is a product permission, not a tabletop rule.

Redo uses the same checks against the retained suffix. If code or data changed
so a recorded unit no longer resolves legally, redo fails closed and reports a
bounded divergence without changing the session.

An undo or redo response is a history replacement, not a gameplay transition.
The client replaces its snapshot and rebuilt active chronology. It does not
animate guessed inverse events.

## Legal action reordering

Reordering accepts a permutation of contiguous `turn_action` units after the
edit frontier. The first product policy requires every selected root unit to
have the same initiating seat, every dependent decision in those units to have
been submitted by that seat, and every unit to belong to the same active-player
turn.

The server:

1. Verifies the range and permutation without reading hidden payloads from the
   client.
2. Replays the unchanged prefix before the range.
3. Replays each complete unit in the proposed order.
4. Replays the unchanged suffix after the range.
5. Commits only if every prompt, acting seat, selector, target, cost, limit,
   timing window and dependent answer remains legal.

The candidate may produce different public results inside the edited range.
That is the purpose of the feature. For example, a legal trace can move an
attack upgrade before an attack and leave an excess-damage healing Action after
it. Fresh replay determines the new attack, excess damage and healing. The
server does not patch those values.

Replay derives every rewritten unit's frontier signals afresh, so a reorder
whose new order draws, reveals or consumes randomness moves the frontier
forward to the last unit that now does. The frontier never moves back: the
prefix before the range replays unchanged.

The whole rewrite fails without mutation when any unit crosses the frontier,
an affordance disappears, a target or payment becomes illegal, another seat's
unit enters the range, or a dependent prompt changes incompatibly. Error detail
must not reveal concealed candidate state.

## Logs and telemetry are observers

Structured operational logs consume bounded session outcomes such as:

- request operation and correlation id;
- game label or a bounded non-secret derivative;
- revision and authorized seat;
- accepted, rejected, stale or uncertain disposition;
- save commit and replay result; and
- undo, redo or reorder refusal category.

They never record capabilities, invitations, hand contents, concealed card ids,
payment cards, save bodies or unbounded exception text. Wall-clock timestamps
and durations are allowed in operational records because they never enter the
ledger, RNG, digest, prompt, event stream or client game state.

Metrics and traces use the same redacted signals. Remote export is opt-in and a
no-op exporter is the default. Export failure cannot fail, delay, retry or
reorder a gameplay command.

The ledger may emit a deterministic commit sequence number for correlation.
The logger may add process, host and time fields outside that record. Neither
direction is allowed to feed observation data back into replay.

## Load and recovery

Server startup discovers saves only under its configured data root. For each
selected save it:

1. Parses the strict envelope and compatibility block.
2. Excludes a retired session from publication and completes any pending
   lifecycle recovery.
3. Deals from the recorded setup.
4. Verifies initial events, cumulative RNG word count and digest.
5. Replays and verifies every unit, including the inactive redo suffix.
6. Replays through the cursor to reconstruct the active game.
7. Verifies the saved frontier, revision and active state, including a terminal
   result when present, and requires the reconstructed pending prompt to equal
   `current_prompt` exactly.
8. Publishes the session and its recovered authorities only after complete
   success.

A corrupt or divergent save is withheld from play and reported with a bounded
diagnostic. A save under another identity is refused before step 3 and answered
to its own authority with `save_incompatible`. The server does not skip a bad decision, discard a
redo suffix, substitute current defaults or publish the last plausible board.

Backup copies canonical saves and protected authentication metadata through
their respective interfaces. A client cache is not a backup.

## Verification

The subsystem requires executable examples for:

- byte-stable schema 8 records and strict parsing;
- atomic open with its initial save and owner authority, including crashes at
  each persistence boundary;
- durable attach, credential revocation and owner retirement, including restart
  after every close boundary and safe display-label reuse;
- complete replay of solo and multiplayer saves;
- rejection of a zero-unit save whose initial RNG count diverges;
- rejection of a zero-unit save whose initial pending prompt diverges;
- first-divergence prompt, event, RNG and digest checks;
- rejection of a terminal replay whose outcome or terminal round diverges;
- atomic commit failure before live-session replacement;
- restart from the last complete save after interrupted replacement;
- restart in the middle of an open action and restoration of its exact pending
  prompt, including rejection when only that post-decision prompt diverges;
- a reversible card play and an irreversible draw;
- search, reveal, shuffle and random-selection frontiers;
- redo and future truncation after a new decision;
- a legal 3-action reorder with changed damage and healing;
- rejection of illegal targets, payments, once-per-turn reuse and changed
  dependent prompts after reorder;
- direct off-turn printed Actions submitted by their controlling seat;
- rejection of off-turn ordinary play and identity or ally basic powers;
- rejection of single-seat undo, redo or reorder when an affected unit contains
  a dependent decision submitted by another seat;
- simultaneous seat commands at one revision accepting exactly one;
- structured-log and telemetry redaction; and
- no gameplay difference when every observer is disabled or failing.

Three bounded TLA+ models in [`models/tla/ledger/`](../models/tla/ledger/README.md)
check the history algebra, the replay checkpoint and the generation commit
against this document, treating the game as an opaque deterministic step.

The final native journey uses 2 clients and one persistent server. It plays,
saves, disconnects, restarts, restores, reconnects, edits reversible history
and reaches an engine-reported terminal result.

Protocol 34 carries engine-authored decision shapes, attack identities and lifetime
boundaries, scheme/thwart occurrence causes, resource-ability costs, typed failure
dispositions and player-loss reasons. Replay v18 reconstructs invocation-owned
payments and nested interrupt continuations with their completion dependencies.
Live execution permits never enter the save; replay recreates them in the new
world. The save envelope remains schema 7, with unchanged RNG and state-digest
formats. Supporting travel, reveal and installation receipts may share one
presentation beat; every raw event remains available in diagnostics.


## Campaign persistence

Campaign transitions belong to `Marvel.Rules.Campaign`. `Marvel.Session` records
an ordered campaign journal and verifies it by applying those transitions again.
`CampaignHost` owns authentication, concurrency, admission and atomic publication.
The client displays these results and never supplies a replacement campaign state.
These storage and concurrency choices are authored here, not tabletop rules.

A campaign archive contains its fixed roster and seed, derived state, ordered
journal, retained scenario attempts, owner verifier, encrypted entry receipt,
attempt authorities and durable command receipts. Each scenario attempt uses the
ordinary schema 8 session ledger. Gameplay facts that change campaign state are
accepted only after replaying their session proof and comparing the factory's
cumulative campaign inspection. Active engine seats map to stable roster seats;
a defeated player sitting out does not change another player's identity or log.

One immutable archive generation commits the attempt and campaign log together.
The publisher writes and flushes the candidate, flushes its directory, then
atomically replaces a manifest containing length, SHA-256 and generation names.
Windows uses write-through replacement; POSIX uses rename and directory fsync.
A process lease prevents competing writers. A failed pre-publication write leaves
the old state authoritative. An uncertain publication freezes mutations until
restart establishes which complete generation the manifest names.

The storage design applies the commit-point and failure-model reasoning in
[SQLite's atomic commit analysis](https://www.sqlite.org/atomiccommit.html)
to the existing file store. It keeps campaign progress and its game attempt in
one publication rather than independently replacing two files. Windows publication
uses the documented replacement and write-through options of
[MoveFileExW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw).
Durability depends on the filesystem and device honoring their flush contracts;
the archive format does not promise power-loss immunity on arbitrary storage.

The previous generation is retained for diagnosis, never silently substituted.
Bad checksums, malformed authorities or receipts, and replay disagreement
withhold that campaign without deleting the original files or blocking
independent campaigns. A campaign under another replay or dataset identity, or
last written by a newer product, is refused the same way: its owner, the holders
of its attempts' authority and an imported copy of it receive
`save_incompatible`, and the owner may still delete it permanently. Every
campaign commit stamps the current application version on the aggregate. SHA-256 detects corruption; it is not an
attestation that a local file was never intentionally edited.

The desktop persists the exact pending request and entry claim in a separate
private access archive before transmitting it. A lost acknowledgement retries
that same request; it never creates another attempt. Successful replies are
saved with the campaign capability and current game authority before the UI
publishes success. Closing the campaign table preserves its resumable attempt.
A campaign's history cannot cross a committed campaign-fact frontier, and a
completed attempt cannot be edited into a different campaign outcome.

Campaign schema 2 and protocol 37 are strict compatibility boundaries. A
campaign save names the content of every retained attempt and of its roster
dealt against each scenario of the campaign. No
migration invents missing campaign meaning. Complete content admission is
required before the host advertises a campaign or starts its first attempt.

Attack reflection, typed thwart-stat use, no-boost activation instructions and
activation-local receipts live in reconstructed agenda state. Session saves persist setup and decisions,
not these internal operation objects. A restart rebuilds them by replaying the
complete active prefix and verifies every recorded prompt, event, RNG count and
state digest before publication.

### Campaign library operations

The desktop library lists locally retained campaign connections with their last
confirmed summaries. Selecting a campaign synchronizes its authoritative state.
Rename and archive advance the campaign revision without changing its rules
journal. Archived campaigns remain readable and exportable; restore is required
before play or campaign progression.

Portable `.marvelcampaign` files contain a schema 2 campaign save and its session
proofs, without capabilities, authority records or operational request receipts.
The `marvel-campaign-transfer:1` envelope stores a SHA-256 checksum of the
uncompressed save followed by base64 Brotli data. Transfers are bounded to 3 MiB
of text and 256 MiB expanded data. An oversized export is rejected without
truncation. Import verifies replay, remaps campaign and attempt identities,
verifies the remapped proofs, issues fresh authority, and publishes a separate
copy atomically. It never replaces the original campaign.

Permanent deletion first durably records minimal revocation and exact-request
retry metadata, then removes every campaign archive generation and live attempt
authority. The revocation retains identifiers and verifier hashes, not campaign
names, decks, journals or game state. Interrupted cleanup is retried on restart;
the revocation prevents a retained creation request from resurrecting the
deleted campaign. The desktop removes its private connection generations only
after an authoritative deletion acknowledgement.

Resource cost components retain an optional `distinct_types` fact in durable prompt
records. False is omitted, so existing ordinary prompt records and their replay
semantics remain unchanged under replay v24 and save schema 7. True is preserved
when captured. There is no authored ability using this contract in this mechanism
packet. Public wire support is protocol 38 and rejects protocol 37 peers.

### Replay identity

The current replay identity is `engine-replay-v65`. Every earlier replay
identity is refused. Under v65 the players of an `eachPlayer` resolve one at a time with their activations (rr:each-player), and a later player's part and the text after the loop read every activation made so far: on 01133 Masters of Mayhem and the three Hail Hydra! cards (03030, 04057, 04147) the first player orders the players (rr:each-player.1) and each attacked player orders their own attackers (rr:activation.5: "in the order of your choice"), where v64 had the first player order every attack in one batch, so a v64 trace of one of them with two or more players records no order of the players and one order of the attacks; and a player in alter-ego form, whom no minion attacks, is no longer asked to order the matching minions engaged with them, so a v64 trace with one player in alter-ego form and two such minions records an order v65 does not ask for. 16114 Single-Minded Fury reads "If no attack was made this way" once after the loop instead of inside the Power Stone holder's part, which changes no outcome. Under v64 the text after an `eachPlayer` loop resolves when the player ordered last was eliminated before their part (rr:player-elimination.5: "If a player is eliminated partway through the resolution of an ability, resolve the entire ability"), where v63 dropped the rest of the ability with that player's part; 04122, 07034, 07048, 16063 and 16092a have text after such a loop. Under v63 a boost card given "for this activation" goes only to the enemy that is activating (ruling fba0af85176f8559: "since the villain is not activating, do not give it a boost card"): when 01164 Titania's Fury or 02035 Intimidation is turned up as a boost card while an enemy other than the villain activates, nobody is given a card, where v62 gave 01164's card to the activating enemy and left 02035's facedown on the villain, so a v62 trace of either records an encounter card taken that v63 leaves on the deck. Under v62 a card a card effect shuffles from play into a deck leaves play as any other card does (rr:leaves-play.2: "Discard each card attached to or tucked under that card"): its attachments are discarded, its constant abilities end and an acceleration token on it is removed, where v61 only moved the card and left its attachments hosted by a card that was no longer in play. 09013 Clea, 11033 Time Portal and 13028 Beetle shuffle themselves away this way, so a v61 trace of one of them holding an attachment records no discard of it. A card a card effect returns from play to a hand, or puts on the top or bottom of a deck, likewise loses the lasting effects on it and an acceleration token (rr:leaves-play.1: "there is no memory of its previous state"), where v61 left a lasting effect registered on the card for the copy that next entered play. Under v60 the Experimental Weapons deck and the side-scheme deck with its discard pile are areas the setup dataset declares (`pack:mc10:experimental-weapons-deck`, `pack:mc10:side-scheme-deck`): a Crossbones or Red Skull trace records their events under the zones `DeclaredDeck` and `DeclaredDiscardPile`, and each card's move into a forming deck with the verb `Shuffle_Into`, where v59 recorded `ExperimentalWeaponsDeck`, `SideSchemeDeck`, `SideSchemeDiscardPile` and the verb `Setup`; a reveal from such a deck is not legal while it and its discard pile hold no card, where v59 resolved it and took nothing. The state digest is version 5 from the same change. Under v59 16006 "We Are Groot" removes its growth counters as its cost (rr:cost-arrow-icon): the player defines the number in the payment, where v58 asked for it as a choice among the event's effects, so a v58 trace records a choice v59 does not ask for and no number in the payment. Under v58 01098 Armored Rhino Suit is attached as it is revealed, by its row's `attachTo` (rr:reveal.1), where v57 attached it with a When Revealed ability that skipped the entry procedure; the Boosts of 04132 Red Skull's Luger and 16109 Universal Weapon enter the card through that procedure and resolve as nothing when the host is not in play. Under v57 03011 Falcon asks for one scheme and removes one threat from it for
each treachery looked at (rr:for-each.1.1, rr:for-each.2), so a v56 trace records scheme choices v57
does not ask for. Under v56 an occurrence records the player who controls a participant that
is a player card but not a character, where v55 recorded the scenario, and 04079b None Shall Pass
discards the other environments through the general `discard` of `cards`, which is not initiated
with no other environment to discard; a v55 trace can record a window v56 does not open. Under v51 15013 Multitasking paid with a mental resource thwarts a
different scheme for any hero, and 01012 Crisis Interdiction without the AERIAL trait asks for its
one scheme as a card choice, so a v50 trace records answers v51 does not ask for. Under v50 an ally's basic-power offer states its consequential damage for each
enemy or scheme where the amounts differ, naming the targets, so a v49 trace records an offer v50
does not give. Under v49 what a character gets for one attack, thwart or use of a basic
power is its statistic for that activity (rr:modifiers.6), registered as a lasting effect and
ended with it, where v48 held a number on the use: the effect is floored with the statistic
(rr:modifiers.4), a named THW bonus no longer adds to a thwart made with ATK (rr:assault.1),
Rocket Raccoon (16019) answers any attack he makes on a minion, a cancelled attack or thwart
ends what lasted for it, and the interrupt prompt states the statistic in use, so a v48 trace
records effects, totals and prompts v49 does not give. Under v48 a character using a basic power is one triggering condition,
`WhenBasicPowerInitiated`, on the occurrence that already carries the attack's or the thwart's
own initiation, where v47 gave a hero and an ally conditions of their own for an attack, a thwart
and either; an ability answering a basic attack or thwart names the general condition and what it
is made with. An Enraged ally (03031) that thwarts a scheme with assault no longer takes the
additional consequential damage (ruling:e4ca350534760edd), so a v47 trace records conditions and
damage v48 does not give. Under v47 what a thwart ignores (rr:ignore) is a fact of that thwart,
written in the thwart's own effect and read once when the thwart is scheduled: Crisis Averted
(15012) is one thwart that ignores the crisis icon under its test where it was two removals,
a suspended ability no longer saves which of its thwarts were judged to ignore the icon, and
a thwart says what it ignores where it is offered, so a v46 trace records saved continuations
and prompts v47 does not give. Under v46 an effect that lasts for an attack, a thwart or an activation
is bound to that one activity and ends when it does (rr:lasting-effects.5), so an attack made
inside another attack no longer ends the outer attack's effects or resolves its delayed
effects, and an aborted attack or thwart (rr:consequential-damage.2.1) ends its own; an
enemy's attack that "gains" a keyword holds it as the attack's own fact and its card no longer
reads as having it; and such a grant is worded "for this attack", so a v45 trace records
prompts and outcomes v46 does not give. Under v45 a keyword an attack gains is a fact of that attack
(rr:overkill.1, rr:piercing.1, rr:ranged.1), written in the attack's own effect: Vibranium
Arrow (04009), Piercing Strike (04044) and Particle Cannon (16036) have one ability where
they had two, and an attack that gains a keyword says so where it is offered, so a v44
trace records ability ordinals and prompts v45 does not give. Under v44 the number of cards an ability discarded or
exhausted "this way" is a measure of its receipt and is described that way, and
a later exhaust instruction adds to that receipt instead of replacing a count,
and a selection that leaves out the cards exhausted this way says so, so
a v43 trace records prompts with the earlier wording. Under v43 a card reference to the player who defeated a
card is described as "the identity of the player who defeated it", so a v42
trace records a prompt with the earlier wording. Under v42 Deft Focus (16024), which prints "Max 1 per
player." and no "Play under any player's control", is played under its
player's own control and offers no host (rr:upgrade, rr:max-maximum.3), so a
v41 trace that plays it onto another player's identity records a host v42 does
not ask for. Under v41 Crossbones (04058, 04059, 04060) has a Weapon
attachment only when a Weapon in play is attached to him (rr:attach-to.1), so a
v40 trace in which a Weapon lay on him as a boost card records attacks with
piercing that v41 does not give. Under v39 a triggered ability that answers "the villain"
attacking, scheming or turning a boost card faceup (01001a, 01085, 04004,
05014, 10016) answers only the active villain (`pack:mc03:new-rules`), so a
v38 Wrecking Crew trace in which another villain acts records an opportunity
v39 no longer offers; the villain an occurrence means is the one active when
it began, though the counter moves before it ends. A trigger that filters a participant by title or trait
reads what the occurrence captured as its window opened, and not the copy of a
card that has since left play (rr:leaves-play.1). Under v38 a printed search is one take that asks among
several matches, takes a single match unasked, and shuffles each deck it
searched once its ability completes (rr:search.1, rr:search.3), so a v37 trace
in which Goblin Thrall (02017a) setup, The Red House (04128a) setup, or a
search by 04028, 04034, 04122, 09006 or 11029 resolves records prompts and
random draws v38 no longer produces. An ability known to do nothing is not
offered (ruling 342e7b62e13a6806): a repeat known to repeat nothing, an effect
known to do nothing once its cost is paid, and text after "then" judged on the
board the text before it leaves, so a v37 trace that offers one records a
prompt v38 no longer produces. A reference to the villain made while several
villains are in play with none active raises instead of naming the first. Under
v37 an event played by a scoped play, such as Chaos
Magic (15003) playing a card ignoring its resource cost, plays through its
ordinary Action: the offer carries the Action's price and arrow-cost targets,
the arrow cost is paid, and an event whose Action cannot be initiated or paid
is not offered (rr:ignore.1, rr:cost.5). A v36 trace in which Chaos Magic offers
an arrow-cost event, such as Strength In Numbers (03017) or Earth's Mightiest
Heroes (04022), records a prompt v37 no longer produces, and a Chaos Magic
whose only offers were events it cannot play is no longer offered. An event whose cost defines X
played ignoring its resource cost raises. A scoped play that may be declined
names its decline "Play no card". Under v36 damage that an enemy attack or a player's attack deals
adds the engine's `WhenAttackDealtDamage` condition to that attack's occurrence
(Power Stone, 16149), and a response window names its occurrence's conditions, so a
v35 trace with a response prompt after a damaging attack records a prompt label v36 no
longer produces. Under v35 a turn-action event whose effect depends on the
declared payment offers the declaration it requires: when every payment that
leaves the event something to do declares the same resources, the offer's cost
carries that requirement (rr:initiating-abilities.step.5, rr:event.3). A v34
trace in which Tackle (05015) or Concussive Blow (05031) is offered against a
stalwart enemy records a prompt whose cost v35 no longer produces, and a
non-physical declaration v34 accepted for the offer and then refused is now
rejected as an invalid payment. Under v35 a boost card's faceup occurrence also
carries the `WhenBoostIconsCounted` condition, and a hero's thwart that removes
a scheme's last threat adds `WhenHeroThwartRemovesAllThreat` to its occurrence,
so a v34 trace with such an interrupt or response window, such as one offering
Preemptive Strike (05014), Attacrobatics (08006), Target Acquired (08024) or
Foiled! (09038), records a prompt label v35 no longer produces; outcomes are
unchanged. Under v34 a player identity that deals excess damage to an
enemy (rr:excess-damage) adds the engine's `WhenExcessDamageDealt` condition to
that damage's occurrence, and a response window names its occurrence's
conditions, so a v33 trace with a response prompt after excess damage records a
prompt label v34 no longer produces. Under v34 an attack whose damage an
attack-wide prevention removes entirely -- Temporal Shield (11014) or
Photographic Reflexes (04104) -- still deals that damage (rr:prevent.1.3;
rulings 70423690d446327f and 05670207b5acc4d9), so a v33 trace in which Into the
Fray (13013, 16042) attacks such an enemy removes threat v33 did not remove.
Under v33 a tough status card leaves no damage for an
interrupt to "would take" damage, because rr:damage applies tough status cards
(step 2) before those abilities (step 3), and a piercing enemy attack discards
that tough status card before its damage window opens (rr:piercing.1). A v32
trace in which Backflip (01003), or another such interrupt, is offered while its
hero holds a tough status card records a prompt v33 no longer produces, and one
in which Crossbones' Armor (04065) or Norman Osborn (02001a–02003a) absorbs
damage a tough status card prevents resolves differently. Under v32 an ability that must shuffle at least one card
from its player's discard pile is not offered when no discarded card qualifies
(rr:initiating-abilities.step.2). A v31 trace in which Ancestral Knowledge
(01042) is offered while its player's discard pile is empty records a prompt v32
no longer produces. Under v31 a piercing attack on a character that cannot
take damage leaves its tough status card, because the attack deals it no
damage (rr:piercing.2; ruling 76a9465df95e739c). A v30 trace in which Black
Knight (04012) attacks a Tough Red Skull while The Red House (04139) is in play,
or a piercing attack reaches Ultron III or Madame Hydra under their own
prohibition, resolves differently. Under v30 an enemy a begun player attack
reaches after its initiation -- the enemy Giant Stomp (12003) or Melee (05030) chooses for its
later damage -- is announced by a `LateAttackRecipient` step before that damage,
and an attack-initiated interrupt keyed to the attacked enemy answers each
recipient an attack declares, as Shield Toss's (rr:attack-player-ability-type.5).
A v29 trace in which such an enemy carries Temporal Shield or Photographic
Reflexes resolves differently, and every late recipient adds a step and its
windows to the event order. Replay v29 covered the Ant-Man delivery's persisted
prompt facts and existing-card resolution order; see
[replay evidence](content/ant-man-replay-v29.md).
