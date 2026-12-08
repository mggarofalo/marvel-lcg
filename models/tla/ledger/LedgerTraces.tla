----------------------------- MODULE LedgerTraces -----------------------------
\* The request sequences behind the ledger conformance traces
\* (tests/Marvel.Server.Tests/Ledger/). It runs LedgerHistory's accepted
\* requests, narrowed to what one fixed scenario realizes, names each request
\* concretely and prints every sequence it reaches as one JSON line;
\* tools/ledger-traces.ps1 turns the printed lines into the dataset.
\*
\* A refused request leaves the ledger as it was, so a trace does not branch on
\* one. Before each accepted request, and at the end, a trace probes the
\* refusals the model offers in that state: stale for each operation, a
\* failed decision, and one request for every guard refusal undo, redo and
\* reorder can give there. Each probe is a step of HistoryNext by
\* construction (`Refused` of an outcome `MoveRefusal` or `ReorderRefusal`
\* gives), and TracesRefineHistory checks every accepted step against it.
\*
\* Narrowings, each our choice because the fixed scenario cannot realize the
\* other branch deterministically:
\*   - one turn (MaxTurn = 1): a second turn needs an end-turn unit, which is
\*     turn_control, and the model does not know roles;
\*   - a dependent answer comes from the seat that opened the unit;
\*   - undo, redo and reorder never fail in replay, since every unit stays
\*     legal in any order; `failed` is a decision the prompt does not offer;
\*   - a reorder derives no exposure in the rewritten range. Each scenario
\*     unit exposes only by its own draw, and no unit after the frontier drew
\*     (NoExposureBeyondFrontier).
EXTENDS LedgerHistory, TLC

VARIABLE trail  \* the requests so far, each a JSON object

traceVars == <<historyVars, trail>>
\* What every guard reads: each unit's seats, size, exposure and status, the
\* cursor and the frontier. Unit ids and the game only tell the fold's
\* decisions apart, and the theory cannot observe them, so two states that
\* differ only there have the same future refusals and one trace stands for
\* both. The newest accepted request is kept, with its seat and arguments,
\* so every distinct accepted request into a state ends a trace of its own,
\* even one that returns to a state already reached another way. As in HistoryView, the revision is left out: every accepted step
\* advances it, so BFS keeps the representative with the most bound left.
GuardView ==
  <<[i \in 1..Len(units) |-> <<units[i].seats, units[i].steps, units[i].exposes,
                                units[i].complete>>], cursor, frontier,
    IF trail = <<>> THEN "" ELSE trail[Len(trail)]>>

Q(s) == "\"" \o s \o "\""
B(b) == IF b THEN "true" ELSE "false"
N(n) == ToString(n)
RECURSIVE JoinFrom(_, _)
JoinFrom(seq, i) == IF i > Len(seq) THEN "" ELSE "," \o seq[i] \o JoinFrom(seq, i + 1)
Items(seq) == IF seq = <<>> THEN "" ELSE seq[1] \o JoinFrom(seq, 2)
List(seq) == "[" \o Items(seq) \o "]"
Obj(seq) == "{" \o Items(seq) \o "}"
F(k, v) == Q(k) \o ":" \o v

\* What the theory compares after a request: its outcome and the ledger.
Expect(outcome, rev, cur, fr, us) ==
  F("expect", Obj(<<F("outcome", Q(outcome)), F("revision", N(rev)), F("cursor", N(cur)),
                    F("frontier", N(fr)),
                    F("units", List([i \in 1..Len(us) |->
                                      Q(IF us[i].complete THEN "complete" ELSE "open")]))>>))
Step(op, seat, fresh, args, outcome, rev, cur, fr, us) ==
  Obj(<<F("op", Q(op)), F("seat", N(seat)), F("fresh", B(fresh))>> \o args
      \o <<Expect(outcome, rev, cur, fr, us)>>)

\* A refused probe in the current state.
Probe(op, seat, fresh, args, outcome) ==
  Step(op, seat, fresh, args, outcome, revision, cursor, frontier, units)

OrderArgs(order, lo, hi) ==
  <<F("order", List([j \in 1..(hi - lo + 1) |-> N(order[lo + j - 1])]))>>
Ranges == {r \in (1..cursor) \X (1..cursor) : r[1] < r[2]}

