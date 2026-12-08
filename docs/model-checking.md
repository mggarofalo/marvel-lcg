# Model checking

Some engine machinery is right or wrong because of *ordering*: which agenda
frame advances when, whether a suspended ability resumes after its
dependencies, whether a continuation can be dropped. A unit test checks the
orders someone thought to write down. A TLA+ model, checked by TLC, checks
every order reachable within its bounds. The models live in
[`models/tla/`](../models/tla/README.md), outside `specs/`, which
`GherkinFormatTests` owns.

## What a model proves

A clean run proves that, **within the stated bounds**, no reachable state of
the *model* violates its invariants or its action properties, and that no
reachable state is stuck. Each part of that sentence limits the claim:

- **Within the bounds.** Each `.cfg` fixes small constants: frames on the
  agenda at once, invocations, nesting depth, decisions. A bug that needs one
  more frame than the bound allows is not found. Each model's README states
  its bounds.
- **Of the model.** A model is a hand-written abstraction of named C# methods.
  It is only as faithful as that abstraction. Each model's README lists what it
  leaves out and what it assumes. When the C# changes, the model does not
  change with it; the line references in
  [the property map](../models/tla/README.md#properties-and-the-c-that-guards-them)
  are how a reader notices.
- **Its properties.** TLC checks the invariants and properties listed in the
  `.cfg` and nothing else.

A model is **never rule authority**. The Rules Reference decides what the game
does (non-negotiable 1 in [AGENTS.md](../AGENTS.md)). A model checks that the
engine's own machinery keeps the orderings the engine's guards are there to
keep; where a property comes from a clause, it names the clause the C# already
cites, and where it does not, it says the choice is the engine's.

## Why the expected counts are recorded

A clean configuration records its distinct-state count and search depth, and
the check fails on any other value. A change that makes the model smaller
(a stronger guard, a typo in a bound, a disabled action) would otherwise keep
passing while checking less. When a deliberate change moves the count, update
the `.cfg` in the same commit and say why.

Each model also carries seeded-fault configurations that re-enable one bug the
C# guards against. They must fail, with a named property and a counterexample
of a recorded length. A property that stops catching its seeded fault has
stopped meaning anything.

## The toolchain

`models/tla/toolchain.lock` pins `tla2tools.jar` by URL and SHA-256 and the JRE
by vendor and major version. `tools/tla-check.ps1` refuses to run with anything
else. The jar is downloaded once into a per-user cache and verified on every
run, so later runs need no network and a changed jar fails rather than runs.

The pin is a non-prerelease GitHub release of `tlaplus/tlaplus`. Our choice:
the prerelease tags (`v1.8.0`, `rolling`) are rebuilt in place, so their URL
does not name one jar. Moving the pin means downloading the new jar, recording
its hash, rerunning every model, and updating any count that moves.

Java is a tool here, as Lizard is for the complexity gate. Nothing on a game
path depends on it, and neither the .NET build nor any test lane needs it:
the ledger conformance traces are generated with TLC and checked in, so the
theory that runs them reads only the file. The check is not part of any test
lane.

## Conformance traces

A model abstracts named C#, and nothing in the model notices when that C#
changes. The ledger closes the gap the other way:
`models/tla/ledger/LedgerTraces.tla` prints request sequences from
`LedgerHistory`, `tools/ledger-traces.ps1` keeps them as a Generated dataset
with a `-Check` gate, and `LedgerConformanceTests` drives a public
`EngineHost` through every one. See
[the dataset's README](../tests/Marvel.Server.Tests/Ledger/Traces/README.md).

## In CI

The `TLA+ models` job in `ci.yml` runs `tla-check-tests.ps1`, which runs
`tla-check.ps1 -All` first and fails with its output unless every model meets
its expectation, when a pull request or push to `main` touches `models/tla/`,
the C# the models abstract (the agenda, invocation ownership and ordering,
response continuations, defeat interruption, `src/Marvel.Session/`, and the
server's resolution, history, history authority, lifecycle, hosted session,
session store and transaction), the two scripts, or the workflow itself. Each model runs once
per job: our choice, as a separate `-All` step would only repeat the same
checks inside the ten-minute ceiling. The `tla` filter of the
`Select CI scope` job holds the list; a model that abstracts new C# adds its
paths there. The job then runs `ledger-traces.ps1 -Check`, which runs
`LedgerTraces` once more and fails unless the checked-in traces are exactly
what it prints; the filter also covers that script, `tla-toolchain.ps1` and
the traces. TLC is platform-neutral, so routine runs check once on Linux and
exhaustive certification repeats the job on Windows.

CI installs Temurin 21 and caches the jar under a key that names the lock's
SHA-256, so a moved pin misses the cache and downloads afresh. A restored jar
is still hash-checked on every run. The job has a ten-minute ceiling.

It is not a required check. Our choice: it becomes one after it has passed on
ten consecutive pull requests that trigger it.

## Running

```sh
pwsh tools/tla-check.ps1 -All
pwsh tools/tla-check.ps1 -Model AgendaE1 -Java /path/to/jdk-21/bin/java
pwsh tools/tla-check-tests.ps1
```

TLC runs with one worker, so counts and counterexamples are reproducible, and
with its metadata in a temporary directory, so a run leaves `git status` clean
(non-negotiable 9). Deadlock checking stays on: the models encode an engine
exception as a disabled action, so a deadlock is a state where the engine
would throw.
