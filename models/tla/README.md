# TLA+ models

Bounded TLA+ models of engine machinery whose correctness depends on ordering:
the agenda, ability suspension, and later the session history and persistence.
TLC checks each one exhaustively within its bounds. What that proves, and what
it cannot, is in [docs/model-checking.md](../../docs/model-checking.md). A
model is never rule authority; the Rules Reference is.

Nothing here is on a game, test or dataset path, and nothing outside this
directory and `tools/tla-check*.ps1` needs Java.

## Layout

```
models/tla/
  toolchain.lock          the pinned tla2tools.jar and JRE
  <area>/<Model>.tla      one model
  <area>/<Model>.cfg      its clean configuration
  <area>/<Model>_*.cfg    seeded-fault configurations, which must fail
  <area>/README.md        its abstraction, bounds and omissions
```

Every `.cfg` holds the model's bounds as `CONSTANTS` and exactly one
expectation comment, which the check script holds TLC to:

```
\* expect: pass distinct=<distinct states> depth=<depth>
\* expect: violates <Property> trace=<states in the counterexample>
```

A clean configuration must finish with no error at exactly that state count
and depth, so a model that silently checks less fails. A seeded-fault
configuration re-enables one bug the C# guards against and must produce
exactly that counterexample, so a property that silently stops biting fails.

## Running

```sh
pwsh tools/tla-check.ps1 -Model AgendaE1
pwsh tools/tla-check.ps1 -All
pwsh tools/tla-check-tests.ps1     # proves the script fails when it should
```

You need a JRE matching `toolchain.lock` (`-Java <path>`, `JAVA_HOME`, or
`java` on PATH). The first run downloads the jar into a per-user cache
(`-Cache` overrides it); every run verifies its SHA-256, and a mismatch fails
the run. TLC runs with one worker and its metadata in a temporary directory.
Never pass `-deadlock`: it turns deadlock checking *off*, and the models
encode an engine exception as a deadlock.

## Models

| Model | Area | Clean run |
|---|---|---|
| [`AgendaE1`](agenda/README.md) | Agenda stages, `Then` insertion, invocation suspension | 24,416 distinct states, depth 35 |

## Properties and the C# that guards them

Line numbers were checked at commit `2ccf31a6`. When you change a guard, update
its row and the comment in the model that cites it, then rerun the model.

| Property | Model | Guard in C# | Rule | Seeded fault |
|---|---|---|---|---|
| `StageOrder` | `AgendaE1` | `AgendaAdvancement.Applied` advances the exact frame ([AgendaAdvancement.cs:114](../../src/Marvel.Rules/Play/AgendaAdvancement.cs#L114)); the question path does so only for steps in `QuestionAdvancesByIdentity` ([Sequence.cs:230-234](../../src/Marvel.Rules/Play/Sequence.cs#L230-L234)) | `rr:ability.step.2`–`.step.4` | `AgendaE1_faultB`: advance by occurrence |
| `StageForward` | `AgendaE1` | `Advance` only moves Interrupts → Apply → Responses, or removes ([AgendaAdvancement.cs:13](../../src/Marvel.Rules/Play/AgendaAdvancement.cs#L13), [:42](../../src/Marvel.Rules/Play/AgendaAdvancement.cs#L42), [:81](../../src/Marvel.Rules/Play/AgendaAdvancement.cs#L81)) | `rr:ability.step.2`–`.step.4` | — |
| `NoAdvanceWhileOwnedWorkWaits` | `AgendaE1` | `RequireAdvance` ([AbilityExecutions.cs:252](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L252)) | none; the engine's choice | `AgendaE1_faultA`: skip `RequireAdvance` |
| `NoDiscardedContinuation` | `AgendaE1` | `Removed` refuses an unconsumed permit ([AbilityExecutions.cs:261](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L261)) | none; the engine's choice | — |
| `ThenFifo` | `AgendaE1` | `Agenda.Then` ([Agenda.cs:267](../../src/Marvel.Rules/Play/Agenda.cs#L267)); `Now` resets `scheduled` ([AgendaActivationScheduling.cs:122-124](../../src/Marvel.Rules/Play/AgendaActivationScheduling.cs#L122-L124)) | `rr:villain-phase.step.3` before `.step.4` | — |
| `OncePerOccurrence` | `AgendaE1` | `Agenda.Occurrence` is made once per scheduled step ([Agenda.cs:111](../../src/Marvel.Rules/Play/Agenda.cs#L111)) | `rr:triggering-condition.1` | — |
| deadlock freedom | `AgendaE1` | every `InvalidOperationException` guard the model encodes as a disabled action | none; the engine's choice | — |
