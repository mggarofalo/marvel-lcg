------------------------------ MODULE AgendaE3 ------------------------------
\* A bounded abstraction of execution ownership and completion
\* (docs/timing.md, "Execution ownership and completion") in AbilityExecutions.cs,
\* AbilityExecution.cs, AbilityOwnedWork.cs, AbilityWorkOrdering.cs,
\* AgendaContinuationScheduling.cs, ResponseContinuationScheduling.cs,
\* AgendaActivationScheduling.cs, AgendaAdvancement.cs and DefeatInterruption.cs
\* (file:line refs as of 9c8931fe; models/tla/README.md maps each property to
\* its guard). It is not rule authority; rule ids name the clauses the C# cites.
\* AgendaE1 keeps stage order and Then insertion; this model takes them as
\* given and checks the invocation tree, permits and the ordering passes.
\* A C# InvalidOperationException is a disabled action, so a TLC deadlock
\* means the engine would throw. One engine entry runs under `pc`: "body",
\* then "position" after each invocation stops, "settle", "sort".
EXTENDS Naturals, Sequences, FiniteSets

CONSTANTS MaxLive,      \* frames on the agenda at once
          MaxIds,       \* frame ids ever allocated; ids are never reused
          MaxInv,       \* invocations ever begun
          MaxAct,       \* enemy activations ever scheduled
          MaxDepth,     \* scheduling depth below the root
          MaxDecisions, \* card-effect choices across the run
          FaultCompleteWithChildren, FaultNoDeferral, FaultSkipPrerequisite,
          FaultSuspendOwnedWork

Ids == 1..MaxIds
Invs == 1..MaxInv
Acts == 1..MaxAct
Begun == {"running", "suspended", "completing"}  \* in the registry
Permitted == {"cont", "pow"}        \* frames carrying a ContinuationPermit
Plans == {"cont", "fin", "defeat"}  \* PhaseStep.Plan: no windows

VARIABLES
  items,          \* Agenda.items: frame ids, head first
  stage,          \* "free" | "int" | "apply" | "await" | "resp" | "gone"
  kind,           \* "step" | "csq" (a consequential-damage prerequisite)
                  \* | "act" (activation root) | "fin" (its completion sentinel)
                  \* | "pow" (a character power step whose apply resumes its
                  \*   invocation) | "cont" | "defeat" (a defeat continuation)
  occ, own,       \* occurrence; ExecutionOwner (0: none)
  permit, deps,   \* ContinuationPermit "none" | "open" | "used"; Dependencies
  depth, applied, \* nesting; bodies applied or resumed at this frame
  prereq, actid,  \* CompletionPrerequisite invocation; ActivationId (0: none)
  ist,            \* "none" | Begun | "complete" | "abandoned"
  ihost, iocc, iparent, iframes, iseg, isegf,  \* OwnerFrame .. SegmentFrames
  defer,          \* DeferredActivation
  bnd, bw, bk,    \* ResponseBoundary: continuation, owner, prerequisite
  batch, bhead,   \* a would-defeat batch; the frame it was begun under
  acount, aroot, afin, aenc, acont,  \* activations: root, sentinel, the
                  \* activation it was deferred behind, the waiting continuation
  pc, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, \* the entry
  cyc, over       \* a dependency cycle was found; the game ended

frameVars == <<stage, kind, occ, own, permit, deps, depth, applied, prereq, actid>>
treeVars == <<ihost, iocc, iparent, iseg, defer, bnd, bw, bk, batch, bhead>>
actVars == <<acount, aroot, afin, aenc, acont>>
vars == <<items, frameVars, ist, iframes, isegf, treeVars, actVars,
          pc, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc, over>>

Min(a, b) == IF a < b THEN a ELSE b
Elems(s) == {s[k] : k \in 1..Len(s)}
Live == Elems(items)
IndexIn(s, f) == CHOOSE k \in 1..Len(s) : s[k] = f
Pos(f) == IndexIn(items, f)
Without(s, S) == SelectSeq(s, LAMBDA x : x \notin S)
Only(s, S) == SelectSeq(s, LAMBDA x : x \in S)
InsertAt(s, k, t) == SubSeq(s, 1, k) \o t \o SubSeq(s, k + 1, Len(s))  \* List.Insert(k)
Plan(f) == kind[f] \in Plans
Window(f) == stage[f] \in {"int", "resp"}
Top == stack[Len(stack)]
Running == IF stack = <<>> THEN 0 ELSE Top
FreeAfter(x) == CHOOSE f \in Ids : f > x /\ stage[f] = "free"
                  /\ \A g \in (x + 1)..(f - 1) : stage[g] # "free"
