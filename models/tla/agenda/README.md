# AgendaE1: agenda stages, Then insertion and invocation suspension

A bounded abstraction of `Agenda.cs`, `AgendaAdvancement.cs`,
`AgendaContinuationScheduling.cs` and `AbilityExecutions.cs`. It is not rule
authority. A rule id in it names the clause the C# already cites. Its
properties, the C# guarding each and the expected results are in
[the models README](../README.md); run it with
`pwsh tools/tla-check.ps1 -Model AgendaE1`.

| Config | Seeded fault |
|---|---|
| `AgendaE1.cfg` | none |
| `AgendaE1_faultA.cfg` | (a) `RequireAdvance` is skipped |
| `AgendaE1_faultB.cfg` | (b) `Applied` advances by occurrence, not by frame |

The model relies on deadlock checking: a state where the agenda is not empty
and no action is enabled is a state where the engine would throw.

## Bounds

At most 3 frames on the agenda at once (`MaxLive`), 2 invocations, nesting
depth 2 and 4 card-effect decisions. Frame ids are never reused, as in the C#;
`MaxIds = 5` caps how many are ever allocated.

## How the C# maps onto the model

- **A throw is a disabled action.** `RequireAdvance`, `Removed`'s permit guard
  and `Resume`'s dependency check are enabling conditions, not assertions.