\* The guard refusals in the order the C# checks them.
MoveOutcomes == <<"history_direction", "history_open", "history_authority", "history_frontier">>
ReorderOutcomes == <<"history_open", "history_authority", "history_frontier", "reorder_kind">>
InOrder(all, present) == LET In(o) == o \in present IN SelectSeq(all, In)

\* One request per guard refusal, the first CHOOSE finds, so a probe set is a
\* function of the state alone.
MoveProbes(op) ==
  LET refusal(s, t) == MoveRefusal(op = "undo", s, t)
      pairs == Seats \X (0..Len(units))
      outcomes == {refusal(p[1], p[2]) : p \in pairs}
      ordered == InOrder(MoveOutcomes, outcomes) IN
  [i \in DOMAIN ordered |->
     LET p == CHOOSE p \in pairs : refusal(p[1], p[2]) = ordered[i] IN
     Probe(op, p[1], TRUE, <<F("cursor", N(p[2]))>>, ordered[i])]
ReorderProbes ==
  LET triples == {<<s, r>> : s \in Seats, r \in Ranges}
      outcomes == {ReorderRefusal(t[1], t[2][1], t[2][2]) : t \in triples}
      ordered == InOrder(ReorderOutcomes, outcomes) IN
  [i \in DOMAIN ordered |->
     LET t == CHOOSE t \in triples : ReorderRefusal(t[1], t[2][1], t[2][2]) = ordered[i]
         lo == t[2][1]
         hi == t[2][2] IN
     Probe("reorder", t[1], TRUE,
           OrderArgs(CHOOSE o \in Rotations(lo, hi) : TRUE, lo, hi), ordered[i])]
Probes ==
  <<Probe("resolve", 1, FALSE, <<>>, "stale_history"),
    Probe("resolve", 1, TRUE, <<F("offered", B(FALSE))>>, "failed"),
    Probe("undo", 1, FALSE, <<F("cursor", N(cursor))>>, "stale_history"),
    Probe("redo", 1, FALSE, <<F("cursor", N(cursor))>>, "stale_history"),
    Probe("reorder", 1, FALSE, <<F("order", "[2,1]")>>, "stale_history")>>
  \o MoveProbes("undo") \o MoveProbes("redo") \o ReorderProbes

\* An accepted request, after the probes of the state it starts from.
Accept(op, seat, args) ==
  trail' = trail \o Probes \o
    <<Step(op, seat, TRUE, args, "ok", revision', cursor', frontier', units')>>

TraceInit == HistoryInit /\ trail = <<>>

\* x and c pick the scenario's action.
TResolve ==
  \E s \in Seats, x, c \in BOOLEAN :
    /\ Open => s \in units[cursor].seats
    /\ Resolve(s, x, c, 1)
    /\ Accept("resolve", s, <<F("exposes", B(x)), F("complete", B(c))>>)

TMove(op) ==
  \E s \in Seats, t \in 0..Len(units) :
    /\ MoveRefusal(op = "undo", s, t) = "none"
    /\ Request(op, TRUE, "ok") /\ Mutates
    /\ cursor' = t
    /\ game' = FoldN(units, t)
    /\ UNCHANGED <<units, frontier>>
    /\ Accept(op, s, <<F("cursor", N(t))>>)

TReorder ==
  \E s \in Seats, r \in Ranges :
    \E order \in Rotations(r[1], r[2]) :
      LET next == Rewritten(r[1], r[2], order, [i \in r[1]..cursor |-> FALSE]) IN
      /\ ReorderRefusal(s, r[1], r[2]) = "none"
      /\ Request("reorder", TRUE, "ok") /\ Mutates
      /\ units' = next
      /\ frontier' = LastExposure(next)
      /\ game' = FoldN(next, cursor)
      /\ UNCHANGED cursor
      /\ Accept("reorder", s, OrderArgs(order, r[1], r[2]))

TraceNext == TResolve \/ TMove("undo") \/ TMove("redo") \/ TReorder

\* A trace ends where no accepted request extends it: TLC must not call that
\* stuck.
TraceSpec ==
  TraceInit /\ [][TraceNext \/ (~ENABLED TraceNext /\ UNCHANGED traceVars)]_traceVars

TracesRefineHistory == [][HistoryNext]_historyVars

\* Prints every trace once, as TLC first reaches its last state.
Emit == PrintT("trace " \o List(trail \o Probes))
=============================================================================