NextId == FreeAfter(0)
\* Each open would-defeat batch keeps one slot for its defeat continuation, so
\* running out of ids is never mistaken for an engine exception.
Reserve == Cardinality({j \in Elems(stack) : batch[j]})
Free(n) == /\ Len(items) + n + Reserve <= MaxLive
           /\ Cardinality({f \in Ids : stage[f] = "free"}) >= n + Reserve

\* The invocation tree. Children (AbilityExecution.Children) are the begun
\* invocations naming a parent; completion removes a child from its parent.
Kids(i) == {j \in Invs : iparent[j] = i /\ ist[j] \in Begun}
\* AbilityExecution.WaitsNow (AbilityExecution.cs:44); completion obligations
\* are left out.
RECURSIVE WaitsNow(_)
WaitsNow(i) == ist[i] \in Begun /\ ~defer[i]
               /\ (ist[i] \in {"running", "suspended"} \/ iframes[i] # {}
                   \/ \E j \in Kids(i) : WaitsNow(j))
\* AbilityOwnedWork.All and .Segment (AbilityOwnedWork.cs:6, :20).
RECURSIVE AllF(_)
AllF(i) == IF defer[i] THEN {} ELSE iframes[i] \cup UNION {AllF(j) : j \in Kids(i)}
Segment(i) == isegf[i] \cup UNION {AllF(j) : j \in Kids(i)}
OwnsUnfinished(f) == \E i \in Invs : ihost[i] = f /\ WaitsNow(i)   \* AbilityExecutions.cs:248
Blocks(o) == \E i \in Invs : iocc[i] = o /\ WaitsNow(i)            \* :239
WinPre(o) == UNION {AllF(i) : i \in {j \in Invs : iocc[j] = o /\ WaitsNow(j)}}  \* :230
\* Register walks past completed owners (AbilityExecutions.cs:196).
RECURSIVE LiveOwner(_)
LiveOwner(i) == IF i # 0 /\ ist[i] = "complete" THEN LiveOwner(iparent[i]) ELSE i
RECURSIVE Anc(_)
Anc(i) == {i} \cup (IF iparent[i] = 0 THEN {} ELSE Anc(iparent[i]))

\* CompleteOwnedInvocation (AbilityExecutions.cs:270) with ReadyToComplete
\* (AbilityExecution.cs:42), applied up the parent chain.
RECURSIVE Up(_, _, _)
Up(st, fr, i) ==
  IF i = 0 THEN st
  ELSE IF /\ st[i] = "completing" /\ fr[i] = {}
          /\ \/ FaultCompleteWithChildren
             \/ \A j \in Invs : iparent[j] = i => st[j] \notin Begun
       THEN Up([st EXCEPT ![i] = "complete"], fr, iparent[i])
       ELSE st

\* AbilityWorkOrdering.ByDependencies (AbilityWorkOrdering.cs:9): depth-first
\* from the front, each item after its remaining prerequisites; revisiting an
\* item on the current path is the cycle exception.
Pre(x) == (IF permit[x] = "open" THEN deps[x] ELSE {})
          \cup (IF kind[x] = "defeat" THEN AllF(prereq[x]) ELSE {})
          \cup (IF ~Plan(x) /\ Window(x) THEN WinPre(occ[x]) ELSE {})
RECURSIVE Place(_, _, _, _), PlaceAll(_, _, _, _, _), SortFrom(_, _)
Place(pre, x, st, vis) ==
  IF x \in vis THEN [st EXCEPT !.bad = TRUE]
  ELSE LET st2 == PlaceAll(pre, Only(st.rem, pre[x]), 1, st, vis \cup {x})
       IN IF st2.bad THEN st2
          ELSE [rem |-> Without(st2.rem, {x}), out |-> st2.out \o <<x>>, bad |-> FALSE]
PlaceAll(pre, ds, k, st, vis) ==
  IF k > Len(ds) \/ st.bad THEN st
  ELSE PlaceAll(pre, ds, k + 1,
                IF ds[k] \in Elems(st.rem) THEN Place(pre, ds[k], st, vis) ELSE st, vis)
SortFrom(pre, st) ==
  IF st.bad \/ st.rem = <<>> THEN st ELSE SortFrom(pre, Place(pre, st.rem[1], st, {}))
ByDeps(s) == SortFrom([x \in Elems(s) |-> Pre(x)], [rem |-> s, out |-> <<>>, bad |-> FALSE])