- **One engine entry is one `pc` cycle.** A `Work` or `Answer` call on the head
  runs as `body`, then `post` (BeforeResponses or not), then `settle` (Applied,
  or the question path's `Advance(occurrence)`). Nothing else is enabled during
  the cycle, so splitting it adds no interleaving.
- **A card effect is a nondeterministic choice.** Within an entry, each effect
  is a Then, a Now, a continuation (which suspends the invocation), or a
  consequential-damage cancel.
- **`Agenda.items` is a sequence of frame ids.** Every other piece of state is
  a function from frame id or invocation id. No C# record is reproduced.

## What it leaves out

The model omits these on purpose:

- deferred activations;
- response boundaries;
- completion obligations;
- activation scheduling;
- Kang transitions;
- `BeforeOwnerAfterContinuations`;
- `AfterRunningAbility`;
- the whole-agenda `ByDependencies` reorder in `ProcedureScope.Dispose`.

The model already places each continuation after its dependencies, so leaving
out that last reorder changes nothing here.

It also relies on two assumptions:

- **The question path never runs after a continuation is registered.**
  `Sequence.AnswerAgendaStep` advances by occurrence alone unless the step is
  listed in `QuestionAdvancesByIdentity`. The model assumes that list covers
  every step whose entry can suspend. The model cannot check that, because the
  list is a set of step kinds.
- **A cancel removes an unowned, unstarted procedure child other than the
  running frame.** That matches the two call sites in `BasicPowerResolution.cs`.

# AgendaE3: execution ownership and completion

A bounded abstraction of the ownership design in
[docs/timing.md](../../../docs/timing.md#execution-ownership-and-completion):
`AbilityExecutions.cs`, `AbilityExecution.cs`, `AbilityOwnedWork.cs`,
`AbilityWorkOrdering.cs`, `AgendaContinuationScheduling.cs`,
`ResponseContinuationScheduling.cs`, `AgendaActivationScheduling.cs`,
`AgendaAdvancement.cs`, `DefeatInterruption.cs` and `DefeatScheduling.cs`. It
is a separate model, not an extension of AgendaE1: E1 checks stage order and
`Then` insertion, and E3 takes those as given and checks the invocation tree,
continuation permits and the two ordering passes. Run it with
`pwsh tools/tla-check.ps1 -Model AgendaE3`.

| Config | What it checks |
|---|---|
| `AgendaE3.cfg` | every invariant and `CancelNeverCompletesParent`, at the full bounds |
| `AgendaE3_liveness.cfg` | `SuspendedResolves`, at three decisions |
| `AgendaE3_faultC.cfg` | seeded fault (c): `ReadyToComplete` ignores unfinished children |
| `AgendaE3_faultD.cfg` | seeded fault (d): `DeferActivation` is skipped |
| `AgendaE3_faultE.cfg` | seeded fault (e): `EnterProcedure` skips the `CompletionPrerequisite` check |
| `AgendaE3_faultF.cfg` | seeded fault (f): a caller suspends with only plain owned work, and `Suspend` asks only for some owned frame |

## Bounds

At most 5 frames on the agenda at once (`MaxLive`), 8 frame ids ever
allocated, 3 invocations, 2 enemy activations and scheduling depth 3. The
clean run and the seeded faults allow 5 card-effect decisions; the liveness
run allows 3.

The issue asked for 4 frames. Four cannot hold the case `rr:activation.8` is
about: the enclosing activation's root and completion sentinel, the nested
activation's root and sentinel, and the continuation waiting for it are five
frames. At four, a deferred activation is reachable only after its enclosing
root has left the agenda, and seeded fault (d) is not caught. So the bound is
five.

The smaller liveness bound keeps the CI job, which runs every model twice
(once directly, once inside `tla-check-tests.ps1`), inside its ten-minute
limit. Liveness at five decisions alone runs for more than ten minutes. Five
decisions are needed to reach a response at a character power's own window
that suspends while the power's invocation waits behind it.

## How the C# maps onto the model

- **A throw is a disabled action**, as in E1. `RequireAdvance`, `Removed`'s
  permit guard, `Resume`'s checks, `Suspend`'s permit check, `EnterProcedure`'s prerequisite check,
  `CompletionIndex` and `ContinueBeforeOwner` are enabling conditions.
  `ByDependencies` throwing on a cycle sets `cyc`, which
  `NoDependencyCycle` rejects.
- **One engine entry is one `pc` cycle**: `body`, then `position` each time an
  invocation stops, then `settle` (`Applied`), then `sort` (the
  `ProcedureScope.Dispose` reorder). The entry kinds are a window ability, an
  applying body (as a procedure or an invocation), and a `Resume` at a
  continuation or a character power step.
- **A card effect is a nondeterministic choice**: `Then`, `Now`, a
  continuation, a character power step (a non-plan step whose Apply resumes
  its invocation, as `CharacterAttackOperation` does), `AfterResponseWindow`
  with or without its consequential-damage prerequisite, scheduling an
  activation, a cancel, or a would-defeat batch.
- **Frame state is a set of functions from frame id; invocation state is a set
  of functions from invocation id.** `WaitsNow`, `All`, `Segment`,
  `WindowPrerequisites`, `ReadyToComplete` and `ByDependencies` are each one
  recursive operator over those functions.
- **Weak fairness is written without `ENABLED`.** Outside a deadlock, which TLC
  reports separately, only a terminal state has no step that changes the
  variables, so `[]<><<Next>>_vars \/ <>[]Terminal` is `WF_vars(Next)` here.
  TLC evaluates `ENABLED` on this model slowly enough to miss the time limit.

## What it leaves out

- completion obligations (`AbilityCompletionObligation`);
- the question path's `Advance(occurrence)`, which E1 covers;
- `BeforeResponses`, `AfterRunningAbility` and `BeforeOwnerAfterContinuations`;
- `EndActivationEarly` and the `queuedAfterActivation` chain beyond one
  nested activation;
- a would-defeat batch begun with an empty agenda (`DefeatScheduling` then
  adds the defeat at the end);
- `RejectUnstarted`, the abandonment of an invocation whose resolver threw.

## What it assumes

- **A cancel never targets a frame carrying an unconsumed permit.** `Removed`
  throws if one does. The callers cancel enemy activations, attack and scheme
  occurrences, replaced threat placements and consequential damage, none of
  which carries a permit.
- **A cancel never removes the frame a running would-defeat batch began
  under.** `DefeatScheduling.Finalize` puts the defeat before that frame and
  throws if it has gone. Nothing in scope cancels the head from inside a
  would-defeat interrupt, but nothing prevents it either.
- **Several plain continuations may be registered before one suspension**
  (`EachPlayerEffects`), but a character power step, a response boundary or
  an activation ends the segment.

## What the run found

No engine defect. Within the bounds every property holds and no state is
stuck. Three things are worth knowing:

- **`AbilityResponseBoundary.RequireFinished` never refuses anything here.**
  Removing it from `Resume` leaves the reachable state space identical. The
  continuation's permit already depends on the owner frame, so
  `ByDependencies` keeps the continuation behind the owner's response window.
  The check is defence in depth, not the guard that keeps the order.
- **`Suspend` needs an unconsumed continuation, not just owned work.** Owned
  work can all finish with nothing left to resume the invocation, which then
  either blocks its host at `RequireAdvance` or, if the host was cancelled,
  stays suspended for good. `Suspend` refuses an invocation whose permits are
  all consumed or absent, and `SuspendedOwnsPermit` checks the result; seeded
  fault (f) relaxes the check to any owned frame and breaks it. The clean run
  reaches the same states with the check as without it: no modelled caller
  suspends without a continuation.
- **`DefeatScheduling.Finalize` needs the frame the batch began under.** See
  the second assumption above.
