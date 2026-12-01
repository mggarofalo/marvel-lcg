------------------------------ MODULE AgendaE1 ------------------------------
\* A bounded abstraction of agenda stages, Then insertion and invocation
\* suspension in Agenda.cs, AgendaAdvancement.cs, AgendaContinuationScheduling.cs
\* and AbilityExecutions.cs (file:line refs as of 2ccf31a6; models/tla/README.md
\* maps each property to its guard). It is not rule authority; rule ids name
\* the clauses the C# cites. A C# InvalidOperationException is a disabled
\* action, so a TLC deadlock means the engine would throw. One engine entry
\* (Work or Answer on the head) is split into sub-steps under `pc`; only its
\* sub-steps are enabled until it returns to "idle", so the split adds none.
EXTENDS Naturals, Sequences, FiniteSets

CONSTANTS MaxLive,      \* frames on the agenda at once
          MaxIds,       \* frame ids ever allocated; ids are never reused
          MaxInv,       \* invocations ever begun
          MaxDepth,     \* scheduling depth below the root
          MaxDecisions, \* card-effect choices across the run
          FaultNoRequireAdvance, FaultAdvanceByOccurrence  \* seeded faults (a), (b)

Ids == 1..MaxIds
Invs == 1..MaxInv
Rank == [free |-> 0, int |-> 1, apply |-> 2, await |-> 3, resp |-> 4, gone |-> 5]

VARIABLES
  items,          \* Agenda.items: frame ids, head first
  stage,          \* Stage, plus "free" (unallocated) and "gone" (removed)
  occ,            \* occurrence identity: the id of the frame that created it
  mode,           \* "root" | "then" | "ithen" (Then under an invocation)
                  \* | "nthen" (Then after Now in one entry) | "now" | "cont"
  by, own,        \* scheduling frame; ExecutionOwner (0: none)
  permit, deps,   \* ContinuationPermit "none"|"open"|"used"; its Dependencies
  depth, br, applied,   \* nesting; called BeforeResponses; times applied
  scheduled, sframes,   \* Agenda.scheduled and scheduledFrames
  ist,            \* "none" | "running" | "suspended" | "completing" | "complete"
  ihost, istage,  \* OwnerFrame; the host's stage when the invocation began
  iocc, iparent, iframes,
  iseg, isegf,    \* SegmentOwnerFrame, SegmentFrames
  pc, active, h0, contOp, decisions, nowed  \* the entry in progress

frameVars == <<occ, mode, by, own, permit, deps, depth>>
invVars == <<ist, ihost, istage, iocc, iparent, iframes, iseg, isegf>>
entryVars == <<pc, active, h0, contOp, decisions, nowed>>
vars == <<items, stage, frameVars, br, applied, scheduled, sframes, invVars, entryVars>>

Min(a, b) == IF a < b THEN a ELSE b
Live == {items[k] : k \in 1..Len(items)}
IndexIn(s, f) == CHOOSE k \in 1..Len(s) : s[k] = f
Pos(f) == IndexIn(items, f)
Without(s, S) == SelectSeq(s, LAMBDA x : x \notin S)
Only(s, S) == SelectSeq(s, LAMBDA x : x \in S)
InsertAt(s, k, t) == SubSeq(s, 1, k) \o t \o SubSeq(s, k + 1, Len(s))  \* List.Insert(k)
FirstOcc(o) == CHOOSE k \in 1..Len(items) :
                 occ[items[k]] = o /\ \A j \in 1..(k - 1) : occ[items[j]] # o
NextId == CHOOSE f \in Ids : stage[f] = "free" /\ \A g \in 1..(f - 1) : stage[g] # "free"
CanAlloc == Len(items) < MaxLive /\ \E f \in Ids : stage[f] = "free"

