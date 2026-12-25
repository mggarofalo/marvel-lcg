# AGENTS.md

Guidance for AI agents working in this repository. **This file is a router.** It
holds the rules you can break without noticing; everything else is a pointer.

## What this repo is

A rules engine for Marvel Champions: The Card Game, in C#. Work is tracked in
the Plane project `MARVEL` — see [docs/plane.md](docs/plane.md).

The accepted executable runtime covers the Core Set and Rise of Red Skull.
Captain America and Wrecking Crew have complete, verified runtime content.
Broader card, rule and ruling datasets remain research inputs outside that boundary. See
[docs/scope.md](docs/scope.md).

```
src/        engine, projections, decision composition, clients and hosts
tests/      the test suite, plus wall probes (projects that must fail to build)
tools/      repo-level scripts, and the six that read a dataset in or out
datasets/   the rules, the cards, and what a scenario is dealt from
specs/      authority-derived executable Core Gherkin, plus inherited drafts
models/     TLA+ models of engine ordering, checked by TLC in CI; never rule authority
docs/       design documents and wire-format specifications
```

The repository began as a fork of a Python implementation of the same game.
None of that code remains, and **none of it is an authority on anything.**

## Put presentation code in the right project

The presentation boundary has distinct jobs. Choose the project by what
the code decides, not by which project currently calls it.

| Project | Owns |
|---|---|
| `Marvel.View` | Visibility filtering and render-safe descriptions of authorized engine results. |
| `Marvel.Decisions` | Drafting an answer from one prompt and calling engine-owned legality functions. |
| `Marvel.Protocol` | Versioned wire contracts and strict serialization. |
| `Marvel.Transport` | Embedded value boundaries and bounded socket framing. |
| `Marvel.Server` | Authoritative sessions, persistence, replay and scope. |
| `Marvel.Server.Host` | Standalone process configuration and lifetime. |
| `Marvel.Desktop` | Embedded/remote desktop composition. |
| `Marvel.Observability` | Privacy-bounded operational records and sinks. |
| `Marvel.Client` | Request lifecycle, response validation and recoverable client state. |
| `Marvel.Godot` | Nodes, controls, gestures, animation, styling and other Godot-specific behavior. |

If code decides whether a game action is legal or changes game state, it belongs
in the engine. A client may ask an engine-owned function whether its current
draft is accepted; it must not reproduce that rule from card text, counters or
the visible board. Read [presentation-layer.md](docs/presentation-layer.md)
before changing these boundary projects.

## Player intent and comprehension

The player expresses a game intention; the interface explains and helps carry
it out; the engine determines what is allowed and what happens. A working
engine decision path is necessary but does not establish a usable interface.
At each decision, the player must understand the situation, who must act, the
available choices, their known costs and consequences, and the next commitment.
These are product requirements, not optional copy or styling improvements.

Use engine-offered actions and visibility-safe semantic facts. If a required
explanation or interaction lacks those facts, extend the owning contract and
its tests; never recreate rules in the renderer. Do not claim product readiness
from passing tests, screenshots, or a coached sequence of clicks alone.

Read the applicable scoped guidance before implementing or reviewing a change,
including when the work is in tests, tools, or docs outside that scope:

| Concern | Guidance |
|---|---|
| Engine offers, cross-layer contracts, protocol and client lifecycle | [src/AGENTS.md](src/AGENTS.md) |
| Visibility-safe meaning and consequence descriptions | [src/Marvel.View/AGENTS.md](src/Marvel.View/AGENTS.md) |
| Prompt-bound draft composition | [src/Marvel.Decisions/AGENTS.md](src/Marvel.Decisions/AGENTS.md) |
| Game interaction, information hierarchy and table behavior | [src/Marvel.Godot/AGENTS.md](src/Marvel.Godot/AGENTS.md) |
| Behavioral evidence and independent product review | [tests/AGENTS.md](tests/AGENTS.md) |
| Scripted native Godot interaction and acceptance tests | [marvel-godot-testing skill](.agents/skills/marvel-godot-testing/SKILL.md) |

These files prescribe acceptance standards; their presence does not certify
that the current implementation meets them. Documentation-only changes do not
constitute implementation or approval of the product behaviors they describe.

