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
