# AgendaE1: agenda stages, Then insertion and invocation suspension

This is the E1 spike model for MARVEL-928, part of epic MARVEL-927. It sits in
`models/tla/agenda/` for now. MARVEL-929 owns the final `models/tla/` layout,
the pinned toolchain and the check script, and will move this model into them.
Nothing runs it in CI, and no build or test depends on Java.

The model is a bounded abstraction of `Agenda.cs`, `AgendaAdvancement.cs`,
`AgendaContinuationScheduling.cs` and `AbilityExecutions.cs` at 88c1c09e. It is
not rule authority. A rule id in it names the clause the C# already cites.

## Running it

Run it by hand from this directory, with one worker:

```sh
java -cp tla2tools.jar tlc2.TLC -workers 1 -config AgendaE1.cfg AgendaE1.tla
```

| Config | Expect |
|---|---|
| `AgendaE1.cfg` | No error. 24,416 distinct states, depth 35. |
| `AgendaE1_faultA.cfg` | `NoAdvanceWhileOwnedWorkWaits` is violated (7 states). |
| `AgendaE1_faultB.cfg` | `StageOrder` is violated (9 states). |

Do not pass `-deadlock`: that flag turns deadlock checking **off**. The model
relies on deadlock checking, because a state where the agenda is not empty and
no action is enabled is a state where the engine would throw.

The spike used Temurin JRE 21.0.13.1+2 and the `tla2tools.jar` asset of the
GitHub release `v1.8.0`, which reported itself as TLC2 2026.12.01.164731
(rev faafd17). That release asset is rebuilt in place, so pin the jar by
SHA-256, not by tag:
`607ef32cc10405104aecbec6c985e867115baa2f2825b55be52a133a423c1ef1`.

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