\* PositionOwnedWork (AbilityExecutions.cs:212): the segment, less a response
\* boundary's frames, goes before the segment owner; a deferred activation stays.
Position(i) ==
  LET owned == Segment(i) \ {bnd[i], bk[i]}
      block == Only(items, owned)
      sorted == ByDeps(block)
      rest == Without(items, owned)
      first == CHOOSE k \in 1..Len(items) : items[k] \in owned
                 /\ \A j \in 1..(k - 1) : items[j] \notin owned
  IN IF defer[i] \/ block = <<>> THEN [out |-> items, bad |-> FALSE]
     ELSE [out |-> IF iseg[i] \in Elems(rest)
                   THEN InsertAt(rest, IndexIn(rest, iseg[i]) - 1, sorted.out)
                   ELSE InsertAt(rest, Min(first - 1, Len(rest)), sorted.out),
           bad |-> sorted.bad]

\* Advance one item. RequireAdvance (AbilityExecutions.cs:252) and Removed's
\* permit guard (:261) are enabling conditions.
AdvanceAt(k) ==
  LET f == items[k]
      o == own[f]
      fr == IF o = 0 THEN iframes ELSE [iframes EXCEPT ![o] = @ \ {f}] IN
  /\ ~OwnsUnfinished(f)
  /\ CASE stage[f] = "int" ->
            stage' = [stage EXCEPT ![f] = "apply"] /\ UNCHANGED <<items, ist, iframes>>
       [] stage[f] \in {"apply", "await"} ->
            stage' = [stage EXCEPT ![f] = "resp"] /\ UNCHANGED <<items, ist, iframes>>
       [] stage[f] = "resp" ->
            /\ permit[f] # "open"
            /\ items' = Without(items, {f}) /\ stage' = [stage EXCEPT ![f] = "gone"]
            /\ iframes' = fr /\ ist' = Up(ist, fr, o)

Init ==
  /\ items = <<1>> /\ stage = [f \in Ids |-> IF f = 1 THEN "int" ELSE "free"]
  /\ kind = [f \in Ids |-> "step"] /\ occ = [f \in Ids |-> f]
  /\ own = [f \in Ids |-> 0] /\ permit = [f \in Ids |-> "none"] /\ deps = [f \in Ids |-> {}]
  /\ depth = [f \in Ids |-> 0] /\ applied = [f \in Ids |-> 0]
  /\ prereq = [f \in Ids |-> 0] /\ actid = [f \in Ids |-> 0]
  /\ ist = [i \in Invs |-> "none"] /\ ihost = [i \in Invs |-> 0] /\ iocc = [i \in Invs |-> 0]
  /\ iparent = [i \in Invs |-> 0] /\ iframes = [i \in Invs |-> {}]
  /\ iseg = [i \in Invs |-> 0] /\ isegf = [i \in Invs |-> {}] /\ defer = [i \in Invs |-> FALSE]
  /\ bnd = [i \in Invs |-> 0] /\ bw = [i \in Invs |-> 0] /\ bk = [i \in Invs |-> 0]
  /\ batch = [i \in Invs |-> FALSE] /\ bhead = [i \in Invs |-> 0]
  /\ acount = 0 /\ aroot = [a \in Acts |-> 0] /\ afin = [a \in Acts |-> 0]
  /\ aenc = [a \in Acts |-> 0] /\ acont = [a \in Acts |-> 0]
  /\ pc = "idle" /\ h0 = 0 /\ entry = "none" /\ stack = <<>> /\ ylds = {} /\ cyl = {} /\ pinv = 0
  /\ decisions = 0 /\ scheduled = 0 /\ cyc = FALSE /\ over = FALSE

\* EnterProcedure (AbilityExecutions.cs:20) refuses a step whose
\* CompletionPrerequisite is unfinished.
Idle == /\ pc = "idle" /\ items # <<>> /\ ~cyc /\ ~over
        /\ IF kind[items[1]] = "defeat" /\ ~FaultSkipPrerequisite
           THEN ist[prereq[items[1]]] = "complete" ELSE TRUE
Enter(e, stk) == /\ pc' = "body" /\ h0' = items[1] /\ entry' = e /\ stack' = stk
                 /\ scheduled' = 0 /\ ylds' = {} /\ cyl' = {}
NextInv == CHOOSE j \in Invs : ist[j] = "none" /\ \A i \in 1..(j - 1) : ist[i] # "none"
CanBegin == \E j \in Invs : ist[j] = "none"
\* AbilityExecutions.BeginCore (AbilityExecutions.cs:121).
Begin(j, host, o, parent, isBatch) ==
  /\ ist' = [ist EXCEPT ![j] = "running"] /\ ihost' = [ihost EXCEPT ![j] = host]
  /\ iocc' = [iocc EXCEPT ![j] = o] /\ iparent' = [iparent EXCEPT ![j] = parent]
  /\ iseg' = [iseg EXCEPT ![j] = host] /\ batch' = [batch EXCEPT ![j] = isBatch]
  /\ bhead' = [bhead EXCEPT ![j] = items[1]]
  /\ UNCHANGED <<iframes, isegf, defer, bnd, bw, bk>>