\* Invocations. MaxInv = 2 bounds nesting at one parent level.
Begun(i) == ist[i] \notin {"none", "complete"}
Kids(st, i) == {j \in Invs : iparent[j] = i /\ st[j] \notin {"none", "complete"}}
Waits0(i) == ist[i] \in {"running", "suspended"} \/ iframes[i] # {}
Waits(i) == Begun(i) /\ (Waits0(i) \/ \E j \in Kids(ist, i) : Waits0(j))  \* WaitsNow
\* OwnsUnfinishedWork (AbilityExecutions.cs:248) and Blocks (:239)
OwnsUnfinished(f) == \E i \in Invs : Begun(i) /\ ihost[i] = f /\ Waits(i)
Blocks(o) == \E i \in Invs : Begun(i) /\ iocc[i] = o /\ Waits(i)
\* CompleteOwnedInvocation (AbilityExecutions.cs:270), one parent level.
Settle(st, fr, i) ==
  LET ready(s, j) == s[j] = "completing" /\ fr[j] = {} /\ Kids(s, j) = {}
      s1 == IF ready(st, i) THEN [st EXCEPT ![i] = "complete"] ELSE st
  IN IF iparent[i] # 0 /\ s1[i] = "complete" /\ ready(s1, iparent[i])
     THEN [s1 EXCEPT ![iparent[i]] = "complete"] ELSE s1
\* Register skips completed owners (AbilityExecutions.cs:199).
LiveOwner(i) == IF i # 0 /\ ist[i] = "complete" THEN iparent[i] ELSE i

\* Advance one item. RequireAdvance (AbilityExecutions.cs:252) and Removed's
\* permit guard (:261) are enabling conditions. The at == 0 reset of
\* `scheduled` (AgendaAdvancement.cs:65, :105) is subsumed: every entry begins
\* with EnterProcedure, which resets it (AbilityExecutions.cs:28, Agenda.cs:61).
AdvanceAt(k) ==
  LET f == items[k]
      o == own[f]
      fr == IF o = 0 THEN iframes ELSE [iframes EXCEPT ![o] = @ \ {f}] IN
  /\ FaultNoRequireAdvance \/ ~OwnsUnfinished(f)
  /\ CASE stage[f] = "int" ->
            stage' = [stage EXCEPT ![f] = "apply"] /\ UNCHANGED <<items, ist, iframes>>
       [] stage[f] \in {"apply", "await"} ->
            stage' = [stage EXCEPT ![f] = "resp"] /\ UNCHANGED <<items, ist, iframes>>
       [] stage[f] = "resp" ->
            /\ permit[f] # "open"
            /\ items' = Without(items, {f}) /\ stage' = [stage EXCEPT ![f] = "gone"]
            /\ iframes' = fr /\ ist' = IF o = 0 THEN ist ELSE Settle(ist, fr, o)

Init ==
  /\ items = <<1>> /\ stage = [f \in Ids |-> IF f = 1 THEN "int" ELSE "free"]
  /\ occ = [f \in Ids |-> f] /\ mode = [f \in Ids |-> "root"]
  /\ by = [f \in Ids |-> 0] /\ own = [f \in Ids |-> 0] /\ depth = [f \in Ids |-> 0]
  /\ permit = [f \in Ids |-> "none"] /\ deps = [f \in Ids |-> {}]
  /\ br = [f \in Ids |-> FALSE] /\ applied = [f \in Ids |-> 0]
  /\ scheduled = 0 /\ sframes = {}
  /\ ist = [i \in Invs |-> "none"] /\ istage = [i \in Invs |-> "int"]
  /\ ihost = [i \in Invs |-> 0] /\ iocc = [i \in Invs |-> 0] /\ iparent = [i \in Invs |-> 0]
  /\ iseg = [i \in Invs |-> 0] /\ iframes = [i \in Invs |-> {}] /\ isegf = [i \in Invs |-> {}]
  /\ pc = "idle" /\ active = 0 /\ h0 = 0 /\ contOp = FALSE /\ decisions = 0 /\ nowed = FALSE

Idle == pc = "idle" /\ items # <<>>
Window(f) == stage[f] \in {"int", "resp"}
\* EnterProcedure on the head, then the entry's first sub-step.
Enter(a) ==
  /\ pc' = "body" /\ h0' = items[1] /\ active' = a
  /\ scheduled' = 0 /\ sframes' = {} /\ contOp' = FALSE /\ nowed' = FALSE

