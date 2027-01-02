# Play areas and game areas

Where a card is, and what that changes about what its own text means.

`src/Marvel.Rules/State/PlayArea.cs`, `GameArea.cs`, `Places.cs` implement the
model.

Later-product examples below validate the general topology. They do not make
those products executable; [scope.md](scope.md) defines the runtime boundary.

`docs/event-stream.md` settled what these are *not* — not an event, not a card
tag. This is what they are.

## The word is overloaded three ways in published rules

This is the hazard, and it is worth naming before anything else. "Game area"
appears in the Rules Reference and in eleven packs, meaning three different
things:

| Meaning | Where | Modelled as |
|---|---|---|
| A synonym for a player's play area | `rr:player-s-play-area`, `rr:villain-s-play-area` | `PlayArea` |
| A grouping over play areas that cards cannot reach across | `pack:mc11:game-areas`, `pack:mc55:game-areas` | `GameArea` |
| Any region a card can be in, including out of play | `rr:victory-display`, `rr:search`, `mc16:the-collection` | an `Area`; a declared area when setup data declares one, otherwise loose usage |

The Rules Reference says a player's play area is *"also sometimes referred to as
a 'player's game area'"*, and The Once and Future Kang's insert uses the same
phrase for a partition of the table. **Two published meanings for one phrase, one
of which this codebase needs and one of which it must not accidentally
implement.** The third is the rulebooks using "game area" the way a person points
at the table.

## Play areas

`rr:play-area`:

> There are two types of play areas: a player's play area and the villain's play
> area. […] A card cannot be in more than one play area at a time.

So a game has **players + 1**, and every card is in exactly one. Not a new
concept a scenario introduces — the ordinary structure of every game.

An `Area` (a zone: `HandsArea`, `PlayerDeck`) sits in exactly one `PlayArea`, so
a card's play area is looked up through the area it is in and is total by
construction. `rr:play-area.1` puts a player's deck, hand and discard pile in
their play area, and `rr:play-area.2` puts the villain deck, main scheme deck,
encounter deck and encounter discard in the villain's — which is why the
villain's play area is a **value and not a null**. A card in no *game* area is a
real and different thing.

### Areas are made by the game, never by a read

An `Area` is made the first time a step of the game puts something there: an
encounter discard pile by the first discard, a status area by the first status.
Its id is its creation order and `AreaRef.Id` carries it on the event wire, so
the moment an area is made is part of the event stream. The engine therefore
chooses that a read makes nothing. Inside `World.BeginRead()` — opened by the
state digest and by every View projection — `AreaOf` answers a place the world
has not made with an empty place that is never added, and making an area, a
card or a game area raises. A caller that reports an area's id uses
`FindArea`, which never makes one. `PresentationReadPurityTests` plays games,
Kang splits included, beside an unread twin and holds every read to that.

### Three seat-shaped integers, and none of them is the others

The reason `PlayArea` is a type:

| | Question | Where |
|---|---|---|
| the digest's `owner` | who **controls** this card | `CardRecord.Owner` |
| `Area.CardOwner` | who a card **made here** belongs to | `Area` |
| `Area.PlayArea` | which play area this area **sits in** | `Area`, and `AreaRef.Owner` on the wire |

They are all `int`, all seat-shaped, and the first and third agreed **98.1%** in
the design sample — enough for a confusion to pass common tests and fail where
ownership drives rules. The model keeps all 3 meanings distinct.

A player's nemesis pile is the worked example: it is **theirs** (play area 1) and
the **scenario's** property (card owner -1). `Places.Reference` is the single
conversion to `AreaRef`, so the wire type and the state cannot drift about which
of the three it carries.

## Game areas

`pack:mc11:game-areas`:

> Cards and components in one game area cannot affect another game area […]
> Players cannot attack or defend enemies in other game areas, and they cannot
> target any game elements in the other game areas. While the players are in
> separate game areas, they continue to use the same encounter deck and encounter
> discard pile.

Three properties, all load-bearing:

- **It contains play areas, not cards.** Stage 3A goes "directly in front of your
  play area" (`pack:mc11:areas`). A card's game area is looked up through its
  play area, which is what makes joining one operation instead of 47.
- **It is a visibility partition, not a partition of the world.** The encounter
  deck stays shared. Never use it to decide where a card physically is.
- **It holds any number of players, including none.**

