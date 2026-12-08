---------------------------- MODULE LedgerHistory ----------------------------
\* A bounded abstraction of the session ledger's history algebra: new
\* decisions, undo, redo and reorder in EngineHostResolution.cs,
\* EngineHostLifecycle.Append, EngineHostHistory.cs, SessionHistoryRewrite.cs
\* and InformationFrontier.cs (file:line refs as of c9603bd3; models/tla/README.md
\* maps each property to its guard), checked against docs/session-ledger.md.
\* It is not rule authority: the rulebook is silent on save files, and every
\* rule here is the ledger's own choice.
\*
\* The game is an opaque deterministic Step(state, decision). A game value is
\* the sequence of decisions folded into it, so two games are equal exactly
\* when they folded the same decisions. Whether a replay or candidate is legal,
\* whether a decision completes its unit, which turn a root belongs to and
\* whether it exposes information are the opaque game's answers, so each is a
\* nondeterministic choice. A refusal the C# returns before any replay is a
\* guard; a refusal from replay is the nondeterministic "failed".
EXTENDS Naturals, Sequences, FiniteSets

CONSTANTS Seats,        \* seats that send requests
          MaxUnits,     \* units in the save at once
          MaxSteps,     \* decisions in one unit, its root included
          MaxRevision,  \* accepted mutations across the run
          MaxTurn,      \* active-player turns
          FaultUndoAcrossFrontier  \* seeded fault (f): undo skips the frontier guard

VARIABLES
  units,     \* SessionSave.Units: [id, seats, turn, steps, exposes, complete]
  cursor,    \* SessionSave.Cursor, the number of units in the active prefix
  frontier,  \* SessionSave.EditFrontier, in unit space
  revision,  \* SessionSave.Revision
  game,      \* HostedSession.Game, as the decisions folded into it
  last       \* the newest request: [op, fresh, outcome]

historyVars == <<units, cursor, frontier, revision, game, last>>
ledger == <<units, cursor, frontier, revision, game>>
\* The configurations fingerprint this view. Nothing reads `last` unprimed,
\* and `revision` only through the bound and RevisionAdvancesExactlyOnce,
\* which is checked on every step. TLC searches breadth first and every step
\* that moves the view advances the revision, so the first state found with a
\* view has the fewest mutations behind it and the most bound left: merging
\* the rest into it loses no reachable view.
HistoryView == <<units, cursor, frontier, game>>

Edits == {"undo", "redo", "reorder"}
Outcomes == {"none", "ok", "failed", "stale_history", "history_direction",
             "history_open", "history_authority", "history_frontier",
             "reorder_shape", "reorder_kind"}

\* The game a fresh replay of the first n units deals: each unit's decisions
\* in order. ReplayEquivalence holds the published game to it.
Decisions(u) == [k \in 1..u.steps |-> <<u.id, k>>]
RECURSIVE FoldN(_, _)
FoldN(us, n) == IF n = 0 THEN <<>> ELSE FoldN(us, n - 1) \o Decisions(us[n])
Fold == FoldN(units, cursor)

\* A unit identity only tells the fold's decisions apart, so the smallest one
\* not in the kept prefix is reused.
NewId(kept) == CHOOSE i \in 1..MaxUnits : \A j \in 1..Len(kept) : kept[j].id # i

Range(lo, hi) == {i \in 1..Len(units) : lo <= i /\ i <= hi}
\* SessionSave.HasOpenUnit (SessionSave.cs:55) reads every unit.
HasOpenUnit == \E i \in 1..Len(units) : ~units[i].complete
\* AuthorizedSessionProjector.EditableBy: every decision in every affected
\* unit came from this seat.
EditableBy(lo, hi, s) == \A i \in Range(lo, hi) : units[i].seats = {s}
LastTurn == IF cursor = 0 THEN 1 ELSE units[cursor].turn