\* AbilityExecutions.Begin (AbilityExecutions.cs:121), hosted by the head.
BeginInv(h) ==
  \E j \in Invs :
    /\ ist[j] = "none" /\ \A i \in 1..(j - 1) : ist[i] # "none"
    /\ ist' = [ist EXCEPT ![j] = "running"] /\ ihost' = [ihost EXCEPT ![j] = h]
    /\ istage' = [istage EXCEPT ![j] = stage[h]] /\ iocc' = [iocc EXCEPT ![j] = occ[h]]
    /\ iparent' = [iparent EXCEPT ![j] = LiveOwner(own[h])] /\ iseg' = [iseg EXCEPT ![j] = h]
    /\ UNCHANGED <<iframes, isegf>>
    /\ Enter(j)

\* A window ability: rr:ability.step.2 (interrupts) or .step.4 (responses).
WindowAbility ==
  /\ Idle /\ Window(items[1]) /\ mode[items[1]] # "cont"
  /\ decisions < MaxDecisions /\ decisions' = decisions + 1
  /\ BeginInv(items[1])
  /\ UNCHANGED <<items, stage, frameVars, br, applied>>

\* SequenceWindow.FinishWindow / Passed advance by occurrence. A continuation
\* is a plan with no windows (AgendaContinuationScheduling.cs:9): WorkPlan
\* advances it by exact frame. AwaitingCompletion advances the head.
NoBody(adv) ==
  /\ adv /\ scheduled' = 0 /\ sframes' = {}
  /\ UNCHANGED <<frameVars, br, applied, ihost, istage, iocc, iparent, iseg, isegf, entryVars>>
CloseWindow ==
  /\ Idle /\ Window(items[1])
  /\ NoBody(IF mode[items[1]] = "cont" THEN AdvanceAt(1)
            ELSE ~Blocks(occ[items[1]]) /\ AdvanceAt(FirstOcc(occ[items[1]])))
FinishAwait == Idle /\ stage[items[1]] = "await" /\ NoBody(AdvanceAt(1))

\* rr:ability.step.3: the body applies, as a procedure or as an invocation.
Apply ==
  LET h == items[1] IN
  /\ Idle /\ stage[h] = "apply" /\ permit[h] # "open"
  /\ applied' = [applied EXCEPT ![h] = @ + 1]
  /\ \/ Enter(0) /\ UNCHANGED <<invVars, decisions>>
     \/ decisions < MaxDecisions /\ decisions' = decisions + 1 /\ BeginInv(h)
  /\ UNCHANGED <<items, stage, frameVars, br>>

\* AbilityExecutions.Resume (AbilityExecutions.cs:146) on the head continuation.
Resume ==
  LET h == items[1]
      i == own[h] IN
  /\ Idle /\ stage[h] = "apply" /\ permit[h] = "open"
  /\ deps[h] \cap iframes[i] = {} /\ Kids(ist, i) = {}
  /\ permit' = [permit EXCEPT ![h] = "used"] /\ iframes' = [iframes EXCEPT ![i] = @ \ {h}]
  /\ iseg' = [iseg EXCEPT ![i] = h] /\ isegf' = [isegf EXCEPT ![i] = {}]
  /\ ist' = [ist EXCEPT ![i] = "running"] /\ applied' = [applied EXCEPT ![h] = @ + 1]
  /\ Enter(i)
  /\ UNCHANGED <<items, stage, occ, mode, by, own, deps, depth, br,
                 ihost, istage, iocc, iparent, decisions>>

\* Card effects inside an entry; each costs one decision.
NewFrame(c, m, st, o, ow) ==
  /\ stage' = [stage EXCEPT ![c] = st] /\ occ' = [occ EXCEPT ![c] = o]
  /\ mode' = [mode EXCEPT ![c] = m] /\ by' = [by EXCEPT ![c] = h0]
  /\ own' = [own EXCEPT ![c] = ow] /\ depth' = [depth EXCEPT ![c] = depth[h0] + 1]
  /\ permit' = [permit EXCEPT ![c] = IF m = "cont" THEN "open" ELSE "none"]
  /\ deps' = [deps EXCEPT ![c] = IF m = "cont" THEN isegf[active] ELSE {}]
  \* AbilityExecutions.Register (AbilityExecutions.cs:196)
  /\ iframes' = IF ow = 0 THEN iframes ELSE [iframes EXCEPT ![ow] = @ \cup {c}]
  /\ isegf' = IF ow = 0 THEN isegf ELSE [isegf EXCEPT ![ow] = @ \cup {c}]