Agents own ordinary content and engine acceptance through authority review,
rulings and appropriate behavioral/integration/native evidence. Owner acceptance
is reserved for materially new UI interactions or a concrete unresolved concern
needing human judgment. For UI review, prepare screenshots or video and a
specific Plane review/approval item with focused questions and accessible
evidence; do not assign routine regression discovery to the owner.

## Non-negotiables

These are the rules that cost a day when broken. Nothing else in this file is
as important.

1. **The rulebook decides.** `datasets/rules-reference/entries/*.md` is the
   Rules Reference, vendored and citable by id. A behaviour is right because a
   clause says so, and a test says which clause with `[Rule("rr:...")]`.
   `RuleCitationTests.EveryCitedRuleExists` fails the build on an id that does
   not resolve. Quote the clause in the comment; a citation nobody can read
   without opening the file is half a citation.

2. **Where no rule decides, say the choice is ours.** Wire formats, id
   allocation, the spelling of an event key — the rulebook is silent on all of
   them, so the engine chooses, and the comment says it chose. A reader must be
   able to tell a derived answer from a picked one.

3. **Comments describe the present.** Never what the code used to do, what was
   removed, or what somebody got wrong. History in a comment reads as a live
   alternative. Git holds the past; the file holds the present.

4. **An unimplemented rule raises rather than guesses.**
   `RulesNotImplementedException`, naming what was reached. A board that is
   plausible and wrong is the expensive failure — it passes every test that
   does not know to look.

5. **Determinism is load-bearing.** A seed names a game. Never introduce into a
   gameplay path: wall-clock time or dates; unseeded randomness or any RNG
   other than the seeded one; iteration over an unordered collection where
   order can affect game state; threading or async that touches game state.

6. **The RNG and the state digest are wire formats.** One MT19937 stream,
   seeded once per game, no floating point. `World.Digest()` serialises every
   card. Changing either format changes every game outcome. Both are pinned
   against an authority rather than a recording: `MersenneTwisterTests` holds
   the stream to ISO/IEC 14882 §rand.predef, and `StateDigestTests` holds the
   digest to the spelling it emits.

7. **Printed card text lives in `datasets/cards/`.** It is the joined,
   corrected text. Do not author a card or a spec from anywhere else.