That last one is the trap. Kang gives each player their own, which makes "one
game area per player" the tempting model. **God of Lies rules it out twice** —
`pack:mc55:game-areas` has *"a collection of 1 to 4 players who work as a team to
fight the villain in their game area"*, and puts Loki himself in *"a neutral game
area that is outside of any group's game area"* with nobody in it. The mc55 case
turned up while surveying every rules file that uses the phrase, and it fixes
the shape.

**An ordinary game has exactly one**, made with the world, holding every play
area. Nothing in the rules distinguishes that from having none, so every
predicate is trivially true there — which is the property to preserve. The cost
of this model is meant to be paid only by the scenarios that need it, and
`AnOrdinaryGameIsUnaffectedByAnyOfThis` is the regression guard.

## Declared areas

Some out-of-play places are defined by a rules insert rather than by the Rules
Reference: `pack:mc16:the-collection`, `pack:mc10:side-scheme-deck`,
`pack:mc10:experimental-weapons-deck`, `pack:mc08:the-invocation-deck`. The
setup dataset declares the two Rise of Red Skull decks; the engine has no zone
or procedure of its own for either. `rr:in-play-and-out-of-play.4` is what lets a
card reach one: abilities interact only with cards in play "unless the ability
text specifically refers to an out-of-play area or element".

An `AreaDeclaration` is such a place as the engine holds it: an id and a printed
name, and facts from closed sets — `AreaKind` (`Deck`: ordered, concealed,
facedown on entry; `Pile`: open, faceup on entry), `AreaScope` (`Shared`: one
area in the villain's play area whose cards are the scenario's; `Identity`: one
area in the play area of the seat that brings it) and an optional paired discard
pile. The facts are the engine's reading of the inserts; that a pile has no
order a card can name and that a shared area sits in the villain's play area are
the engine's choices, because no rule says.

A world holds the declarations its game brings (`world.AreaDeclarations()`, empty
for a game that brings none) and `world.DeclaredArea(id)` answers the one area an
id names. The area's kind is one of three general `DeckType` members —
`DeclaredDeck`, `DeclaredDiscardPile`, `DeclaredPile` — and `Area.DeclaredId`
says which declared place it is. A deck is made with its discard pile, deck
first. The engine compares a declared id with nothing but another id.