Owner == IF active # 0 THEN active ELSE LiveOwner(own[h0])

\* Agenda.Then (Agenda.cs:267) and ThenContinuation
\* (AgendaContinuationScheduling.cs:15) count from the head.
ThenOp(m) ==
  LET c == NextId IN
  /\ scheduled' = scheduled + 1 /\ sframes' = sframes \cup {c}
  /\ items' = InsertAt(items, Min(scheduled + 1, Len(items)), <<c>>)
  /\ NewFrame(c, IF m = "then" /\ nowed THEN "nthen" ELSE m,
              IF m = "cont" THEN "apply" ELSE "int",
              IF m = "cont" THEN iocc[active] ELSE c, Owner)
  /\ contOp' = (m = "cont") /\ UNCHANGED nowed

\* AgendaActivationScheduling.Now (AgendaActivationScheduling.cs:115).
NowOp ==
  /\ scheduled' = 0 /\ sframes' = {} /\ items' = <<NextId>> \o items
  /\ NewFrame(NextId, "now", "int", NextId, Owner)
  /\ nowed' = TRUE /\ UNCHANGED contOp

\* CancelConsequentialDamage (AgendaAdvancement.cs:172): an unowned,
\* unstarted procedure child; `at` (k - 1) is its 0-based index.
CancelOp ==
  \E k \in 2..Len(items) :
    LET f == items[k] IN
    /\ mode[f] = "then" /\ own[f] = 0 /\ stage[f] = "int"
    /\ items' = Without(items, {f}) /\ stage' = [stage EXCEPT ![f] = "gone"]
    /\ IF k - 1 <= scheduled
       THEN /\ scheduled' = IF scheduled > 0 THEN scheduled - 1 ELSE 0
            /\ sframes' = IF scheduled' = 0 THEN {} ELSE sframes
       ELSE UNCHANGED <<scheduled, sframes>>
    /\ UNCHANGED <<frameVars, iframes, isegf, contOp, nowed>>