8. **Nothing under `datasets/` may require the network to regenerate**, and
   every dataset says which of three kinds it is. This makes
   [`marvelcdb`](https://github.com/mggarofalo/marvelcdb-cli) an **acquisition
   and research tool, never a build or engine dependency**.

   - *Generated* — rebuildable offline and byte-identically, with a `--check`
     gate. `datasets/cards/` is generated by `tools/Marvel.Cards.Extract` from
     the vendored MarvelSDB snapshot and `datasets/cards/supplement.json`, and
     CI runs `-- check` once per routine run and on both platform legs for
     explicit certification and releases, so a hand edit is a red build.
   - *Vendored* — copied once from a pinned upstream and read as-is, with an
     `UPSTREAM.md` recording the pin. `datasets/marvelsdb/`,
     `datasets/rules-reference/`, `datasets/rules-packs/`,
     `datasets/marvelcdb-faq/`, `datasets/rulings/`.
   - *Authored* — written here because nothing else records it.
     `datasets/setup/` records scenario recipes from rules inserts;
     `datasets/abilities/` records executable interpretations of printed card
     text. Neither has an upstream executable representation to copy.
     **An authored dataset needs a gate**, since it has no regeneration to
     compare against: `SetupDatasetTests` validates setup, while ability
     admission/lowering tests and executable Core transcripts validate the
     ability book. Each dataset's `UPSTREAM.md` identifies its authorities
     and gates.

   A fourth kind is not on offer. If a dataset fits none of these, that is the
   thing to fix.

9. **The test suite never touches the repository.** Running it leaves
   `git status` clean and creates no commits.

10. **Never close or merge a pull request you did not open in this session.** If
    a PR looks like a blocker, report it and stop.

## The tools

Eight, all run by hand and none on any path a game takes.

| | |
|---|---|
| `tools/Marvel.Abilities.Lowered` | records a digest of what each ability face lowers to, which `LoweredAbilityTests` holds the shipped book to; `dump` prints the canonical lowered text to diff. |
| `tools/Marvel.Behavior.Index` | builds, checks and reports the authority-derived behavioral obligation catalog under `specs/behavior/`. |
| `tools/Marvel.Cards.Extract` | builds `datasets/cards/` from the vendored MarvelSDB snapshot. `-- check` is a CI gate. |
| `tools/Marvel.Rules.Harvest` | reads the Rules Reference PDF into `datasets/rules-reference/`. Not a gate: the document is copyrighted and CI has no copy. |
| `tools/Marvel.Rules.Index` | asks the rules corpus questions — `refs` walks the citation graph both ways, `citations` reports what the suite holds the engine to. |
| `tools/Marvel.Rulings.Harvest` | acquires Hall of Heroes pages into a local cache, then builds and checks the vendored rulings index offline. |
| `tools/Marvel.Rules.Packs.Harvest` | reads local expansion PDFs into `datasets/rules-packs/`; its source manifest checks the local PDFs and committed snapshot offline. |
| `tools/Marvel.MarvelCdb.Harvest` | acquires MarvelCDB FAQ entries into a complete local candidate, then writes and checks `datasets/marvelcdb-faq/` offline. |

## Before you touch X, read Y

| Touching | Read first |
|---|---|
| `Marvel.Core.Random`, anything that draws | [rng-contract.md](docs/rng-contract.md) |
| `World.Digest()`, `StateFields`, zone flags, card id allocation | [state-digest-v3.md](docs/state-digest-v3.md) |
| refreshing a vendored snapshot, a new RR version, a new pack | [rules-provenance.md](docs/rules-provenance.md) |
| citing a rule from a test, `[Rule]`, what nothing is held to | [rules-citations.md](docs/rules-citations.md) |
| behavioral obligations, legal Gherkin scenes, executable spec coverage | [behavioral-specification.md](docs/behavioral-specification.md) |
| ability timing, interrupt and response windows, continuous effects | [timing.md](docs/timing.md) |
| `datasets/cards/` | [card-dataset.md](docs/card-dataset.md) |
| `datasets/setup/`, scenario or starter-deck data, setup order | [setup-dataset.md](docs/setup-dataset.md) |
| `Marvel.Content.Behavior`, canonical behavioral game states | [core-scenes.md](docs/core-scenes.md) |
| play areas, game areas, anything resolving by *where a card is* | [places.md](docs/places.md) |
| `Marvel.Rules.Play`, the villain phase, what a revealed card does | [villain-phase.md](docs/villain-phase.md) |
| the player phase, hand size, readying, a player deck running out | [player-phase.md](docs/player-phase.md) |
| a keyword, an icon, a status card, or what the engine does not have | [keywords.md](docs/keywords.md) |
| enemy attacks, defending, damage, a card acting in a window | [enemy-attacks.md](docs/enemy-attacks.md) |
| hero and alter-ego form, changing form, `StateFields.Registered` | [forms.md](docs/forms.md) |
| the card ability DSL, `src/Marvel.Cards`, adding a card to `datasets/abilities/` | [card-dsl.md](docs/card-dsl.md) |
| what the engine tells a client changed | [event-stream.md](docs/event-stream.md) |
| what the engine tells a client the player can do | [affordances.md](docs/affordances.md) |
| saves, deterministic replay, undo, redo, action reordering, session logs or telemetry | [session-ledger.md](docs/session-ledger.md) |
| the supported product boundary | [scope.md](docs/scope.md) |
| implementing a content pack/wave or auditing its research readiness | [marvel-pack-delivery skill](.agents/skills/marvel-pack-delivery/SKILL.md) |
| Presentation, protocol, transport, observability or host composition projects | [presentation-layer.md](docs/presentation-layer.md) |
| launching or smoke-testing the Godot client | [godot-client.md](docs/godot-client.md) |
| releases, artifact versions, signing, compatibility, installation or upgrades | [release-policy.md](docs/release-policy.md) |
| adding a C# project, or changing a `TargetFramework` | [presentation-layer.md](docs/presentation-layer.md#build-boundary) |
| C# type or file layout, class size, parameter lists or type naming | [source-layout.md](docs/source-layout.md) |
| Plane issues, modules, labels, priority | [plane.md](docs/plane.md) |
| why the engine is shaped as it is | [migration.md](docs/migration.md) |
| an architecture boundary, enforcement exception or content extension | [architecture-invariants.md](docs/architecture-invariants.md) |
| `Agenda*.cs`, `AbilityExecution{,s}.cs`, `AbilityOwnedWork.cs`, `AbilityWorkOrdering.cs`, `ResponseContinuationScheduling.cs`, `Defeat{Interruption,Scheduling}.cs`, `EngineHostHistory.cs`, `FileSessionStore.cs`, `ReplayCheckpoint.cs`, or `models/tla/` | [models/tla/README.md](models/tla/README.md) and [model-checking.md](docs/model-checking.md) |

## Commands

```bash
dotnet build Marvel.slnx -c Release    # warnings are errors
dotnet test tests/Marvel.UnitTests.slnx -c Release  # fast merge preparation
dotnet test tests/Marvel.IntegrationTests.slnx -c Release
dotnet test tests/Marvel.Acceptance.Tests/Marvel.Acceptance.Tests.csproj -c Release
dotnet test Marvel.slnx -c Release     # every test lane
pwsh tools/godot-wall.ps1              # prove the build gates still fire
pwsh tools/presentation-wall.ps1       # prove project ownership gates fire
```

See [docs/testing.md](docs/testing.md) for the boundary between focused tests
and whole-game acceptance and regression sweeps.

The solution file is **`Marvel.slnx`**, not `.sln`.

New code needs its own tests: test behaviour not implementation, no
assertion-free tests, coverage is an observed outcome and never a target.
**Mutation testing is the discipline** — a new decision earns a mutant, and a
survivor buys a test or is documented as equivalent in place.

One top-level type lives in one matching file. A class is never more than 500
lines, and a class over 300 lines is a deterministic remediation finding;
reaching either threshold calls for a cohesive decomposition, not formatting
the same responsibility into fewer lines. A behavioural method or constructor
takes no more than seven parameters. Roslyn architecture tests and Husky
pre-commit tasks enforce these constraints. See
[source-layout.md](docs/source-layout.md) for the exceptions, remediation order
and naming review.

## Behavioral specs, in one paragraph

Specs answer "does Swinging Web Kick deal 8 damage". **A scenario is a
transcript** — one `When` per engine decision, `Then`s interleaved, Gherkin
under `specs/`. The authority-derived Core corpus under `specs/behavior/core/`
is executable; the inherited files under `specs/cards/` and `specs/rules/`
remain drafts. See [specs/README.md](specs/README.md).
`specs/self-test/quarantine.feature` is wrong on purpose and must stay that
way. `GherkinFormatTests` holds the complete tree's format;
`Marvel.Behavior.Run` binds the admitted corpus and proves the quarantine is
rejected.

**Check for a ruling before asserting timing.** A card whose printed words are
ambiguous may have an official MarvelCDB ruling — `datasets/marvelcdb-faq/`.
The general form of that problem, and the patch loop for when a rulebook, a
ruling or a pack changes, is
[rules-provenance.md](docs/rules-provenance.md).

## Scope discipline

- **Does this change what the engine does?** A finding that changes no
  behaviour is not worth an issue.
- **Prefer fixing to documenting.** Implement the gap; file the issue as well,
  not instead.
- **Is this the third generation of the same thread?** Fixing the tooling that
  tests the fixes to the engine is a signal to stop.

## Workflow

- **Plane** — all work is tracked in project `MARVEL`; every issue belongs to a
  module (phase). See [docs/plane.md](docs/plane.md).
- **Branching** — `main` is long-lived. Cut `<type>/<slug>` off `main`,
  open a PR, squash-merge.
- **Commits** — Conventional Commits. Scope `cs` for `src/` and `tests/`.
- **Parallel agents** — read [`.parallel-sensitive`](.parallel-sensitive) before
  dispatching concurrent work. Two issues whose scopes both touch a path listed
  there are serialized, not parallelized.

### CI

| Workflow | Runs | What |
|---|---|---|
| [`ci.yml`](.github/workflows/ci.yml) | every push to `main`, every PR, every release | managed correctness once per routine run; representative platform integration on Windows and Linux; exhaustive certification on explicit request and releases |

**Every platform-bound gate in `ci.yml` is verified green on Windows and
Linux.** Platform-neutral checks run once per routine run and on both legs for
explicit certification and protected releases. Keep it that way: a platform gate that has
never passed on one OS does not belong here. A red `main` must mean something
broke.