\* `fresh` is whether the request's ExpectedRevision is the live revision. Any
\* other value is refused the same way, so one stands for all of them.
Request(op, fresh, outcome) == last' = [op |-> op, fresh |-> fresh, outcome |-> outcome]
Refused(op, outcome) == Request(op, outcome # "stale_history", outcome) /\ UNCHANGED ledger
Mutates == revision < MaxRevision /\ revision' = revision + 1

\* A request whose ExpectedRevision is not the live revision is refused before
\* anything else (EngineHostResolution.cs:40, EngineHostHistory.cs:98, :231).
Stale(op) == Refused(op, "stale_history")

\* A new decision (EngineHostResolution.BuildAndCommit, EngineHostLifecycle.Append).
\* A root decision opens a unit unless the last active unit is open; a
\* dependent answer, from any seat, extends that open unit. Either drops the
\* redo suffix. A decision that exposes moves the frontier to the end of the
\* new prefix (EngineHostLifecycle.cs:182).
Open == cursor > 0 /\ ~units[cursor].complete
NewUnit(id, s, t, x, c) ==
  [id |-> id, seats |-> {s}, turn |-> t, steps |-> 1, exposes |-> x, complete |-> c]
Extend(u, s, x, c) ==
  [u EXCEPT !.seats = @ \cup {s}, !.steps = @ + 1, !.exposes = @ \/ x, !.complete = c]
Resolve(s, x, c, t) ==
  LET kept == SubSeq(units, 1, cursor)
      next == IF Open THEN [kept EXCEPT ![cursor] = Extend(@, s, x, c)]
              ELSE Append(kept, NewUnit(NewId(kept), s, t, x, c)) IN
  \* A unit that reaches MaxSteps decisions is complete: a bound, not a rule.
  /\ IF Open THEN units[cursor].steps + 1 = MaxSteps => c ELSE cursor < MaxUnits
  /\ Request("resolve", TRUE, "ok") /\ Mutates
  /\ units' = next
  /\ cursor' = Len(next)
  /\ frontier' = IF x THEN Len(next) ELSE frontier
  /\ game' = Append(game, <<next[Len(next)].id, next[Len(next)].steps>>)

ResolveAccepted ==
  \E s \in Seats, x, c \in BOOLEAN, t \in {LastTurn, LastTurn + 1} \cap 1..MaxTurn :
    Resolve(s, x, c, t)
ResolveFailed == Refused("resolve", "failed")

\* Undo and redo (EngineHostHistory.MoveHistory, MoveUnavailable at EngineHostHistory.cs:94).
\* The guards run in the C#'s order, so the outcome names the first that refuses.
MoveRefusal(undo, s, target) ==
  CASE ~(IF undo THEN target < cursor ELSE target > cursor) -> "history_direction"
    [] HasOpenUnit -> "history_open"
    [] ~EditableBy(IF undo THEN target + 1 ELSE cursor + 1,
                   IF undo THEN cursor ELSE target, s) -> "history_authority"
    [] target < frontier /\ ~(undo /\ FaultUndoAcrossFrontier) -> "history_frontier"
    [] OTHER -> "none"
\* A refused request's successor depends only on its outcome, so each outcome
\* any seat and target would get is one step, as is a failed replay.
Move(op) ==
  LET refusal(s, t) == MoveRefusal(op = "undo", s, t)
      allowed == {t \in 0..Len(units) : \E s \in Seats : refusal(s, t) = "none"} IN
  \/ \E r \in {refusal(s, t) : s \in Seats, t \in 0..Len(units)} \ {"none"} : Refused(op, r)
  \/ allowed # {} /\ Refused(op, "failed")
  \/ \E target \in allowed :
       /\ Request(op, TRUE, "ok") /\ Mutates
       /\ cursor' = target
       /\ game' = FoldN(units, target)
       /\ UNCHANGED <<units, frontier>>

\* Reorder (EngineHostHistory.ReorderHistory, SessionHistoryRewrite.Rewrite).
\* `order` maps each position in lo..hi to the unit it takes. Rewrite replays
\* the whole active prefix in the new order, so every unit from lo on derives
\* its exposures again; the prefix before lo replays unchanged. The frontier is
\* recomputed from the rewritten units, and the redo suffix is dropped. Of the
\* units from lo on, only the last that exposes can matter, as it alone sets
\* the frontier and nothing reads an exposure at or below the frontier; so
\* `k` names it (lo - 1: none) and no other exposes.
\* The guards read the range, never the order inside it, so the model offers
\* the two rotations of each range (one swap when it holds two units): every
\* guard is exercised, and only the orders reachable within the bound shrink.
Rotations(lo, hi) ==
  {[i \in lo..hi |-> IF i = hi THEN lo ELSE i + 1],
   [i \in lo..hi |-> IF i = lo THEN hi ELSE i - 1]}
SameTurnAction(lo, hi) == \A i \in Range(lo, hi) : units[i].turn = units[lo].turn
ReorderRefusal(s, lo, hi) ==
  CASE HasOpenUnit -> "history_open"
    [] ~EditableBy(lo, hi, s) -> "history_authority"
    [] lo - 1 < frontier -> "history_frontier"
    [] ~SameTurnAction(lo, hi) -> "reorder_kind"
    [] OTHER -> "none"
LastExposure(us) ==
  IF \E i \in 1..Len(us) : us[i].exposes
  THEN CHOOSE i \in 1..Len(us) : us[i].exposes /\ \A j \in (i + 1)..Len(us) : ~us[j].exposes
  ELSE 0
Rewritten(lo, hi, order, x) ==
  [i \in 1..cursor |->
     IF i < lo THEN units[i]
     ELSE [(IF i <= hi THEN units[order[i]] ELSE units[i]) EXCEPT !.exposes = x[i]]]
Reorder ==
  LET ranges == {r \in (1..cursor) \X (1..cursor) : r[1] < r[2]}
      allowed == {r \in ranges : \E s \in Seats : ReorderRefusal(s, r[1], r[2]) = "none"} IN
  \/ \E o \in {ReorderRefusal(s, r[1], r[2]) : s \in Seats, r \in ranges} \ {"none"} :
       Refused("reorder", o)
  \/ allowed # {} /\ Refused("reorder", "failed")
  \/ \E r \in allowed :
       \E order \in Rotations(r[1], r[2]), k \in (r[1] - 1)..cursor :
         LET next == Rewritten(r[1], r[2], order, [i \in r[1]..cursor |-> i = k]) IN
         /\ Request("reorder", TRUE, "ok") /\ Mutates
         /\ units' = next
         /\ frontier' = LastExposure(next)
         /\ game' = FoldN(next, cursor)
         /\ UNCHANGED cursor

HistoryInit ==
  /\ units = <<>> /\ cursor = 0 /\ frontier = 0 /\ revision = 0
  /\ game = <<>>
  /\ last = [op |-> "none", fresh |-> TRUE, outcome |-> "none"]

HistoryNext ==
  \/ ResolveAccepted \/ ResolveFailed \/ Stale("resolve")
  \/ Move("undo") \/ Stale("undo")
  \/ Move("redo") \/ Stale("redo")
  \/ Reorder \/ Stale("reorder")

HistorySpec == HistoryInit /\ [][HistoryNext]_historyVars

-----------------------------------------------------------------------------
\* Invariants.

TypeOK ==
  /\ cursor \in 0..Len(units) /\ Len(units) <= MaxUnits
  /\ frontier \in 0..MaxUnits /\ revision \in 0..MaxRevision
  /\ \A i \in 1..Len(units) : units[i].steps \in 1..MaxSteps
  /\ last.outcome \in Outcomes

\* The published game is what a fresh replay of the active prefix deals.
ReplayEquivalence == game = Fold

\* Only the last unit of the active prefix may be open, and then nothing
\* follows it; so a redo suffix holds only complete units.
OnlyLastActiveUnitOpen ==
  \A i \in 1..Len(units) : ~units[i].complete => i = cursor /\ cursor = Len(units)
RedoSuffixComplete == \A i \in (cursor + 1)..Len(units) : units[i].complete

CursorNeverBelowFrontier == frontier <= cursor

\* No unit past the frontier, active or retained for redo, exposed anything.
NoExposureBeyondFrontier == \A i \in (frontier + 1)..Len(units) : ~units[i].exposes

\* The saved frontier is the one SessionSaveValidation.RequireHistoryShape
\* (SessionSaveValidation.cs:149) and replay (SessionReplayVerification.cs:261)
\* derive: just past the last unit, redo suffix included, that exposed.
FrontierIsLastExposure == frontier = LastExposure(units)

\* Action properties. Every step answers one request.
Asked == TRUE
Accepted == Asked /\ last'.outcome = "ok"

RevisionAdvancesExactlyOnce ==
  [][Asked => revision' = revision + (IF last'.outcome = "ok" THEN 1 ELSE 0)]_historyVars

