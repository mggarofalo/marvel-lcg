--------------------------- MODULE LedgerCheckpoint ---------------------------
\* LedgerHistory with the verified replay checkpoint: ReplayCheckpoint.cs,
\* HostedSession.TakeCheckpoint and Publish, SessionReplay.BeginCandidate and
\* EngineHostResolution.PublishVerified (file:line refs as of c9603bd3;
\* models/tla/README.md maps each property to its guard). The checkpoint is a
\* cache, so hiding it must leave LedgerHistory's behaviour exactly:
\* CheckpointRefinesReplay checks HistorySpec as a property of this Spec.
\*
\* ReplayCheckpoint.Continues is an identity check (ReplayCheckpoint.cs:44),
\* and every publish makes a new SessionSave object. So a checkpoint answers
\* the live save only from the publish that made it until the next publish;
\* after that it never answers again, which is the same as having none. The
\* model keeps only a checkpoint that still answers.
EXTENDS LedgerHistory

CONSTANTS FaultKeepCheckpointOnFailure  \* seeded fault (k): no TakeCheckpoint

VARIABLES
  checkpoint,  \* the checkpoint that answers the live save: [has, game]
  otherOp      \* what the newest step was besides a request: "none" | "attach" | "load"

vars == <<historyVars, checkpoint, otherOp>>
\* `otherOp` is read only primed. Unlike HistoryView this keeps the revision:
\* a failed decision, an attach and a restart change the checkpoint without
\* advancing it, so the first state found with a view need not have the most
\* bound left. An attach or a restart only drops the checkpoint, so neither
\* needs a bound.
CheckpointView == <<HistoryView, revision, checkpoint>>
None == [has |-> FALSE, game |-> <<>>]
Cp(g) == [has |-> TRUE, game |-> g]

Continues == checkpoint.has
\* SessionReplay.BeginCandidate (SessionReplay.cs:37): the checkpoint's game
\* when it answers this save, otherwise a fresh verifying replay of it.
Base == IF Continues THEN checkpoint.game ELSE Fold

\* The candidate is built on Base and the published game is the live game
\* advanced through the same decision. PublishVerified commits only when the
\* live game reproduces the candidate's derived records, or a fresh replay of
\* the proposed save does (EngineHostResolution.AdvancePublished); with a
\* deterministic Step either holds exactly when Base is the live game. The new
\* checkpoint is the candidate, for the save just committed.
CpResolveAccepted ==
  /\ ResolveAccepted
  /\ Base = game
  /\ checkpoint' = Cp(Append(Base, game'[Len(game')]))
  /\ otherOp' = "none"

\* A failed candidate took the checkpoint, and building on it changed its game.
\* Fault (k) leaves it in place, changed.
CpResolveFailed ==
  /\ ResolveFailed
  /\ checkpoint' = IF FaultKeepCheckpointOnFailure /\ Continues
                   THEN Cp(Append(checkpoint.game, <<0, 0>>))
                   ELSE None
  /\ otherOp' = "none"

\* An accepted history edit publishes with no checkpoint (HostedSession.Publish's
\* default), so the next decision replays from setup. A refused edit publishes
\* nothing.
CpEdit(op) ==
  /\ IF op = "reorder" THEN Reorder ELSE Move(op)
  /\ checkpoint' = IF last'.outcome = "ok" THEN None ELSE checkpoint
  /\ otherOp' = "none"

\* A stale request is refused before the checkpoint is taken
\* (EngineHostResolution.cs:40, :111).
CpStale(op) == Stale(op) /\ UNCHANGED checkpoint /\ otherOp' = "none"

\* A save-only publish (HostedSession.Publish(SessionSave), as an attach makes)
\* keeps the game and leaves the checkpoint in place, but the save is a new
\* object, so the checkpoint no longer answers.
Attach ==
  /\ otherOp' = "attach"
  /\ checkpoint' = None
  /\ UNCHANGED historyVars

\* A restart verifies the save from setup and publishes it with no checkpoint.
Load ==
  /\ otherOp' = "load"
  /\ checkpoint' = None
  /\ UNCHANGED historyVars

Init ==
  /\ HistoryInit
  /\ checkpoint = None /\ otherOp = "none"

Next ==
  \/ CpResolveAccepted \/ CpResolveFailed \/ CpStale("resolve")
  \/ CpEdit("undo") \/ CpStale("undo")
  \/ CpEdit("redo") \/ CpStale("redo")
  \/ CpEdit("reorder") \/ CpStale("reorder")
  \/ Attach \/ Load

Spec == Init /\ [][Next]_vars

-----------------------------------------------------------------------------

\* With the checkpoint hidden, the history behaves exactly as LedgerHistory.
CheckpointRefinesReplay == HistorySpec

\* A checkpoint that answers the live save holds exactly the game a fresh
\* replay of that save deals, so continuing from it is replaying it.
ContinuesOnlyExactSave == Continues => checkpoint.game = Fold

\* A decision constructs on a checkpoint at most once: once a decision gets
\* past the revision check, the checkpoint it may have used never answers
\* again, and the only one that does is the candidate of an accepted decision.
UsedOnce ==
  [][last'.op = "resolve" /\ last'.outcome # "stale_history" =>
       checkpoint' = None \/ (last'.outcome = "ok" /\ checkpoint' = Cp(game'))]_vars

FailedCandidateLeavesNoCheckpoint ==
  [][last'.op = "resolve" /\ last'.outcome = "failed" => checkpoint' = None]_vars

EditOrLoadDropsCheckpoint ==
  [][(last'.op \in Edits /\ last'.outcome = "ok") \/ otherOp' = "load" =>
       checkpoint' = None]_vars
=============================================================================
