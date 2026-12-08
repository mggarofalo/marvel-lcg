# Ledger models: history, checkpoint and commit

Three bounded abstractions of the session ledger in
[docs/session-ledger.md](../../../docs/session-ledger.md). None is rule
authority: the rulebook says nothing about save files, so every property here
checks one of the ledger's own choices. The properties, the C# guarding each
and the expected results are in [the models README](../README.md); run them
with `pwsh tools/tla-check.ps1 -Model LedgerHistory` (or `LedgerCheckpoint`,
`LedgerCommit`).

| Model | Config | What it checks |
|---|---|---|
| `LedgerHistory` | `LedgerHistory.cfg` | the history algebra: new decisions, undo, redo, reorder, the frontier and stale revisions |
| | `LedgerHistory_faultF.cfg` | seeded fault (f): undo skips the frontier guard |
| `LedgerCheckpoint` | `LedgerCheckpoint.cfg` | the replay checkpoint, and that hiding it leaves `LedgerHistory` exactly |
| | `LedgerCheckpoint_faultK.cfg` | seeded fault (k): a failed candidate keeps the checkpoint it changed |
| `LedgerCommit` | `LedgerCommit.cfg` | `SessionTransaction` and the generation commit, with crashes and restarts |
| | `LedgerCommit_faultM.cfg` | seeded fault (m): the manifest moves before the authority file |
| `LedgerTraces` | `LedgerTraces.export.cfg` | not a check: prints the [ledger conformance traces](../../../tests/Marvel.Server.Tests/Ledger/Traces/README.md) |

## The game is an opaque step

The game is a deterministic `Step(state, decision)` the models never look
inside. A game value is the sequence of decisions folded into it, so two games
are equal exactly when they folded the same decisions, and "a fresh replay of
the active prefix" is that fold. Everything the real game decides is a
nondeterministic choice: whether a replay or a candidate is legal, whether a
decision completes its unit, which turn a new root belongs to, and whether a
decision draws, reveals or consumes randomness.

A refusal the C# returns before any replay (`stale_history`, `history_direction`,
`history_open`, `history_authority`, `history_frontier`, `reorder_kind`) is a
guard, checked in the C#'s order so the model gives the same outcome. A
refusal from replay or persistence is the nondeterministic outcome `failed`.

## Bounds

| Model | Bounds | Clean run |
|---|---|---|
| `LedgerHistory` | 2 seats, 4 units, 2 decisions per unit, 2 turns, 8 accepted mutations | 274,077 distinct states, depth 9, about 40 s |
| `LedgerCheckpoint` | 2 seats, 3 units, 2 decisions per unit, 2 turns, 5 accepted mutations; attaches and restarts unbounded | 15,637 distinct states, depth 7, about 15 s |
| `LedgerCommit` | 3 generations, the opening one included; 2 crashes | 2,269 distinct states, depth 25, about 2 s |

The issue asked for 5 units and 8 requests. Five units at 8 mutations ran for
more than ten minutes, which the CI job cannot afford, so `LedgerHistory` stops
at four. `LedgerCheckpoint` is smaller again because checking the refinement
evaluates `LedgerHistory`'s whole next-state relation on every step; its own
steps are `LedgerHistory`'s with the checkpoint added, so the larger
`LedgerHistory` run covers the history they share. Every refused request
counts against nothing: the bound is on accepted mutations, and requests may
be refused at any point.

Three reductions keep the search small without hiding a reachable outcome:

- **The configurations fingerprint a view.** Nothing reads the newest
  request's record unprimed, and the revision is read only by the bound and by
  `RevisionAdvancesExactlyOnce`, which is checked on every step. TLC searches
  breadth first and every step that changes the view advances the revision,
  so the first state found with a view has the fewest mutations behind it and
  the most bound left. `LedgerCheckpoint` keeps the revision in its view: a
  failed decision, an attach and a restart change the checkpoint without
  advancing the revision, so that argument does not hold there.
- **A reorder offers the two rotations of each range** (a swap when the range
  holds two units). The guards read the range, never the order inside it.
- **A reorder re-derives at most one exposure**, the last in the rewritten
  range. Only that one sets the frontier, and nothing reads an exposure at or
  below the frontier.

## How the C# maps onto the models