A card ability names one with `{"area": id}`
([card-dsl.md](card-dsl.md#declared-areas)); the id reaches the engine bound to
its declaration, so no source file holds one as a string;
`DeclaredAreaIdGateTests` fails the build on one that does.

What happens at one is `DeclaredAreaMoves`, and each rule is read from the
declaration's facts:

- **Entering from play is leaving play.** `rr:leaves-play.1`: "there is no memory
  of its previous state"; `rr:leaves-play.2` discards the card's attachments and
  boost cards to their own piles and returns its tokens and status cards. Only
  the card itself enters.
- **Entering from another out-of-play area changes only the face**, which the
  kind decides. No rule covers that move; it is the engine's choice. The owner
  never changes (`rr:ownership-and-control`).
- **A paired discard pile states what it receives** (`DiscardReceives`: printed
  card types, a printed set, scenario-owned). A discarded card that meets every
  stated criterion goes there instead of its ordinary pile
  (`pack:mc10:side-scheme-deck`: "When a side-scheme is defeated or otherwise
  discarded, place it in the side-scheme discard pile"). Routing reads the
  declaration, so it holds before the deck is first reached. An identity's pile
  takes only that player's cards; that is the engine's choice.
- **An empty deck refills from its pile, with no penalty**
  (`pack:mc10:side-scheme-deck` and `pack:mc08:the-invocation-deck` each say
  "There is no penalty for doing this"). A deck whose insert states a penalty
  is not one a declaration can describe.
- **A side scheme that cannot leave play does not enter**; the move does
  nothing, as a discard of it does nothing.
- **A double-sided card entering raises.** `rr:double-sided-card.1` removes it
  from the game; ruling 132025e1a22ea4f0 lets card text naming a place take
  precedence. Neither names a declared area. An identity, villain or main
  scheme entering raises too; that refusal is the engine's choice.
- **Elimination** removes an identity-scoped area's cards with the rest of that
  player's play area (`rr:player-elimination.step.5`).

A declared area is **not** a play area or a game area, and it is not the place
beneath a card: it has no host, lasts for the game, and sits in one play area
like any other area. The digest spells it `Kind:id`
([state-digest-v5.md](state-digest-v5.md)).

## From play into a discard pile

`rr:discard`: "Discarding is the act of attempting to move a card from a
non-discard-pile play area to a discard pile." So a card in play reaches a
discard pile only by being discarded, and the engine gives that move one route:
`Discard` in `Marvel.Rules.Play`. `World.MoveToTop` refuses a move from an
in-play area (`DeckTypes.IsInPlay`) into a discard pile
(`DeckTypes.IsDiscardPile`: a player's, the encounter deck's, a separate deck's,
a declared deck's) with `InvalidOperationException`. That is an engine fault and
not a missing rule: no game path may make the move another way. The refusal is
the engine's choice; the rule only says what a discard is.

Scenes and tests lay a board out directly, and may lay a card that was in play
into a discard pile. They use `CardPlacement.Arrange`. Under `src/` only the
scene builder in `Marvel.Content/Behavior/` calls it, and
`DiscardRouteTests` in the architecture suite holds that, the three callers of
the unchecked placement, and the list of every caller of `Discard.Card` and
`Discard.CardFromEffect` (`discard-callers.txt`).

## The rules that resolve by place

`Places`. Each carries the rule it comes from; the tests cite it too.

### "The main scheme" — `pack:mc60:separate-main-schemes`

> Cards in a player's play area (identities, allies, upgrades, minions, etc.)
> that refer to "the main scheme" refer only to the main scheme in the same play
> area. Cards that are not in any player's play area (the villain, side schemes,
> and environments) that refer to "the main scheme" apply to all main schemes.

"Not in any player's play area" **is** the villain's play area — `rr:play-area.2`
lists the same three examples. Two rulebooks, one partition, one test.

Fear No Evil's separate sentence about an event a player plays needs no separate
case: their hand and discard pile are in their play area, so the general rule
finds it.

**One condition is not in the rulebook, and it has to be there.** The sentence
presupposes Fear No Evil's own setup, where every player has a main scheme. In an
ordinary game the single main scheme is in the *villain's* play area, so reading
it literally answers **nothing** for every ally and upgrade in every ordinary game
ever played. So the narrowing applies only when the source's play area actually
holds a main scheme. It is local — no board scan, no flag saying which scenario
this is — and it makes one rule cover both. The test suite caught this on the
first run.

### "Each player" — `pack:mc11:rules-clarifications`

> "Each player" refers to each player in the same game area. If you are the only
> person in your game area, then "each player" refers only to you.

The second sentence is the one worth keeping: the answer is *the players in your
game area*, not *the others*, and it can be just you. An implementation reading
it as "the others" is wrong by one in the exact case the clarification exists to
settle.

`EachPlayerEffects.Players` is the one answer: `Places.EachPlayer` for the card
that said it, in player order without eliminated players. Every "each player"
frame, every all-players draw, deal, search or discard, and every "choose a
player" candidate list in the card runner asks it, as does the list of players
who may trigger an "any player" ability on a card.

### "The villain" and "the main scheme" while separated

A card that names one villain or one main scheme means the one in its own game
area (`CardReferences.TheCardIn`; `EncounterRouting.Villain(world, source)`).
Central 2B is the answer only when the source's game area holds no main scheme or
the source is itself central. Incite, the `mainScheme` and `villain` queries, a
card that advances the main scheme, and overkill's spill onto the villain use it.
A central card naming "the villain" while two Kangs stand raises, because nothing
says which it means, and so does a source-less lookup such as a captured
main-scheme counter.

The general selector, which the book's `sideSchemes`, `schemes` and `villains`
macros use, searches every play area, since while the table is separated each
split area holds its own Kang and side schemes. In an ordinary game, side
schemes and villains only ever sit in the villain's play area, so the answer is
the same. Every card query and the general selector drop a card their source
cannot affect.

### Reach — `pack:mc11:game-areas`, `pack:mc55:game-areas`

Same game area, or either card in **no** game area.

**The exception falls out of placement.** mc11 says cards cannot affect another
game area *"(with the exception of the text on stage 2B)"*, and separately that
2B "remains in play in a central location […] though it is not part of any other
game area". So 2B reaches everyone because of **where it sits**, and needs no
flag on the card. That is the whole argument for modelling place: an engine that
models it gets the exception for free, and one that special-cases the scenario
gets it for the cards somebody remembered.

**One half is inferred rather than quoted.** The rules say a card in no game area
affects everyone; they do not say whether everyone can affect *it*. Reach is
implemented as symmetric, which keeps 2B thwartable by the players racing it. If
a scenario ever distinguishes the directions, `Places.CanAffect` is the line that
splits.

### Composition

Nothing published needs both partitions at once, but both say what a card
*cannot* reach, so the answer is the intersection. Asserted, because getting it
wrong is invisible until a scenario needs both.

## What is not here

**Game-area topology is not part of the state digest.** The digest records active copy profiles and does not record topology for research-only
scenarios. These
rules are held against published pack text and focused tests; opening a scenario
that uses them also requires an explicit state-contract decision.

**Uniqueness is scoped per game area.**
`pack:mc11:rules-clarifications`: *"Can two players control the same unique cards
while they are in different game areas? A: Yes. […] When players combine game
areas, they must discard copies of unique cards until only one of each remains in
that game area. If the players cannot agree which one to discard, the first player
decides."* Play, put-into-play, and reveal restrictions therefore consult
`Places.CanAffect`: a matching unique card in another game area places no limit.
Kang's phase-end join asks the first player to choose which matching copy is
discarded before the group joins (`KangJoinProcedure`).

**Defence, basic attacks, basic thwarts and crisis icons are scoped too.**
`pack:mc11:game-areas`: players "cannot attack or defend enemies in other game
areas, and they cannot target any game elements in the other game areas."
Defender candidates, `BasicPowers.Attackable` and `BasicPowers.Thwartable` are
narrowed by `Places.CanAffect`. A defense-labeled ability (`rr:defend-defense.4`
makes its player the defender) is closed to a performer the attacking enemy
cannot reach (`AttackGameArea.CanDefend`). Whether any other card may trigger off
an enemy attack in another game area is said nowhere, so an interrupt or response
that would otherwise wait on such an attack raises (`AttackGameArea.Reaches`,
asked by window admission). And `MainScheme.Crisis(world, facts, scheme)`
counts only crisis icons that can affect that scheme. `MainScheme.Amplify` counts
only amplify icons that can affect the activating enemy, whose area holds the
boost card (MARVEL-894 Q14). The villain phase's separated steps are in
[villain-phase.md](villain-phase.md).

**A client is told each seat's and card's game area.** `PlayerDescriptor` and
`CardLocationDescriptor` carry a `GameArea` id (protocol 44), null for a card in
no game area such as central stage 2B. The card answer comes from
`Places.GameAreaOf`, which also covers scenario cards whose association outlives
an eliminated player's membership. Each game area's summary carries its villains,
main schemes, seats, and whether it is central or retained (`GameAreaFacts`), and
each seat carries its `OutOfReach` list, answered by `Places.CanAffect` for every
visible card in play, with the reason as a `ReachReason`. The summary names no
area in words; a client titles each area from its seats' names (protocol 46).

**The engine tells a client each topology change once.** `World.Join` and
`World.Detach` are operations on a play area and emit one `PlayAreaJoined` or
`PlayAreaDetached`; neither emits one change per card.

## The topology events

The event vocabulary is a closed set of nine kinds, chosen as *the set that
explains every state change with nothing left over and no member that never
fires*. The Python model that first drew the line added:

> Scenarios that place cards outside the usual play areas […] are a question
> about *state*, not about this list.

A player joining a game area is the first change that is **emittable but not
derivable**: the engine announces it, and a reducer over digests can never
discover it, because the digest cannot see it.

The physical action the rules describe is *"reorient the cards on the table to
indicate that you have joined that game area"* — a client plainly needs to be
told. The contract therefore has two explicit classes: the **derivable** set
remains the nine corpus-verified kinds, and the **emitted-only** set contains
`PlayAreaJoined` and `PlayAreaDetached`. `EventVocabularyTests` holds each class
independently and then holds their union against the serialiser.

The join payload names the play area and destination game area. Detachment is
the inverse topology change: its payload names the play area and prior game
area because there is no destination from which a client could infer what
membership ended. Those names are the engine's wire-format choice; the
rulebook establishes the operations, not how JSON spells them. `World.Join`
and `World.Detach` append their events after the grouping changes and stay
silent when no membership changes.

## Reproducing

```bash
dotnet test tests/Marvel.Rules.Tests            # the rules of place
grep -rli "game area" datasets/rules-packs/ datasets/rules-reference/
```
