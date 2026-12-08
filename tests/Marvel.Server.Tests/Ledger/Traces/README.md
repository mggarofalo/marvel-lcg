# Ledger conformance traces

**Kind: Generated.** `ledger-traces.ndjson` is written by
`pwsh tools/ledger-traces.ps1` from
[`models/tla/ledger/LedgerTraces.tla`](../../../../models/tla/ledger/LedgerTraces.tla)
and its `LedgerTraces.export.cfg`, using the TLC that
`models/tla/toolchain.lock` pins. Regenerating gives the same bytes;
`pwsh tools/ledger-traces.ps1 -Check` fails on any difference and runs in the
TLA+ models CI job. Never edit the file by hand. Nothing here is rule
authority: every property the traces check is the ledger's own choice
([docs/session-ledger.md](../../../../docs/session-ledger.md)).

`LedgerConformanceTests` runs each line through a public `EngineHost` on a
`MemorySessionStore`. After every request it compares the outcome and the
save's revision, cursor, edit frontier and unit statuses with the model's.

## Format

One trace per line: a JSON array of requests, in order. Seats count from 1,
units from 1 and cursors from 0, all after the scenario's setup.

| Field | Meaning |
|---|---|
| `op` | `resolve`, `undo`, `redo` or `reorder` |
| `seat` | the seat whose capability sends it |
| `fresh` | whether `ExpectedRevision` is the live revision |
| `exposes`, `complete` | an accepted `resolve`: whether its decision draws, and whether its unit completes |
| `offered` | `false` on a `resolve` whose decision the prompt does not offer |
| `cursor` | `undo` and `redo`: the target cursor |
| `order` | `reorder`: the units, in their new order, for the positions they rewrite |
| `expect` | `outcome` (`ok`, a refusal code, or `failed`), `revision` (accepted requests so far), `cursor`, `frontier` and `units` (`open` or `complete`, every unit in the save) |

## What a trace covers

TLC explores `LedgerHistory`'s accepted requests, with 2 seats, 4 units,
2 decisions per unit, 1 turn and at most 4 accepted requests in a trace. It
keeps one trace for each state, as the guards see it, and accepted request
(seat and arguments included) that reached it, so every distinct accepted
undo, redo and reorder appears even when it returns to a state already seen. Before each accepted request and at the
end, a trace probes every refusal the model offers in that state: a stale
request of each kind, a decision the prompt does not offer, and one request
for each guard refusal undo, redo and reorder can give there. The file keeps
only the traces no other trace extends, in ordinal order.

The narrowings that let one fixed scenario realize every trace are listed in
the model's header: one turn, a dependent answer from the seat that opened
the unit, and no replay failure in undo, redo or reorder.

Four accepted requests is our choice, made for time: the 1,066 traces take
about a minute in one test thread, while five gives several thousand and
well over three minutes, more than the integration lane can spend on one theory. Raising
`MaxRevision` in the export configuration and regenerating is the whole
change.

## The scenario

`LedgerScenarioFactory`: Rhino, with Captain Marvel and Spider-Man, seed 7.
Each seat controls four supports whose scripted Actions cost nothing and
never exhaust: one that deals 1 damage to its hero, one that draws, one that
asks its controller to choose between those two, and one that draws and then
asks. Both mulligans keep their hands, so the save starts with two setup
units that expose nothing; model unit `u` is save unit `u + 1` counting from
0, and a model frontier `f` above 0 is `f + 2`.