- **`LedgerHistory`**: a unit is `[id, seats, turn, steps, exposes, complete]`.
  `seats` is every seat that submitted one of its decisions, which is what
  `AuthorizedSessionProjector.EditableBy` reads. A stale request carries
  `fresh = FALSE`; any wrong revision is refused the same way. Unit ids only
  tell the fold's decisions apart, so the smallest free one is reused.
- **`LedgerCheckpoint`** extends `LedgerHistory`. `ReplayCheckpoint.Continues`
  is an identity check and every publish makes a new save object, so a
  checkpoint answers only until the next publish; after that it is the same as
  none, and the model keeps only one that answers. A candidate built on the
  checkpoint commits only when the live game reproduces it
  (`EngineHostResolution.AdvancePublished`), which with a deterministic step
  means the checkpoint's game is the live game.
- **`LedgerCommit`** follows one session's storage directory. A generation is
  a number, as the C# names one by a fresh random id. Each `MoveDurably` is
  one step, durable once it returns; a crash leaves the files as they are.
  Restart loads what the manifest names, withholds it if either file is
  missing, and does not publish a retired save
  (`EngineHostLifecycle.cs:85`).

## What they leave out

- the content of a save, the response projection and the prompt;
- roles: only `turn_action` units may be reordered, and the model lets any
  unit be, which can only make it refuse less;
- the terminal unit, after which nothing more is decided;
- seat lifecycle commands other than an owner `close`, and `attach`'s and
  `withdraw`'s own authority generations (`LedgerCommit` commits any change
  the same way);
- several sessions, which share no files;
- `RemoveObsoleteGenerationsBestEffort`, which keeps the current and previous
  generations and runs after the commit point;
- a live game that cannot be restored after a failed decision, which freezes
  the session the way an uncertain commit does.

## What the run found

No defect. Within the bounds every property holds, both clean `LedgerHistory`
and `LedgerCheckpoint` configurations reach no stuck state, and each seeded
fault gives its counterexample: (f) in 3 states (a decision that exposes,
then an undo past it), (k) in 3 (an accepted decision, then a failed one that
keeps the changed checkpoint) and (m) in 7 (the manifest names a generation
whose authority file is not yet in place).

Five things are worth knowing:

- **The transaction's steps 7 and 8 described one save file.** The store
  writes a generation of two files and then moves the manifest, which is the
  commit point. The documentation now lists those steps.

- **An open unit is always the last unit in the save.** The documentation
  and `SessionSaveValidation.RequireOpenUnit` allow an open last active unit
  followed by a redo suffix; the history algebra never writes one, because the
  decision that opens a unit first drops the suffix. The documentation now
  says so.
- **A reorder can move the frontier forward into the range it rewrote.**
  `SessionHistoryRewrite.Rewrite` derives every rewritten unit's exposures
  again, so a new order that draws or consumes randomness advances the
  frontier. It never retreats. The documentation now says so.
- **A wrong checkpoint could only refuse a decision, never commit one.**
  `AdvancePublished` makes the live game reproduce the candidate, and failing
  that a fresh replay of the proposed save, before anything is projected or
  committed. So `ContinuesOnlyExactSave` is what keeps decisions from failing
  spuriously; the verification behind it is what keeps a wrong one out of the
  save. Seeded fault (k) is caught by the invariant, not by a bad commit.
- **Redo's frontier check never refuses.** A redo target is past the cursor,
  and the cursor is never below the frontier (`CursorNeverBelowFrontier`).

## Conformance traces

`LedgerTraces` runs `LedgerHistory`'s accepted requests, narrowed to what one
fixed scenario realizes, and prints each request sequence it reaches with the
refusals the model offers along the way. `pwsh tools/ledger-traces.ps1` keeps
the sequences no other extends as a Generated dataset, and
`LedgerConformanceTests` replays each one through a public `EngineHost`,
comparing the outcome, revision, cursor, frontier and unit statuses after
every request. That ties the model to the C# it abstracts: a guard that
drifts from the model fails the theory, where the property map above would
only go stale. `TracesRefineHistory` checks that every accepted step is a
`LedgerHistory` step. The export configuration is not one `tla-check.ps1`
runs; `ledger-traces.ps1 -Check` runs it once in CI. The bounds, narrowings
and format are in the
[dataset's README](../../../tests/Marvel.Server.Tests/Ledger/Traces/README.md).