\* rr:ability.step.2 (interrupts) or .step.4 (responses) on the head.
WindowAbility ==
  LET h == items[1] IN
  /\ Idle /\ Window(h) /\ ~Plan(h) /\ CanBegin /\ decisions < MaxDecisions
  /\ decisions' = decisions + 1
  /\ Begin(NextInv, h, occ[h], LiveOwner(own[h]), FALSE)
  /\ Enter("win", <<NextInv>>)
  /\ UNCHANGED <<items, frameVars, actVars, pinv, cyc, over>>

\* SequenceWindow.FinishWindow advances by occurrence once nothing blocks it;
\* a plan has no windows and advances by exact frame. AwaitingCompletion
\* advances the head.
CloseWindow ==
  LET h == items[1] IN
  /\ Idle /\ Window(h) /\ (Plan(h) \/ ~Blocks(occ[h]))
  /\ AdvanceAt(1) /\ pc' = "sort"
  /\ UNCHANGED <<kind, occ, own, permit, deps, depth, applied, prereq, actid, isegf,
                 treeVars, actVars, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc, over>>
FinishAwait ==
  /\ Idle /\ stage[items[1]] = "await" /\ AdvanceAt(1) /\ pc' = "sort"
  /\ UNCHANGED <<kind, occ, own, permit, deps, depth, applied, prereq, actid, isegf,
                 treeVars, actVars, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc, over>>

\* rr:ability.step.3: the body applies, as a procedure or as an invocation.
Apply ==
  LET h == items[1] IN
  /\ Idle /\ stage[h] = "apply" /\ permit[h] # "open"
  /\ applied' = [applied EXCEPT ![h] = @ + 1]
  /\ \/ Enter("apply", <<>>) /\ UNCHANGED <<ist, treeVars, decisions>>
     \/ /\ ~Plan(h) /\ CanBegin /\ decisions < MaxDecisions /\ decisions' = decisions + 1
        /\ Begin(NextInv, h, occ[h], LiveOwner(own[h]), FALSE) /\ Enter("apply", <<NextInv>>)
  /\ UNCHANGED <<items, stage, kind, occ, own, permit, deps, depth, prereq, actid,
                 iframes, isegf, actVars, pinv, cyc, over>>

\* AbilityExecutions.Resume (AbilityExecutions.cs:146) at the head: a plan
\* continuation, or a character power step at its Apply.
Resume ==
  LET h == items[1]
      i == own[h] IN
  /\ Idle /\ kind[h] \in Permitted /\ stage[h] = "apply" /\ permit[h] = "open"
  /\ deps[h] \cap iframes[i] = {}
  /\ \A j \in Kids(i) : defer[j]
  /\ bnd[i] # 0 => bnd[i] = h /\ bw[i] \notin Live   \* AbilityResponseBoundary.RequireFinished
  /\ permit' = [permit EXCEPT ![h] = "used"] /\ applied' = [applied EXCEPT ![h] = @ + 1]
  /\ iframes' = [iframes EXCEPT ![i] = @ \ {h}]
  /\ iseg' = [iseg EXCEPT ![i] = h] /\ isegf' = [isegf EXCEPT ![i] = {}]
  /\ ist' = [ist EXCEPT ![i] = "running"] /\ defer' = [defer EXCEPT ![i] = FALSE]
  /\ bnd' = [bnd EXCEPT ![i] = 0] /\ bw' = [bw EXCEPT ![i] = 0] /\ bk' = [bk EXCEPT ![i] = 0]
  /\ Enter("resume", <<i>>)
  /\ UNCHANGED <<items, stage, kind, occ, own, deps, depth, prereq, actid,
                 ihost, iocc, iparent, batch, bhead, actVars, pinv, decisions, cyc, over>>

\* Card effects inside an entry; each costs one decision. Register
\* (AbilityExecutions.cs:196) owns a new frame by its continuation, else the
\* running invocation, else the procedure's owner.
Owner == IF stack # <<>> THEN Top ELSE LiveOwner(own[h0])
Fr(id, k, st, o, ow, pm, dp, aid, pq) ==
  [id |-> id, kind |-> k, st |-> st, occ |-> o, own |-> ow, permit |-> pm,
   deps |-> dp, actid |-> aid, prereq |-> pq]