StaleRejected ==
  [][Asked /\ ~last'.fresh =>
       last'.outcome = "stale_history" /\ UNCHANGED ledger]_historyVars

RefusalChangesNothing ==
  [][Asked /\ last'.outcome # "ok" => UNCHANGED ledger]_historyVars

NoEditWhileOpen ==
  [][Accepted /\ last'.op \in Edits => ~HasOpenUnit]_historyVars

NewDecisionClearsRedo ==
  [][Accepted /\ last'.op = "resolve" => Len(units') = cursor']_historyVars

ReorderClearsRedo ==
  [][Accepted /\ last'.op = "reorder" => Len(units') = cursor']_historyVars

FrontierNeverRetreats == [][frontier' >= frontier]_historyVars

\* An accepted reorder permutes the active units it moves, all after the
\* frontier, all submitted by one seat alone, all in one turn, and moves
\* nothing outside one contiguous range of them.
ReorderIsSameSeatSameTurnPermutationAfterFrontier ==
  [][Accepted /\ last'.op = "reorder" =>
       LET moved == {i \in 1..cursor : units'[i].id # units[i].id}
           lo == CHOOSE i \in moved : \A j \in moved : i <= j
           hi == CHOOSE i \in moved : \A j \in moved : i >= j
           ids(us) == {us[i].id : i \in lo..hi} IN
       /\ moved # {}
       /\ lo > frontier
       /\ \E s \in Seats : \A i \in lo..hi : units[i].seats = {s}
       /\ \A i \in lo..hi : units[i].turn = units[lo].turn
       /\ ids(units') = ids(units)]_historyVars
=============================================================================