Effect ==
  /\ pc = "body" /\ ~contOp /\ decisions < MaxDecisions /\ depth[h0] < MaxDepth
  /\ decisions' = decisions + 1
  /\ \/ CanAlloc /\ ThenOp(IF active # 0 THEN "ithen" ELSE "then")
     \/ CanAlloc /\ active # 0 /\ ThenOp("cont")
     \/ CanAlloc /\ NowOp
     \/ active = 0 /\ CancelOp
  /\ UNCHANGED <<br, applied, ist, ihost, istage, iocc, iparent, iseg, pc, active, h0>>

\* PositionOwnedWork (AbilityExecutions.cs:212) moves the owned segment before
\* the segment owner, continuations after their dependencies (ByDependencies).
Position(i) ==
  LET owned == isegf[i] \cup UNION {iframes[j] : j \in Kids(ist, i)}
      block == Only(items, owned)
      ordered == SelectSeq(block, LAMBDA x : mode[x] # "cont")
                   \o SelectSeq(block, LAMBDA x : mode[x] = "cont")
      rest == Without(items, owned)
      first == CHOOSE k \in 1..Len(items) : items[k] \in owned
                 /\ \A j \in 1..(k - 1) : items[j] \notin owned
  IN IF block = <<>> THEN items
     ELSE IF iseg[i] \in {rest[k] : k \in 1..Len(rest)}
          THEN InsertAt(rest, IndexIn(rest, iseg[i]) - 1, ordered)
          ELSE InsertAt(rest, Min(first - 1, Len(rest)), ordered)

EndBody ==
  /\ pc = "body"
  /\ \/ active = 0 /\ UNCHANGED <<items, ist>>
     \/ /\ active # 0 /\ ~contOp       \* AbilityExecutions.Complete
        /\ ist' = Settle([ist EXCEPT ![active] = "completing"], iframes, active)
        /\ items' = Position(active)
     \/ /\ active # 0 /\ contOp        \* AbilityExecutions.Suspend
        /\ ist' = [ist EXCEPT ![active] = "suspended"] /\ items' = Position(active)
  /\ active' = 0 /\ pc' = IF Window(h0) THEN "idle" ELSE "post"
  /\ UNCHANGED <<stage, frameVars, br, applied, scheduled, sframes, ihost, istage,
                 iocc, iparent, iframes, iseg, isegf, h0, contOp, decisions, nowed>>

\* Agenda.BeforeResponses (Agenda.cs:226), or not.
Post ==
  /\ pc = "post" /\ pc' = "settle"
  /\ \/ UNCHANGED <<items, br, scheduled, sframes>>
     \/ /\ scheduled > 0
        /\ LET moved == {x \in sframes : (own[x] = 0 \/ own[x] = own[h0]) /\ x # h0}
               rest == Without(items, moved)
           IN items' = InsertAt(rest, IndexIn(rest, h0) - 1, Only(items, moved))
        /\ br' = [br EXCEPT ![h0] = TRUE] /\ scheduled' = 0 /\ sframes' = {}
  /\ UNCHANGED <<stage, frameVars, applied, invVars, active, h0, contOp, decisions, nowed>>

\* Applied (AgendaAdvancement.cs:114) by exact frame, or the question path
\* (Sequence.cs:230-234) by occurrence. The question path is taken only by an
\* entry that registered no continuation: Sequence.QuestionAdvancesByIdentity
\* lists the steps that may, and the model assumes that list is complete.
Finish ==
  /\ pc = "settle" /\ pc' = "idle"
  /\ \/ /\ OwnsUnfinished(h0) /\ stage[h0] = "apply"
        /\ stage' = [stage EXCEPT ![h0] = "await"] /\ UNCHANGED <<items, ist, iframes>>
     \/ /\ ~OwnsUnfinished(h0)
        /\ AdvanceAt(IF FaultAdvanceByOccurrence THEN FirstOcc(occ[h0]) ELSE Pos(h0))
     \/ ~contOp /\ AdvanceAt(FirstOcc(occ[h0]))
  /\ UNCHANGED <<frameVars, br, applied, scheduled, sframes, ihost, istage, iocc,
                 iparent, iseg, isegf, active, h0, contOp, decisions, nowed>>

Done == items = <<>> /\ pc = "idle" /\ UNCHANGED vars
Next == WindowAbility \/ CloseWindow \/ FinishAwait \/ Apply \/ Resume
        \/ Effect \/ EndBody \/ Post \/ Finish \/ Done
Spec == Init /\ [][Next]_vars

\* rr:ability.step.2 to .step.4 (Stage.cs): Interrupts, Apply, optionally
\* AwaitingCompletion, Responses, removed; the body applies once, at Apply.
StageOrder ==
  pc = "idle" => \A f \in Ids :
    /\ stage[f] \in {"int", "apply"} => applied[f] = 0
    /\ stage[f] \in {"await", "resp"} => applied[f] = 1
StageForward == [][\A f \in Ids : Rank[stage'[f]] >= Rank[stage[f]]]_vars

\* RequireAdvance (AbilityExecutions.cs:252): a frame's part does not end while
\* an invocation it hosts in that part still waits.
NoAdvanceWhileOwnedWorkWaits ==
  \A i \in Invs : Waits(i) =>
    \/ stage[ihost[i]] = istage[i]
    \/ istage[i] = "apply" /\ stage[ihost[i]] = "await"

\* AbilityExecutions.cs:261: an unconsumed continuation stays on the agenda.
NoDiscardedContinuation == \A f \in Ids : permit[f] = "open" => f \in Live

\* rr:villain-phase.step.3 before .step.4 (Agenda.Then's remark): procedure
\* children follow their scheduler's responses, in scheduling order, unless
\* BeforeResponses moved them. A Then after a Now in one entry ("nthen") is
\* excluded: Now resets `scheduled` so that Then counts from the inserted step
\* (AgendaActivationScheduling.cs:122-124).
ThenFifo ==
  pc = "idle" => \A c, d \in Live :
    /\ mode[c] = "then" /\ by[c] \in Live /\ ~br[by[c]] => Pos(by[c]) < Pos(c)
    /\ mode[c] = "then" /\ mode[d] = "then" /\ by[c] = by[d] /\ c < d => Pos(c) < Pos(d)

\* rr:triggering-condition.1 (Agenda.Occurrence's remark): an occurrence keeps
\* its identity across a suspension, so its body applies once.
OncePerOccurrence == \A f \in Ids : applied[f] <= 1
=============================================================================