NewFrames(S) ==
  LET ids == {r.id : r \in S}
      R(f) == CHOOSE r \in S : r.id = f
      mine(i) == {r.id : r \in {x \in S : x.own = i}} IN
  /\ stage' = [f \in Ids |-> IF f \in ids THEN R(f).st ELSE stage[f]]
  /\ kind' = [f \in Ids |-> IF f \in ids THEN R(f).kind ELSE kind[f]]
  /\ occ' = [f \in Ids |-> IF f \in ids THEN R(f).occ ELSE occ[f]]
  /\ own' = [f \in Ids |-> IF f \in ids THEN R(f).own ELSE own[f]]
  /\ permit' = [f \in Ids |-> IF f \in ids THEN R(f).permit ELSE permit[f]]
  /\ deps' = [f \in Ids |-> IF f \in ids THEN R(f).deps ELSE deps[f]]
  /\ actid' = [f \in Ids |-> IF f \in ids THEN R(f).actid ELSE actid[f]]
  /\ prereq' = [f \in Ids |-> IF f \in ids THEN R(f).prereq ELSE prereq[f]]
  /\ depth' = [f \in Ids |-> IF f \in ids THEN depth[h0] + 1 ELSE depth[f]]
  /\ iframes' = [i \in Invs |-> iframes[i] \cup mine(i)]
  /\ isegf' = [i \in Invs |-> isegf[i] \cup mine(i)]
