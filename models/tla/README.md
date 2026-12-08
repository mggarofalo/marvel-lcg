# TLA+ models

Bounded TLA+ models of engine machinery whose correctness depends on ordering:
the agenda, ability suspension, and the session ledger's history and persistence.
TLC checks each one exhaustively within its bounds. What that proves, and what
it cannot, is in [docs/model-checking.md](../../docs/model-checking.md). A
model is never rule authority; the Rules Reference is.

Nothing here is on a game path. `LedgerTraces` generates the ledger
conformance traces a test reads, and only `tools/tla-check*.ps1` and
`tools/ledger-traces.ps1` need Java.

## Layout

```
models/tla/
  toolchain.lock          the pinned tla2tools.jar and JRE
  <area>/<Model>.tla      one model
  <area>/<Model>.cfg      its clean configuration
  <area>/<Model>_*.cfg    seeded-fault configurations, which must fail, or
                          a further clean configuration at other bounds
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
| [`AgendaE3`](agenda/README.md#agendae3-execution-ownership-and-completion) | Continuations and permits, response boundaries, deferred activations, `ByDependencies`, cancellation, abandonment, the would-defeat batch | 3,900,445 distinct states, depth 82; liveness 25,811, depth 65 |
| [`LedgerHistory`](ledger/README.md) | Session history: new decisions, undo, redo, reorder, the information frontier, stale revisions | 274,077 distinct states, depth 9 |
| [`LedgerCheckpoint`](ledger/README.md) | The verified replay checkpoint, refining `LedgerHistory` | 15,637 distinct states, depth 7 |
| [`LedgerCommit`](ledger/README.md) | `SessionTransaction` and the generation commit, with crashes and restart | 2,269 distinct states, depth 25 |

## Properties and the C# that guards them

Line numbers were checked at commit `2ccf31a6` for `AgendaE1`, `9c8931fe`
for `AgendaE3` and `c9603bd3` for the ledger models. When you change a guard, update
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
| `CompletionPropagates` | `AgendaE3` | `CompleteOwnedInvocation` and `ReadyToComplete` ([AbilityExecutions.cs:270](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L270), [AbilityExecution.cs:42](../../src/Marvel.Rules/Play/AbilityExecution.cs#L42)) | none; the engine's choice | `AgendaE3_faultC`: ignore unfinished children |
| `ChildExtendsAfterParentSuspends` | `AgendaE3` | `Register` owns new work by the running invocation or the procedure's owner ([AbilityExecutions.cs:196](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L196)) | none; the engine's choice | — |
| `ResponsesAfterOwnedDescendants` | `AgendaE3` | `WindowPrerequisites` in `ByDependencies` ([AbilityExecutions.cs:230](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L230), [AbilityWorkOrdering.cs:43](../../src/Marvel.Rules/Play/AbilityWorkOrdering.cs#L43)); `PositionOwnedWork` ([AbilityExecutions.cs:212](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L212)) | `rr:initiating-abilities.2` | — |
| `DeferredActivationStaysBehind` | `AgendaE3` | `DeferActivation` and the deferred skips in `PositionOwnedWork`, `WaitsNow` and `AbilityOwnedWork` ([AbilityExecutions.cs:190](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L190), [:214](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L214)) | `rr:activation.7`, `rr:activation.8` | `AgendaE3_faultD`: skip `DeferActivation` |
| `ContinuationPermitSingleUse` | `AgendaE3` | `Resume` consumes the permit ([AbilityExecutions.cs:146](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L146)) | `rr:triggering-condition.1` | — |
| `NoDependencyCycle` | `AgendaE3` | `ByDependencies` throws on a cycle ([AbilityWorkOrdering.cs:26](../../src/Marvel.Rules/Play/AbilityWorkOrdering.cs#L26)) | none; the engine's choice | — |
| `WouldInterruptsFirst` | `AgendaE3` | `EnterProcedure`'s `CompletionPrerequisite` check ([AbilityExecutions.cs:20](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L20)); `DefeatScheduling.Finalize` ([DefeatScheduling.cs:9](../../src/Marvel.Rules/Play/DefeatScheduling.cs#L9)) | `rr:would`, `rr:interrupt` | `AgendaE3_faultE`: skip the prerequisite check |
| `NoDiscardedContinuation` | `AgendaE3` | as for `AgendaE1` | none; the engine's choice | — |
| `AbandonClears` | `AgendaE3` | `Agenda.Abandon` ([AgendaAdvancement.cs:201](../../src/Marvel.Rules/Play/AgendaAdvancement.cs#L201)) and `AbilityExecutions.Abandon` ([AbilityExecutions.cs:298](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L298)) | `rr:winning-the-game` | — |
| `CancelNeverCompletesParent` | `AgendaE3` | `Removed` refuses an unconsumed permit and completes only a `Completing` owner ([AbilityExecutions.cs:258](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L258)) | `rr:consequential-damage.2` | `AgendaE3_faultC` also breaks it through a cancel |
| `SuspendedOwnsPermit` | `AgendaE3` | `Suspend` requires an unconsumed permit ([AbilityExecutions.cs:169](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L169)) | none; the engine's choice | `AgendaE3_faultF`: suspend with only owned work |
| `SuspendedResolves` (liveness) | `AgendaE3` | `Resume`'s guards ([AbilityExecutions.cs:146](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L146)) and `Suspend`'s permit check ([:169](../../src/Marvel.Rules/Play/AbilityExecutions.cs#L169)) | none; the engine's choice | — |
| deadlock freedom | `AgendaE3` | every guard the model encodes as a disabled action | none; the engine's choice | — |
| `ReplayEquivalence` | `LedgerHistory` | `Append` keeps the active prefix and extends or opens the last unit ([EngineHostLifecycle.cs:140](../../src/Marvel.Server/EngineHostLifecycle.cs#L140)); undo and redo replay to the target ([EngineHostHistory.cs:47](../../src/Marvel.Server/EngineHostHistory.cs#L47)); reorder replays the rewritten prefix ([EngineHostHistory.cs:153](../../src/Marvel.Server/EngineHostHistory.cs#L153)) | none; the ledger's choice | — |
| `RevisionAdvancesExactlyOnce` | `LedgerHistory` | each accepted proposal is `Revision + 1` ([EngineHostLifecycle.cs:180](../../src/Marvel.Server/EngineHostLifecycle.cs#L180), [EngineHostHistory.cs:51](../../src/Marvel.Server/EngineHostHistory.cs#L51), [EngineHostHistory.cs:158](../../src/Marvel.Server/EngineHostHistory.cs#L158)) | none; the ledger's choice | — |
| `StaleRejected` | `LedgerHistory` | the `ExpectedRevision` check comes first ([EngineHostResolution.cs:40](../../src/Marvel.Server/EngineHostResolution.cs#L40), [EngineHostHistory.cs:98](../../src/Marvel.Server/EngineHostHistory.cs#L98), [EngineHostHistory.cs:231](../../src/Marvel.Server/EngineHostHistory.cs#L231)) | none; the ledger's choice | — |
| `RefusalChangesNothing` | `LedgerHistory` | `SessionTransaction` publishes only after commit ([SessionTransaction.cs:32](../../src/Marvel.Server/SessionTransaction.cs#L32)) | none; the ledger's choice | — |
| `NoEditWhileOpen` | `LedgerHistory` | `history_open` ([EngineHostHistory.cs:104](../../src/Marvel.Server/EngineHostHistory.cs#L104), [EngineHostHistory.cs:212](../../src/Marvel.Server/EngineHostHistory.cs#L212)) | none; the ledger's choice | — |
| `OnlyLastActiveUnitOpen`, `RedoSuffixComplete` | `LedgerHistory` | `Append` drops the redo suffix before opening a unit ([EngineHostLifecycle.cs:140](../../src/Marvel.Server/EngineHostLifecycle.cs#L140)); `RequireOpenUnit` ([SessionSaveValidation.cs:155](../../src/Marvel.Session/SessionSaveValidation.cs#L155)) | none; the ledger's choice | — |
| `NewDecisionClearsRedo` | `LedgerHistory` | `Append` keeps `Units.Take(Cursor)` ([EngineHostLifecycle.cs:140](../../src/Marvel.Server/EngineHostLifecycle.cs#L140)) | none; the ledger's choice | — |
| `ReorderClearsRedo` | `LedgerHistory` | `Units = trace.Units`, the active prefix only ([EngineHostHistory.cs:164](../../src/Marvel.Server/EngineHostHistory.cs#L164)) | none; the ledger's choice | — |
| `FrontierNeverRetreats`, `CursorNeverBelowFrontier` | `LedgerHistory` | `history_frontier` ([EngineHostHistory.cs:113](../../src/Marvel.Server/EngineHostHistory.cs#L113), [EngineHostHistory.cs:218](../../src/Marvel.Server/EngineHostHistory.cs#L218)); `Append` only raises the frontier ([EngineHostLifecycle.cs:182](../../src/Marvel.Server/EngineHostLifecycle.cs#L182)) | none; the ledger's choice | `LedgerHistory_faultF`: undo skips the frontier guard |
| `NoExposureBeyondFrontier`, `FrontierIsLastExposure` | `LedgerHistory` | `RequireHistoryShape` ([SessionSaveValidation.cs:149](../../src/Marvel.Session/SessionSaveValidation.cs#L149)); `RequireReplayFrontier` ([SessionReplayVerification.cs:261](../../src/Marvel.Session/SessionReplayVerification.cs#L261)); `Rewrite` recomputes it ([SessionHistoryRewrite.cs:41](../../src/Marvel.Session/SessionHistoryRewrite.cs#L41)) | none; the ledger's choice | — |
| `ReorderIsSameSeatSameTurnPermutationAfterFrontier` | `LedgerHistory` | `ReorderShapeUnavailable` and `ReorderUnavailable` ([EngineHostHistory.cs:226](../../src/Marvel.Server/EngineHostHistory.cs#L226), [EngineHostHistory.cs:207](../../src/Marvel.Server/EngineHostHistory.cs#L207)); `RequireRewriteOrder` ([SessionHistoryRewrite.cs:48](../../src/Marvel.Session/SessionHistoryRewrite.cs#L48)) | none; the ledger's choice | — |
| `CheckpointRefinesReplay` | `LedgerCheckpoint` | the checkpoint is read only by `BeginCandidate` ([SessionReplay.cs:37](../../src/Marvel.Session/SessionReplay.cs#L37)) and a candidate commits only when the live game reproduces it ([EngineHostResolution.cs:176](../../src/Marvel.Server/EngineHostResolution.cs#L176)) | none; the ledger's choice | — |
| `ContinuesOnlyExactSave` | `LedgerCheckpoint` | `Continues` is an identity check ([ReplayCheckpoint.cs:44](../../src/Marvel.Session/ReplayCheckpoint.cs#L44)) | none; the ledger's choice | `LedgerCheckpoint_faultK`: no `TakeCheckpoint` |
| `UsedOnce`, `FailedCandidateLeavesNoCheckpoint` | `LedgerCheckpoint` | `TakeCheckpoint` ([EngineHostResolution.cs:111](../../src/Marvel.Server/EngineHostResolution.cs#L111), [HostedSession.cs:61](../../src/Marvel.Server/HostedSession.cs#L61)) | none; the ledger's choice | `LedgerCheckpoint_faultK` |
| `EditOrLoadDropsCheckpoint` | `LedgerCheckpoint` | `Publish` without a checkpoint ([HostedSession.cs:35](../../src/Marvel.Server/HostedSession.cs#L35)) | none; the ledger's choice | — |
| `AckImpliesDurable` | `LedgerCommit` | commit before publish and response ([SessionTransaction.cs:33](../../src/Marvel.Server/SessionTransaction.cs#L33)) | none; the ledger's choice | — |
| `RecoveryIsOldOrNew` | `LedgerCommit` | session file, then authority file, then the manifest ([FileSessionStore.cs:198](../../src/Marvel.Server/FileSessionStore.cs#L198)–[:212](../../src/Marvel.Server/FileSessionStore.cs#L212)); `Load` reads what the manifest names ([FileSessionStore.cs:61](../../src/Marvel.Server/FileSessionStore.cs#L61)) | none; the ledger's choice | `LedgerCommit_faultM`: the manifest moves before the authority file |
| `FailureLeavesLiveUnchanged`, `UncertainOnlyFreezes` | `LedgerCommit` | `PublishManifest` reports a moved source as uncertain ([FileSessionStore.cs:224](../../src/Marvel.Server/FileSessionStore.cs#L224)); `RequireRecovery` ([HostedSession.cs:76](../../src/Marvel.Server/HostedSession.cs#L76)) | none; the ledger's choice | — |
| `RetiredNeverRepublished` | `LedgerCommit` | restart restores only active saves ([EngineHostLifecycle.cs:85](../../src/Marvel.Server/EngineHostLifecycle.cs#L85)) | none; the ledger's choice | — |