Busy ==
  /\ pc = "body" /\ decisions < MaxDecisions
  /\ depth[h0] < MaxDepth /\ (stack # <<>> \/ ~Plan(h0))
  /\ decisions' = decisions + 1
\* After registering a continuation the running invocation may register only
\* more plain continuations (EachPlayerEffects.cs:103), then suspends.
Body == Busy /\ Running \notin ylds \cup cyl
\* A rules procedure's own steps carry its activation id; card effects do not.
Inherit == IF stack = <<>> THEN actid[h0] ELSE 0
Keep == <<applied, ist, treeVars, actVars, pc, h0, entry, stack, pinv, cyc, over>>

\* Agenda.Then (Agenda.cs:267) and Now (AgendaActivationScheduling.cs:115).
ThenOp ==
  LET c == NextId IN
  /\ Body /\ Free(1)
  /\ scheduled' = scheduled + 1
  /\ items' = InsertAt(items, Min(scheduled + 1, Len(items)), <<c>>)
  /\ NewFrames({Fr(c, "step", "int", c, Owner, "none", {}, Inherit, 0)})
  /\ UNCHANGED <<ylds, cyl, Keep>>
NowOp ==
  LET c == NextId IN
  /\ Body /\ Free(1)
  /\ scheduled' = 0 /\ items' = <<c>> \o items
  /\ NewFrames({Fr(c, "step", "int", c, Owner, "none", {}, Inherit, 0)})
  /\ UNCHANGED <<ylds, cyl, Keep>>

\* ThenContinuation (AgendaContinuationScheduling.cs:15), or a character power
\* step that resumes the invocation at its Apply. Its permit's Dependencies
\* are the segment registered so far, earlier continuations included.
ContOp(k) ==
  LET A == Top
      c == NextId IN
  /\ Busy /\ stack # <<>> /\ A \notin ylds /\ (k = "pow" => A \notin cyl) /\ Free(1)
  /\ scheduled' = scheduled + 1
  /\ items' = InsertAt(items, Min(scheduled + 1, Len(items)), <<c>>)
  /\ NewFrames({Fr(c, k, IF k = "cont" THEN "apply" ELSE "int",
                   IF k = "cont" THEN iocc[A] ELSE c, A, "open", Segment(A), 0, 0)})
  /\ IF k = "cont" THEN cyl' = cyl \cup {A} /\ UNCHANGED ylds
     ELSE ylds' = ylds \cup {A} /\ UNCHANGED cyl
  /\ UNCHANGED Keep

\* AfterResponseWindow (ResponseContinuationScheduling.cs:9): a continuation,
\* and optionally its consequential-damage prerequisite, after the exact live
\* owner it ran in.
BoundaryOp ==
  LET A == Top IN
  /\ Body /\ stack # <<>> /\ bnd[A] = 0
  /\ \E w \in Live, withK \in BOOLEAN :
       LET k == NextId
           c == IF withK THEN FreeAfter(k) ELSE NextId
           kc == IF withK THEN {k} ELSE {} IN
       /\ own[w] = A /\ ~Plan(w) /\ stage[w] # "int" /\ occ[w] # iocc[A]
       /\ Free(IF withK THEN 2 ELSE 1)
       /\ items' = InsertAt(items, Pos(w), IF withK THEN <<k, c>> ELSE <<c>>)
       /\ NewFrames({Fr(c, "cont", "apply", iocc[A], A, "open", Segment(A) \cup {w} \cup kc, 0, 0)}
                    \cup (IF withK THEN {Fr(k, "csq", "int", k, A, "none", {}, 0, 0)} ELSE {}))
       /\ bnd' = [bnd EXCEPT ![A] = c] /\ bw' = [bw EXCEPT ![A] = w]
       /\ bk' = [bk EXCEPT ![A] = IF withK THEN k ELSE 0]
  /\ scheduled' = 0 /\ ylds' = ylds \cup {A}
  /\ UNCHANGED <<applied, ist, ihost, iocc, iparent, iseg, defer, batch, bhead,
                 actVars, pc, h0, entry, stack, cyl, pinv, cyc, over>>

\* ThenActivation, NowActivation (AgendaActivationScheduling.cs:30, :157) and,
\* for an invocation, AfterActivations (:177) then Suspend. Initiated during
\* another activation and not "first", the pair goes after that activation's
\* sentinel and the invocation is deferred (AbilityResolutionEffectChoices.cs:167).
ActivationOp ==
  LET A == Running
      a == acount + 1
      r == NextId
      fn == FreeAfter(r)
      c == FreeAfter(fn)
      e == actid[items[1]] IN
  /\ Body /\ items # <<>> /\ acount < MaxAct /\ Free(IF A # 0 THEN 3 ELSE 2)
  /\ e # 0 => afin[e] \in Live                       \* CompletionIndex throws
  /\ \E first \in BOOLEAN :
       LET during == e # 0 /\ ~first
           pair == IF during THEN InsertAt(items, Pos(afin[e]), <<r, fn>>)
                   ELSE IF first THEN <<r, fn>> \o items
                   ELSE InsertAt(items, Min(scheduled + 1, Len(items)), <<r, fn>>)
           deferred == A # 0 /\ during /\ ~FaultNoDeferral IN
       /\ first => e # 0
       /\ items' = IF A = 0 THEN pair ELSE InsertAt(pair, IndexIn(pair, fn), <<c>>)
       /\ scheduled' = IF during THEN scheduled ELSE IF first THEN 0 ELSE scheduled + 2
       /\ NewFrames({Fr(r, "act", "int", r, Owner, "none", {}, a, 0),
                     Fr(fn, "fin", "int", fn, Owner, "none", {}, a, 0)}
                    \cup (IF A = 0 THEN {}
                          ELSE {Fr(c, "cont", "apply", iocc[A], A, "open", Segment(A) \cup {r, fn}, 0, 0)}))
       /\ defer' = IF deferred THEN [defer EXCEPT ![A] = TRUE] ELSE defer
       /\ aenc' = [aenc EXCEPT ![a] = IF during THEN e ELSE 0]
  /\ acount' = a /\ aroot' = [aroot EXCEPT ![a] = r] /\ afin' = [afin EXCEPT ![a] = fn]
  /\ acont' = [acont EXCEPT ![a] = IF A # 0 THEN c ELSE 0]
  /\ ylds' = IF A # 0 THEN ylds \cup {A} ELSE ylds
  /\ UNCHANGED <<applied, ist, ihost, iocc, iparent, iseg, bnd, bw, bk, batch, bhead,
                 pc, h0, entry, stack, cyl, pinv, cyc, over>>

\* Cancel(owner, occurrence) and CancelConsequentialDamage
\* (AgendaAdvancement.cs:139, :172): remove an unstarted step. Only a window
\* entry cancels its own head (SequenceWindow.cs:95-107), and not from inside a
\* nested batch, whose defeat continuation needs that head (DefeatScheduling.cs:15).
CancelOp ==
  /\ Body
  /\ \E f \in Live :
       LET o == own[f]
           fr == IF o = 0 THEN iframes ELSE [iframes EXCEPT ![o] = @ \ {f}]
           at == Pos(f) - 1 IN
       /\ kind[f] \in {"step", "act", "csq"} /\ stage[f] = "int"
       /\ f # items[1] \/ (entry = "win" /\ f = h0)
       /\ \A j \in Elems(stack) : batch[j] => f # bhead[j]
       /\ items' = Without(items, {f}) /\ stage' = [stage EXCEPT ![f] = "gone"]
       /\ iframes' = fr /\ ist' = Up(ist, fr, o)
       /\ scheduled' = IF at = 0 THEN 0 ELSE IF at <= scheduled THEN scheduled - 1 ELSE scheduled
  /\ UNCHANGED <<kind, occ, own, permit, deps, depth, applied, prereq, actid, isegf,
                 treeVars, actVars, pc, h0, entry, stack, ylds, cyl, pinv, cyc, over>>

\* DefeatInterruption.Begin (DefeatInterruption.cs:9): a would-defeat batch
\* with its own occurrence, nested under whatever is running.
BatchOp ==
  LET j == NextInv IN
  /\ Body /\ items # <<>> /\ CanBegin /\ Free(1)
  /\ Begin(j, IF stack # <<>> THEN iseg[Top] ELSE h0, MaxIds + j, Owner, TRUE)
  /\ stack' = Append(stack, j)
  /\ UNCHANGED <<items, frameVars, actVars, pc, h0, entry, ylds, cyl, pinv, scheduled, cyc, over>>

Effect == ThenOp \/ NowOp \/ ContOp("cont") \/ ContOp("pow") \/ BoundaryOp
          \/ ActivationOp \/ CancelOp \/ BatchOp

\* Suspend's guard (AbilityExecutions.cs:169): the invocation owns a frame
\* carrying its unconsumed permit.
OwnsOpenPermit(i) == \E f \in iframes[i] : permit[f] = "open"

\* The running invocation stops: Complete, or Suspend once it registered a
\* continuation (AbilityExecutions.cs:180, :169). Seeded fault (f): a caller
\* also suspends with only plain owned work, and Suspend asks only for some
\* owned frame.
EndInv ==
  LET t == Top IN
  /\ pc = "body" /\ stack # <<>>
  /\ \/ t \notin ylds \cup cyl /\ ist' = [ist EXCEPT ![t] = "completing"]
     \/ /\ t \in ylds \cup cyl \/ FaultSuspendOwnedWork
        /\ IF FaultSuspendOwnedWork THEN iframes[t] # {} ELSE OwnsOpenPermit(t)
        /\ ist' = [ist EXCEPT ![t] = "suspended"]
  /\ stack' = SubSeq(stack, 1, Len(stack) - 1) /\ pc' = "position" /\ pinv' = t
  /\ UNCHANGED <<items, frameVars, iframes, isegf, treeVars, actVars,
                 h0, entry, ylds, cyl, decisions, scheduled, cyc, over>>

\* PositionOwnedWork, CompleteOwnedInvocation, then for an unfinished batch
\* DefeatScheduling.Finalize: the defeat goes before the frame it began under.
PositionStep ==
  LET t == pinv
      p == Position(t)
      st == IF ist[t] = "completing" THEN Up(ist, iframes, t) ELSE ist
      d == NextId IN
  /\ pc = "position" /\ pc' = "body"
  /\ cyc' = (cyc \/ p.bad) /\ ist' = st
  /\ batch' = [batch EXCEPT ![t] = FALSE]    \* Finalize runs once, after RunBatch
  /\ IF batch[t] /\ st[t] # "complete"
     THEN /\ bhead[t] \in Elems(p.out)
          /\ items' = InsertAt(p.out, IndexIn(p.out, bhead[t]) - 1, <<d>>)
          /\ NewFrames({Fr(d, "defeat", "apply", occ[bhead[t]], Owner, "none", {}, 0, t)})
     ELSE items' = p.out /\ UNCHANGED <<stage, kind, occ, own, permit, deps, depth, prereq,
                                       actid, iframes, isegf>>
  /\ UNCHANGED <<applied, ihost, iocc, iparent, iseg, defer, bnd, bw, bk, bhead,
                 actVars, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, over>>

EndBody == pc = "body" /\ stack = <<>> /\ pc' = "settle"
           /\ UNCHANGED <<items, frameVars, ist, iframes, isegf, treeVars, actVars,
                          h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc, over>>

\* Applied (AgendaAdvancement.cs:114): wait for owned work, else advance the
\* exact frame. A window stays open after an ability (rr:interrupt.5); a
\* cancelled head is not advanced (SequenceWindow.cs:95).
Settle ==
  /\ pc = "settle" /\ pc' = "sort"
  /\ IF h0 \notin Live \/ entry = "win" THEN UNCHANGED <<items, stage, ist, iframes>>
     ELSE IF OwnsUnfinished(h0) /\ stage[h0] = "apply"
     THEN stage' = [stage EXCEPT ![h0] = "await"] /\ UNCHANGED <<items, ist, iframes>>
     ELSE AdvanceAt(Pos(h0))
  /\ UNCHANGED <<kind, occ, own, permit, deps, depth, applied, prereq, actid, isegf,
                 treeVars, actVars, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc, over>>

\* ProcedureScope.Dispose (AbilityExecutions.cs:39) reorders the whole agenda.
SortStep ==
  LET s == ByDeps(items) IN
  /\ pc = "sort" /\ pc' = "idle"
  /\ items' = (IF s.bad THEN items ELSE s.out) /\ cyc' = (cyc \/ s.bad)
  /\ UNCHANGED <<frameVars, ist, iframes, isegf, treeVars, actVars,
                 h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, over>>

\* rr:winning-the-game: Agenda.Abandon (AgendaAdvancement.cs:201) between entries.
Abandon ==
  /\ pc = "idle" /\ items # <<>> /\ ~cyc /\ ~over /\ over' = TRUE /\ items' = <<>>
  /\ ist' = [i \in Invs |-> IF ist[i] \in Begun THEN "abandoned" ELSE ist[i]]
  /\ UNCHANGED <<frameVars, iframes, isegf, treeVars, actVars,
                 pc, h0, entry, stack, ylds, cyl, pinv, decisions, scheduled, cyc>>

Terminal == pc = "idle" /\ (items = <<>> \/ over)
Done == Terminal /\ UNCHANGED vars
Next == WindowAbility \/ CloseWindow \/ FinishAwait \/ Apply \/ Resume \/ Effect
        \/ EndInv \/ PositionStep \/ EndBody \/ Settle \/ SortStep \/ Abandon \/ Done
\* Players keep answering: weak fairness on Next. Outside a deadlock, which TLC
\* reports on its own, only a terminal state has no step that changes vars, so
\* WF_vars(Next) is written without ENABLED, which TLC evaluates slowly here.
Spec == Init /\ [][Next]_vars /\ ([]<><<Next>>_vars \/ <>[]Terminal)

Between == pc = "idle" /\ ~over

\* A parent completes only after its owned frames and children
\* (CompleteOwnedInvocation, AbilityExecutions.cs:270).
CompletionPropagates ==
  \A i \in Invs : ist[i] = "complete" =>
    iframes[i] = {} /\ \A j \in Invs : iparent[j] = i => ist[j] \notin Begun

\* architecture-invariants.md:22: work a child adds after its parent suspends
\* keeps every owner up the chain unfinished. A consumed continuation keeps its
\* ExecutionOwner but leaves the owner's Frames (AbilityExecutions.cs:160).
ChildExtendsAfterParentSuspends ==
  ~over => \A i \in Invs : iframes[i] # {} => \A a \in Anc(i) : ist[a] \in Begun

\* A window waits for every frame its occurrence's unfinished invocations own
\* (WindowPrerequisites, AbilityExecutions.cs:230): those frames come first.
ResponsesAfterOwnedDescendants ==
  Between => \A w \in Live : ~Plan(w) /\ Window(w) =>
    \A f \in WinPre(occ[w]) \cap Live : Pos(f) < Pos(w)

\* rr:activation.8: an activation initiated during another resolves after the
\* current one finishes; rr:activation.7: the deferred ability's continuation
\* waits with it.
DeferredActivationStaysBehind ==
  Between => \A a \in Acts : aenc[a] # 0 /\ afin[aenc[a]] \in Live =>
    \A f \in {aroot[a], afin[a], acont[a]} \cap Live : Pos(f) > Pos(afin[aenc[a]])

\* A permit resumes once; a step's body applies once (rr:triggering-condition.1).
ContinuationPermitSingleUse == \A f \in Ids : applied[f] <= 1

NoDependencyCycle == ~cyc

\* rr:would, rr:interrupt: the would-defeat batch resolves before the defeat.
WouldInterruptsFirst ==
  /\ \A d \in Ids : kind[d] = "defeat" /\ applied[d] > 0 => ist[prereq[d]] = "complete"
  /\ Between => \A d \in Live : kind[d] = "defeat" =>
       \A f \in AllF(prereq[d]) \cap Live : Pos(f) < Pos(d)

\* AbilityExecutions.cs:261: an unconsumed continuation stays on the agenda.
NoDiscardedContinuation == ~over => \A f \in Ids : permit[f] = "open" => f \in Live

\* Only Resume ends a suspension, so a suspended invocation keeps a frame whose
\* permit can resume it (Suspend's guard, AbilityExecutions.cs:169).
SuspendedOwnsPermit == \A i \in Invs : ist[i] = "suspended" => OwnsOpenPermit(i)

\* rr:winning-the-game: afterwards nothing runs and nothing can resume.
AbandonClears ==
  over => items = <<>> /\ stack = <<>> /\ \A i \in Invs : ist[i] \notin Begun

\* Only a finished body completes; a suspended invocation leaves suspension
\* only by resuming or being abandoned, never by a cancel.
CancelNeverCompletesParent ==
  [][\A i \in Invs :
       /\ ist[i] = "suspended" => ist'[i] \in {"suspended", "running", "abandoned"}
       /\ ist[i] # "complete" /\ ist'[i] = "complete" => ist[i] = "completing"]_vars

\* Liveness, players answering: a suspended invocation resumes or is abandoned.
SuspendedResolves ==
  \A i \in Invs : ist[i] = "suspended" ~> ist[i] \in {"running", "abandoned"}
=============================================================================
