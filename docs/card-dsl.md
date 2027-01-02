`completedAttackDamageDealt: "game"` reads the damage dealt by the enemy attack
completed in the current occurrence. Damage prevention does not reduce it;
boost ability damage does not contribute. The value remains fixed throughout
forced and optional attack-end responses and is zero without a completed attack.

# The card DSL

`playSharedHeroTraitCard: "game"` offers the resolving player a card in their hand
that shares a live trait with their hero, played at a cost reduced by one. The
spelling is an engine choice. It is admitted once in an Action whose sole cost
is exhausting its source, either as the entire effect or as the first instruction
of a sequence. The normal play and payment procedures apply. An event plays
through its Action as described under "Hand plays and looked-at cards". Event
conditions, form and targets remain subject to ordinary Action admission.


`blankTechPlayerCards: "game"` is an engine-chosen spelling for a standalone, unconditional constant. It targets the live in-play TECH player-card set. Permanent targets from another known set are protected; missing set facts and same-set Permanent targets refuse. A target with an admitted `playersWin` instruction also refuses. This is not a general implementation of protected alternate victory or loss text: unsupported printed outcomes and protected partial text require separate admission and protection. The canonical card inventory has no printed TECH player card containing an alternate win or loss instruction; SP//dr Suit (31001b) is Permanent in another set. This vocabulary does not admit Tech Theft into the canonical ability book.


`grant` with `card: "this"` and `keyword: "ally_limit_excluded"` expresses
an unconditional standalone constant excluding that ally from its controller's
ally-limit count. The mandatory choice still includes every controlled ally. This spelling is an engine choice;
it does not increase the player's limit. It is admitted only as a standalone
constant on the source, with the default amount of one. The live source and
controller are read at each check. This prerequisite does not author Stinger or
admit the Ant-Man product.


`playersWin: "game"` ends the game with a player victory. The spelling is an engine choice; Kang III uses it in its When Defeated ability. The terminal result abandons remaining ability text and agenda work, including suspended continuations. A direct `playersWin` option in `choose` remains unsupported: partial-resolution admission raises before offering the prompt.

`discardUntil` discards from the top of a deck until a card meeting `for` is
discarded, then does `then` with that card (rr:encounter-deck.2: "until a card
with specific criteria is discarded"; rr:player-deck.3 for a player's deck):

```json
{ "discardUntil": { "from": "encounterDeck", "for": { "kind": "minion", "trait": "TEMPORAL" }, "then": "reveal" } }
{ "discardUntil": { "from": "yourDeck", "for": { "set": "ms_marvel" }, "then": "yourHand" } }
{ "discardUntil": { "from": "encounterDeck", "player": "defeater", "then": "reveal",
    "for": { "same": { "set": { "select": { "kind": "environment", "trait": "SETTING" } } } } } }
```

`for` is the general selector's filter with the criteria a card outside play
can meet: `kind`, `trait`, `notTrait`, `title`, `set`, `class`, `same` and
`notSame`. Every criterion stated must hold, as in a selection. Each card is
read once it lies in a discard pile, where it is open information
(rr:discard-pile.2). The references of `same` and `notSame` are read once,
before the first discard, and a reference `select` that reads a discard pile
is refused, because the discard itself changes that pile; both are ours. With
no card named, `same` keeps nothing, so no card ends the discard: the deck is
discarded to empty and the ability is fulfilled (rr:encounter-deck.2), the
emptied encounter deck being reset with an acceleration token
(rr:encounter-deck.1). `notSame` with no card named keeps every card, so the
first card discarded ends it. A `for` with no criterion is refused.

`from: "yourDeck"` takes `then: "yourHand"` and retrieves the exact discarded
physical card for the resolving player (or the named `player`), including when
the match was shuffled by the immediate empty-deck reset; the instruction
stops at the original deck boundary. `from: "encounterDeck"` takes `then:
"reveal"`, which reveals the exact discarded card of any kind, or an entry
(`putIntoPlay`, `putIntoPlayFirstPlayer`, `putIntoPlayEngaged`,
`attachToThis`), which needs a `kind` in `for`; `putIntoPlayEngaged` needs
kind `minion` (rr:engage). The spellings are engine choices.

`grant` with `keyword: "hand_size_maximum"`, a positive constant amount and
`card: "you"` expresses a total hand-size maximum from the current face's
constant ability. This engine-chosen spelling applies after all additive
modifiers; multiple maxima use the smallest. It is distinct from a limit on
one ability's bonus. The maximum ends when its source's text is inactive.


`handResourceForm: "hero"` is card-level metadata restricting the printed hand
resource source to its owner's current hero form. The engine chooses this spelling;
only `hero` is admitted, and the face must have a complete authored `abilities`
list (which may be empty). It is not a Resource ability and grants no activated
source. Offers, feasibility and commit validation use the same live form query.
The resource capability exposes source eligibility separately from generated
quantity; every selected hand contributor is validated before payment begins and
again when it commits after any generator suspension. A sufficient aggregate or
zero price does not permit an individually restricted source.
Printed `RES` facts and nonpayment printed-icon counting remain unchanged. This
capability does not itself admit Limitless Strength or the Hulk product.


`invocationTop: "you"` captures the resolving player's exact public typed
Invocation top and adds its printed resource cost to the ability payment.
`resolveInvocation: "you"` resolves that captured physical card's Special through
the existing Special scheduler. `discardInvocation: "this"` sends the resolving
Invocation to its own discard, immediately revealing or recycling its typed deck.
`returnInvocation: "you"` returns the captured physical copy faceup after the
Special procedure completes, including its intermediate discard/reveal/reset.
These spellings are engine choices. Production Doctor Strange rows use them on
nonpublic research boards; complete pack admission remains separate.

`{"select": {"in": "statusCards"}}` selects the physical status cards on the characters in play (rr:status-cards: a status card is placed "on that character"); the engine holds them outside the areas in play, so `select` names them as an area, in the order they were made. No `search` looks through it and no action takes its cards. `replaceStatus` takes
`card: "chosen"` and a fixed `status` of `tough`, `stunned`, or `confused`.
The destination must differ from the selected kind and obey the host's status
limits and restrictions. A nested three-option `choose` filters illegal kinds;
an independent empty replacement sentence does not suppress Invocation self-discard.
Replacement emits `Replace_Status`, rather than `Give_Status`. These vocabulary
spellings are engine choices, used by production Vapors on nonpublic boards.

`defeatedAllyInYourDiscardPile: "you"` selects the exact physical ally from the
current defeat receipt when its captured controller was the resolving player,
its incarnation has not reentered play, and it is currently in that player's
own discard pile. Ownership and present discard control do not prove control at
defeat. Out-of-play movement followed by return to that discard remains eligible;
reentry into play creates a new incarnation and invalidates the old receipt.
This selector spelling is an engine choice. Putting this selection into
play with `putIntoPlay` uses the ordinary ally-entry lifecycle and binds `chosen` to the
returned incarnation for subsequent instructions, including after entry windows.
These primitives do not admit Rapid Response or the Black Widow product.

`union` joins two to eight card selections into one, as printed text joins game
elements with "and":

```json
{ "union": ["theVillain", { "select": { "kind": "minion", "engagedWith": "you" } }] }
```

is "the villain and each minion engaged with you". It selects every card that
one of its members selects. The members are read in the order written, each in
its own order, and a card that several members select keeps its first place.
No rule names the form or orders the cards one effect affects, so the word and
its order are ours. Each reading (the live board, a projected board, a trace)
reads every member with that member's own reader, so the union follows the
active villain, a projected stage and a projected engagement as its members do,
and it can feed one simultaneous `dealDamage`. A member is a card binding,
`theVillain`, `theMainScheme` or a `select` of cards in play. A member outside
play, a taken selection, a wrapped member, a union within a union and a wrapper
around a union are refused at load until a printed card needs one.

`blankPrintedTextUntilEndOfPhase: "this"` is an engine spelling for a standalone
self-blank Action on a live nonpermanent minion. It suppresses the whole printed
text box for every player until the phase scheduler expires the lasting effect.
Traits, printed basic stats and icons outside the text box remain; independently
created lasting effects and already-triggered continuations remain. The marker
binds the in-play incarnation, so departure and reentry restore printed text.
Compound shapes, other card kinds and permanent targets are unsupported. Preflight
checks constant-ending consequences before costs. Actual 05028 admission to the
ability book is gated by `PrintedTextBlankingTests` and the ability-data inventory;
it does not admit the incomplete Ms. Marvel product.

`WhenBoostCardTurnedFaceup` identifies one physical boost card during either an
attack or a scheme. That same occurrence also carries
`WhenAttackBoostCardTurnedFaceup` only when its own `BoostFaceupOperation.Attacking`
is true. This engine-chosen alias does not describe attack initiation and does not
borrow an enclosing or suspended attack. An attack-only villain trigger combines
the alias with `actor: "theVillain"`; a Defense label alone does not restrict timing.
Both descriptions share one interrupt/response window and cancellation receipt.

`cancelBoostIcons: "trigger"` cancels the remaining numeric icons on the exact
physical boost card in its faceup interrupt occurrence. Constants and amplify
are included; its star ability still resolves, and icons gained by that later
Boost ability are not cancelled (ruling `1ea208998735ef4b`). A zero or previously
cancelled contribution cannot initiate this effect. The captured result is
`{"result":"cancelledBoostIcons"}`. Admission projects this result only through
a direct dependent `then` predecessor; an unbound or unsupported projection
raises before costs. These instruction/result spellings are engine choices.

A `chooseCard` may stand inside the `effect` of an `attack` or a `thwart`, for a
card a later sentence acts on: "Deal 3 damage to an enemy. Deal 3 damage to
another enemy." (05030), "Deal 1 damage to each minion. Deal 8 damage to an
enemy." (12003). The card is chosen when its sentence is reached, on the board
the earlier sentences left (`rr:ability.4`), and it is a target of the same
attack or thwart (`rr:attack-player-ability-type.2.1`, `rr:thwart.2.1`): only an
enemy the attack may target then is offered (`rr:guard.1`), and only a scheme
the thwart may (`rr:patrol.1`, `rr:crisis-icon.1`; that patrol binds a later
scheme is an engine choice). The card the power was initiated against is not
judged again (rulings `6fd4652a06512d03`, `ca713a04a3ff5491`). "Another" and
"different" are `except` over a name the first choice gave with `as`; a name
follows a villain to its next stage (`rr:villain-defeat.3.1`), and a minion
that left play and returned is a new copy (`rr:leaves-play.1`). One attack
context holds every sentence, so a whole-attack modifier is consumed once.
These bounds are engine choices, refused by name when the book loads: the
choice is the last thing its power does on every path (the last step of a
`seq`, a branch of an `if`, or what follows `then`); it is made from a `select`
of cards in play, with no `chooser`; its effect is plain instructions; and the
power is aimed at one card or at none. A choice nested in another instruction
of the effect (`forEach`, `choose`) is not this form and still raises where
resolving it would suspend the power.

An `attack` with no `target` takes its enemies from its damage sentences as
each resolves. It is admitted when some sentence has a valid recipient the
attack may target (`rr:target.2`, `rr:target.3.4`), its effect must deal attack
damage, and it reads `chosen` only inside a choice of its own.

`forEachDiscarded` uses the `eachTime` fields (`effect`, `when`, `then`) for an
encounter-deck `discardTop`, but finishes that discard before traversing its own
ordered physical receipt. `that` binds each discarded card, including after an
immediate deck reset or a suspended child choice. Nested discards do not join this
receipt. This spelling and shared traversal representation are engine choices;
printed "each time" timing continues to use `eachTime`.

A measure reads what finished enemy activations did (`rr:activation.7`: "An
effect that initiates an enemy activation is considered resolved after that
activation has fully resolved"). An activation is not a card, so the measure
reads no card statistic; the two words, the facts and each limit are engine
choices.

```json
{ "measure": { "of": "activated" } }
{ "measure": { "of": "activated", "total": "damage" } }
{ "measure": { "of": "activation", "total": "defeats", "kind": "ally" } }
{ "measure": { "of": "activated", "target": "you" } }
```

`activated` is every activation this ability's `activate` effects have made so
far. It grows as the ability resolves and is never reset, as `discarded` is not,
so a later part of the ability reads all of them. It is refused in an ability
with no `activate`. `activation` is the one finished activation the ability
resolves after: inside the effect of `delayUntil` with `after: "activation"`, the
activation waited for; in an ability whose trigger is `WhenAttackEnds` with an
`actor`, that attack. Anywhere else it is refused.

Without `total` the measure is the number of activations made. An activation a
status card replaced was not made (`rr:stun-stunned.7`, `rr:confuse-confused.7`;
ruling `a45c62ec7625827d`) and is no part of either receipt. `total` takes one
fact:

| `total` | Reads |
|---|---|
| `damage` | damage the attacks dealt (`rr:attack-enemy-activation.step.5`); a boost ability's damage is not the attack's (`rr:boost-boost-icon.3`) |
| `threat` | threat the schemes placed (`rr:scheme-enemy-activation.step.3`) |
| `defeats` | characters the attack's own damage defeated (`rr:attack-enemy-activation.7`); `kind` keeps those of one or more kinds, each read as the card's kind at defeat |
| `undefended` | attacks that ended with no declared defender (`rr:attack-enemy-activation.4`); completion captures the defender before attack-end responses, so prevented damage still counts |

`target: "you"` stands with `activated` and no `total`: the activations made
against the resolving player (`rr:attack-enemy-activation.1`), which is how an
`eachPlayer` asks "each player who was not attacked this way". The players of
an `eachPlayer` resolve "one at a time" (`rr:each-player`): one player's part
finishes, activations and all, before the next begins. A part starts from what
the ability held when the `eachPlayer` began, plus every activation the ability
has made so far, so `activated` read in a later part or after the loop counts
the attacks every earlier part made. That the activation receipt alone crosses
from one player's part to the next is ours: a card one player discarded or a
number one player's part counted stays that player's.

"Each X minion engaged with a hero attacks that hero" is an `eachPlayer` around
an `activate` of the minions `engagedWith: "you"`, under `inForm` of hero. Each
player then orders their own attackers (`rr:activation.5`: "in the order of
your choice"), and the first player orders the players (`rr:each-player.1`),
a prompt the card's sentence does not print and which is ours.

`result: "activationDamagePlaced"` sums damage taken after prevention in the
most recent scheduled attack collection. It includes owned Boost ability damage
resolved while that activation is live (`rr:attack-enemy-activation.step.3.b`),
step-5 damage and each overkill placement. Ally damage is the specified token
placement, including excess beyond its remaining hit points (`rr:damage.2`).
The exact activation id binds each share; unrelated damage is excluded.
A boost continuation retains its original causal identity, but damage requested
after that activation completes does not change its frozen receipt or join a
subsequent activation (`rr:activation.8`). The `damage` fact of an activation
measure keeps its separate attack-step damage-dealt meaning.

A static `activate` supports a following `then`: every
requested activation must actually be made. Stun or confuse replacement does not
complete an activation; an attack whose damage is prevented still does. The
receipt survives suspension and waits for the activation and its responses.
Dynamic activation collections remain unsupported as dependent predecessors.

`obligationsInThisGameArea` selects every obligation in play that the source can
affect, in object-id order. `minionsInThisGameArea` selects every minion in
play that the source can affect, in object-id order. These are engine spellings
for the Kang scenario's "each obligation in play" (MARVEL-894 Q4)
and Immortus's "a minion is in play" (Q17). The scenario's "Kang" (Q2) is
`theVillain`: the villain in the referring card's game area.

`delayUntil` with `giveStatus: {"card": "damagedHero", "status": "stunned"}`
stuns only a damaged identity in hero form; `damaged` stuns any damaged
character. Both require `WhenDamageDealt`.

`{"select": {"kind": "sideScheme", "correspondingTo": "theVillain"}}` selects the
side scheme that corresponds to the active villain. Execution and projected
boards follow their own active counter, including movement and stage promotion.
A scenario that pairs no cards, or a living villain whose side scheme is not in
play, raises; an ordinary scenario never substitutes its main scheme.

`{"reveal": {"topOf": {"villainDeckOf": <single-card selection>}}}` reveals the
top card of a living physical villain's paired encounter deck. It preserves the active counter
and resolving player. An empty draw resets only that deck from its paired discard
pile; taking its last card resets immediately, before the child reveal resolves.
The parent continuation waits for the child reveal, including its responses.
Missing or foreign group ownership raises instead of falling back to the active
deck. Admission inspects the public group relation, never hidden deck contents.
Power, area and repeated traces refuse to invent the board after an unresolved
selected-deck reveal.

`{"select": {"kind": "villain"}}`, the book's `villains` macro, selects all
living villains independently of the active counter. Projected and traced
selections use projected stage membership, so promotion replaces one physical
stage and final defeat removes that villain from the count.

`moveActiveCounter: <single-card selection>` moves the scenario counter only to a
different living physical villain. It does not change an activation in progress.
The operation requires configured encounter groups; ordinary scenarios do not
substitute a singleton villain. Ranked target selection happens before movement
legality excludes the current holder. A unique extreme at the current holder
therefore leaves no destination. Subsequent text still resolves unless its DSL
explicitly requires completed movement with `then`. Power, area and repeated
projections carry the active relation independently of immutable group ownership.
When a `chooseCard` body also schedules a `delayUntil` `after` an activation against the
chosen villain, that effect participates in target admission. The current counter
holder remains eligible if the deferred effect can affect it, even though the
counter move itself cannot resolve.

`schemeDestination: "correspondingSideScheme"` declares an enemy's printed
replacement for the main-scheme destination. Its compiled relation resolves the
scheming villain's immutable scenario group, independently of the active villain
counter. The villain and paired side scheme must remain in play. Unknown values
are rejected, and this metadata alone does not declare a card implemented.
Scheme steps consult this relation before constructing the threat occurrence,
so the existing placement, interruption and response procedures receive the
selected scheme. Whole-pack verification remains tracked by MARVEL-643; the
declaration does not admit Wrecking Crew into public scenario setup.

`defendingCharacter` names the live defender of the current enemy attack.
It selects nothing during an undefended attack, a scheme, after the defender
leaves play, or when only a finished attack remains. It does not fall back to
the attacked identity.

A `startingCounters` count of `{"perPlayer": n}` is multiplied by the number of
players who started the scenario when the card enters play (`rr:per-player-icon`);
later eliminations do not reduce that multiplier.

The card DSL turns printed card text into inert JSON that the rules engine can
execute. `Marvel.Cards` owns the parser and interpreter.

`setHitPoints` takes `card` and an `amount`, assigning that many remaining hit
points on an in-play identity or villain dial (rr:hit-points.2). The amount is
a value the card writes or a value a card prints: a positive integer, a
positive `perPlayer` value, or a `measure` that totals one printed
characteristic of one bound card, as in "restore it to its printed hit point
value" (rr:printed, rr:base-value):

```json
{ "setHitPoints": { "card": "you", "amount": { "measure": { "of": "you", "total": "health", "printed": "true" } } } }
```

Every other amount is refused at load, a value tokens or modifiers change
among them; that narrowing is ours and lifts when a printed text sets a dial
to such a value. The printed value is read from the face the board holds for
the card, so hit points printed as unbounded raise and are never read as zero.
A power's projection raises where it cannot say which face an identity shows.
The assignment uses the modified maximum, independently of excess lethal
damage. Zero, values above that maximum and targets without such a dial raise
as unsupported. It records
the existing health assignment event and a full result only when the dial
changes; a following `then` uses that committed result.
Repeated `eachPlayer`, `forEach` and `eachTime` frames containing this operation
are explicitly unsupported: their transfer analysis does not model absolute
assignment. Admission refuses them before costs or effects change state.

The executable ability book is `datasets/abilities/abilities.json`. It contains
all 209 Core Set card faces. A face with no executable text still has an explicit
empty row, so the engine can distinguish “read and does nothing” from “not
authored.” An unrecognized face or node raises instead of resolving as silence.

[Product and repository scope](scope.md) defines the runtime boundary. The DSL
was designed against the complete card pool before that boundary was narrowed.
That work validated the language against known future card patterns to reduce
the chance that later products require a wholesale rewrite. It does not make
those products executable.

## Project boundary

The responsibilities are separate:

| Project or dataset | Responsibility |
|---|---|
| `datasets/cards/` | Generated printed facts for the full card catalog |
| `datasets/abilities/` | Authored executable text for supported faces |
| `Marvel.Rules` | Rules, state, timing, prompts and events |
| `Marvel.Cards.Dsl` | Strict JSON parsing, semantic validation and typed programs |
| `Marvel.Cards.Run` | Initiation, legality and effect interpretation |
| `Marvel.Content` | Card facts and supported setup data |

`Marvel.Cards` takes JSON text. It performs no file or network input. The host
decides where the bytes come from.

The DSL contains no delegate, callback, source code or general expression
escape hatch. Downloadable or user-authored content remains data.

## Ability rows

The numeric modifier `other_villains_cannot_be_attacked` on a villain implements
"players cannot attack other villains": a positive value permits attacks on that
villain while prohibiting attacks on every other villain. Grant it to
`attachedTo` from an attachment's constant ability to follow the current host and
source lifecycle. Minion targets and damage without an attack label are unaffected;
Guard still prohibits attacks on the host. The modifier spelling is an engine choice.

One card row names a printed face and everything the engine knows how to execute
from it:

```json
{
  "card": "01001a",
  "name": "Spider-Man",
  "note": "Why the printed text was represented this way.",
  "abilities": [
    {
      "name": "Spider-Sense",
      "trigger": {
        "event": "WhenAttackInitiated",
        "timing": "Interrupt",
        "actor": "theVillain",
        "player": "you"
      },
      "effect": {
        "draw": {
          "player": "trigger.player",
          "count": 1
        }
      }
    }
  ]
}
```

`note` records authoring judgment. The runtime does not read it.

Damage interrupts share `WhenDamageWouldBeDealt` and may qualify that condition
with `"damage": "taken"` or `"damage": "dealt"`. The default is `dealt`.
The field spelling and shared-window representation are engine choices.
Under `rr:prevent.1.1`, prevention reduces damage taken while leaving damage
dealt unchanged. A `taken` trigger therefore requires positive damage remaining
after the recipient's pending prevention, both when offered and before costs.
The qualifier describes the triggering condition independently of actor/target
roles and the effect body. Only interrupt timing on this damage condition accepts
the qualifier. Step-one mandatory soak replacements observe dealt damage and
do not use `taken`.

A printed variable basic power has an intrinsic base definition, for example:

```json
"effect": { "defineBaseValue": {
  "field": "attack", "value": { "measure": { "of": "this", "total": "remainingHealth" } }
} }
```

This is the source's own base before modifiers, as defined by
`rr:non-numerical-variable` and `rr:base-value`. It must be the root of an
unconditional, cost-free constant ability, with at most one definition per
face and field. The supported fields are the five basic powers. The resolved
definition is distinct from an additive `grant`, so quantity explanations and
modified indicators use the same base as numeric evaluation.

Cards that print placement instructions can also carry `attachTo` or
`controlledBy`.

**`attachTo`: the printed "attach to" phrase.** rr:attach-to: "If a card uses
the phrase 'attach to', it must be attached to … the specified game element as
it enters play." It is a row field, not an ability: the engine reads it each
time the card would be attached, whether played, revealed, put into play or set
up, and again when a permanent attachment's host leaves play (rr:permanent.5).
Its value is one placement, or an ordered list of two to eight placements:

```json
"attachTo": "theVillain"
"attachTo": { "select": { "title": "Red Skull" } }
"attachTo": { "maxBy": { "of": { "select": { "kind": "minion" } }, "by": "health", "printed": "true" } }
"attachTo": [{ "select": { "title": "Crossfire" } }, "theVillain"]
```

A placement is `you` (the identity of the player the card enters play for),
`theVillain`, `theMainScheme`, an identity `inForm`, a `select` over play, or
`maxBy`/`minBy` over one. The grammar is ours. A list is "Attach to Crossfire.
Otherwise, attach to the villain" (rr:otherwise.1.2): the first placement that
selects a card is the placement, every card it selects stays a candidate, and
later placements are not read. Reading "If you cannot, attach to" as the same
thing is ours. A card named by title is `select` with `title`, which carries
rr:referential-ability.

Refused when the book loads: `in` (rr:attach-to.1: a host is a card in play); a
receipt, `chosen`, `that`, a name or a trigger role, as the placement or in a
criterion of its `select` (the phrase is read with no ability resolving);
`this` as the placement, though a criterion may refer to it; `chosenPlayer`; the wrappers and joins of the legacy
selector (`withTrait`, `discardable`, `union`, `last`); `titled` and
`firstAvailable`, each with the spelling that replaces it; a list inside a
list. The legacy `query` `identitiesWithinPerPlayerLimit` still stands here for
"Play under any player's control".

What follows from the candidates is the entry route's: no legal host, and a
revealed card is discarded (rr:attach-to.3), a played card cannot be played and
a card put into play stays where it was; several, and on reveal the first
player chooses (rr:first-player.1), a played card's player chooses as a target
of the play, and every other route raises.

A card that prints the sentence "enters play with N counters" carries
`startingCounters`:

```json
"startingCounters": { "counter": "arrow", "count": 4 }
"startingCounters": { "counter": "infamy", "count": { "perPlayer": 2 } }
```

`counter` is the lower-case name the card gives the counters
(`rr:all-purpose-counter`: "Card abilities can create and define a number of
different counter types") and `count` is a positive integer or one
`{"perPlayer": n}`. That the count takes those two shapes and no other amount is
our choice: the pool is placed as the card enters, before it can ask the board
anything. Any other key is refused.

The **Uses (X “type”)** keyword is not written in the row. It is a fact of the
card, its `Uses` attribute in `datasets/cards/` (`"3,web"`, `"2*,ammo"`,
`"1+1*,fury"`, where `*` is the per-player icon), and the engine reads it from
there for every card (`rr:uses-x-type`). A Uses pool discards its card when the
last all-purpose counter leaves; a `startingCounters` pool never does. Rocket
Raccoon's weapons print the sentence and carry the field (ruling
`c0c1782ca297d006`); his Hand Cannon prints Uses and carries nothing. A row that
writes `startingCounters` on a card that prints Uses is a contradiction no load
can see, since the lowering holds no card facts: the engine raises when that
card's pool is read, and `UsesFactTests` holds the shipped book to having none.

These are card properties, not triggered abilities. They apply before any
response to the card entering play. A card that uses only placement metadata is
known to be silent when revealed, while its other printed abilities remain
unauthored.

## The ability envelope

Each ability has these fields:

| Field | Meaning |
|---|---|
| `name` | The printed label or the card name |
| `trigger` | The occurrence, ability type and matching roles |
| `when` | An additional live condition |
| `cost` | What must be paid before the effect begins |
| `effect` | One executable effect node |
| `limitPerRound`, `limitPerPhase` | A per-instance use limit (`rr:limit`); mutually exclusive positive integers. Rows of one face written with the same `name` share it |
| `maxPerRound`, `maxPerPhase`, `maxPerAttack`, `maxPerActivation` | A maximum shared by every copy of the card by title, for all players (`rr:max-maximum.1`) |
| `maxPerInstance` | The same maximum counted within one triggering occurrence (`rr:max-maximum.5`) |
| `anyPlayer` | Any player, not only the card's controller, may use the ability (`rr:ability.8`): an encounter card's optional ability, or one that prints "Any player can do this" |
| `labels` | Printed attack, defense or thwart labels |
| `printedResources` | Icons physically printed on a resource ability |

Unknown fields are errors. The parser never ignores a spelling it does not
understand, because partial acceptance would make a card appear supported while
dropping part of its text.

### Triggers

A trigger names the engine occurrence directly. It does not use a second DSL
event vocabulary that could drift from the rules engine.

```json
{
  "event": "WhenDamageDealt",
  "timing": "ForcedResponse",
  "actor": { "kind": ["villain", "minion"] },
  "target": "attachedTo",
  "form": "hero",
  "alsoHappened": "WhenCardDefeated",
  "player": "trigger.player"
}
```

Every field is optional only where the printed ability does not make that
distinction. Constant abilities have no event. Their effects are read while the
card remains active rather than scheduled into a response window.

#### Which occurrences a trigger answers

rr:triggering-condition: "A triggering condition is a specific occurrence that
takes place in the game." An occurrence has up to three card roles: the
`subject` it is about, the `actor` performing it and the `target` acted on.
Each role of a trigger is written one of three ways:

| Written | Means | Example |
|---|---|---|
| absent | any card, or none | "after step one of the villain phase" |
| a word | the role is that one card | `"actor": "this"`, `"actor": "theVillain"` |
| a map | the role's card meets these criteria | `"subject": { "kind": "ally", "trait": "GUARDIAN" }` |

```json
{ "event": "WhenAttackInitiated", "timing": "Interrupt", "actor": "theVillain", "player": "you" }
{ "event": "WhenSchemeEnds", "timing": "Response", "actor": { "kind": "minion" } }
{ "event": "WhenCardEntersPlay", "timing": "Response", "subject": { "kind": "minion" } }
{ "event": "WhenDamageWouldBeDealt", "damage": "taken", "timing": "Interrupt", "target": "you" }
```

**A word names one card.** Four bindings can be read before an ability
resolves: `this` (rr:this), `attachedTo` (the card this one is attached to,
rr:attach-to), `you` (the identity of the player the ability is offered to,
rr:you-your) and `theVillain` (`pack:mc03:new-rules`: "Any card effect that
refers to “the villain” only refers to the active villain"). The reference is
resolved when the window asks, as the same binding is in an effect, with one
exception for `theVillain`. The villain of an occurrence is the villain that
was active when the occurrence began. So if a boost moves the active counter
in the middle of an attack, "after the villain attacks you" still answers for
the villain that attacked, and not for the villain now holding the counter.
The pack says the counter "is placed and/or moved by card effects" and no
rule dates the reference; rr:after makes a response answer "a game occurrence
that just concluded", and the engine reads the villain of that occurrence.
That reading is ours. A villain stage that left play during the occurrence is
followed to the stage in play (rr:villain-defeat.3.1: it "is considered the
same character"). Which words a role may name is ours too.

**A map states the general selector's criteria** ("The general selector"),
written bare: `kind` (one or a list), `controller: "you"`, `owner: "you"`,
`trait`, `notTrait`, `title`, `set` and `class`. There is no `select` around
them, because nothing is selected: the occurrence already names the card, and
the criteria are tested against the facts the occurrence holds of it, never by
searching the board. A defeated ally is not in play to be selected, and
rr:leaves-play.1 makes the card in the discard pile "a new copy of the card".
An enemy is `{"kind": ["villain", "minion"]}` (rr:enemy) and a character a
player controls is `{"kind": ["hero", "alterEgo", "ally"]}` (rr:character);
adding `"controller": "you"` makes it a character you control. A role also
names the kinds `event` and `treachery`, which are never in play
(rr:in-play-and-out-of-play.7) and can still be what was played or revealed.

The contract:

- **What a filter reads.** The participant's kind, owner and controller, and
  its title, traits and printed set and classification, as the occurrence
  captured them. Title, traits and face are captured as each window of the
  occurrence opens, so a response reads the card as it stands after the
  occurrence (rr:after: "a game occurrence that just concluded") and an
  interrupt as it stands before it resolves (rr:interrupt.3). A card that left
  play keeps its last capture. The kind, owner and controller of an attack's,
  thwart's or threat placement's actor and target stay as they were when the
  occurrence was made. The capture points are ours; see
  [timing.md](timing.md).
- **What an event carries is the engine's.** A role the occurrence does not
  carry matches no word and no map, so a row that filters it is never
  offered. An attack, a thwart, damage and threat carry an actor and a target;
  a card being played, revealed, entering play or changing form is the
  subject. Several conditions ride on the occurrence that caused them
  (`WhenCardDefeated`, `WhenDamageDealt`), and carry its roles.
- **`controller: "you"` on an encounter card** takes a card any player
  controls and makes that player the resolver, as `you` does
  (rr:you-your.7 names the attacked player). That is ours.
- **Refused at load.** A word that is not one of the four bindings; `in`
  (the card is given, not searched for); `engagedWith`, `playArea` and
  `except`, for which the occurrence holds no fact.
- **Raised, not guessed.** A filter on title, trait, set or class over a
  participant that left play before any window captured it raises
  `RulesNotImplementedException`. So does a subject filter on an occurrence
  with several subjects (a ready instruction, or a defeat that is not the
  occurrence's own subject).
- **One owner.** `AbilityTriggerRoleMatching` resolves the words and
  `AbilityTriggerRoleFilters` tests the criteria; `AbilityCardFilters` still
  decides what a kind, set or classification keeps.

`player` is not a card role. `"player": "you"` holds the occurrence's player
to the player the ability is offered to ("after you change form", "when you
play"), and `"player": "trigger.player"` offers an encounter card's ability to
the player the occurrence happened to. `when` keeps the conditions that are
not a filter on a role: whether the target was defeated, whether damage came
from an attack, and the rest.

## Effect values and nodes

A syntactic ability value has exactly 4 shapes:

- a signed integer;
- a word such as `this`, `you` or `trigger.player`;
- an ordered list; or
- a map of named values.

An executable node is a map with exactly one entry:

```json
{ "gainSurge": 1 }
{ "giveStatus": { "card": "you", "status": "tough" } }
{ "seq": [
    { "draw": { "player": "you", "count": 1 } },
    { "heal": { "card": { "inForm": { "player": "you", "form": "hero" } }, "amount": 2 } }
] }
```

These maps are syntax, not the runtime's definition of an operation.
`AbilityCatalog.Parse` reads JSON and checks the ability envelope.
`AbilityLowering.Book` validates every executable field and produces an immutable
`AbilityProgram`. Constructing an `AbilityRunner` performs that lowering before
the book enters gameplay.

A host can lower once and pass the same `AbilityProgram` to several runners.
The program holds definitions, not game state. `AbilityRunner` is the public
composition facade: focused query and resource-discovery owners answer read-only
ports, `AbilityResourceExecution` commits a resource ability and records its use,
and `AbilityResolutionExecution` sequences live ability resolution through narrow
encounter and card-play entry ports. Each `World.AbilityRuntime` owns its
`AbilityGameRuntime`, including pending delayed activation work. Activation ids
and card ids cannot identify work in another game. Runners retain the immutable
program; the world retains mutable execution state and verifies its program owner.

The internal vocabulary has closed types for effects, costs, selectors,
conditions and numbers. Lowering rejects unknown names, missing arguments and
invalid shapes throughout the tree, including branches a particular game never
chooses. Diagnostics identify the card, ability ordinal and field path.

Every executable property must map to engine behavior. Adding a language operation
requires its typed representation, lowering, execution, legality checks and
behavioral tests. Authoring another card combines those operations as JSON; it
does not require a C# class for that card or allow executable code in the data.

The program indexes effects by card face, face-local ability ordinal and explicit
DSL paths with ordered list indexes. These are engine-chosen internal addresses,
not CLR type names or a new session-ledger wire format.

Execution, preflight and continuation consumers traverse the compiled program.
The runner does not retain the supplied syntax book or look up instructions by
mutable argument maps. Engine-owned operation spellings preserve option labels,
diagnostics and structural continuation frames; operands and child effects come
from the checked types.

Counter removal before a cost arrow is authored in `cost`, with the card that
pays, the named pool, and the exact positive count:

```json
"cost": {
  "removeCounters": { "card": "this", "counter": "web", "count": 1 }
}
```

The count may be greater than one. `card` may name `this` or `you` for a cost;
the latter covers an upgrade spending counters held by its identity. A cost
requires the explicit card, counter and count; string shorthand is rejected.

A `choose` node may carry a `descriptions` string list parallel to `options`.
Those strings are engine-authored affordance descriptions: clients display
them and do not reconstruct printed choices from effect-node names.

`putIntoPlay` of an encounter card and `discardUntil` placement
open entry interrupts before moving the retained card, then entry responses before
continuing later text. Cancellation, a moved entrant, or a departed explicit
attachment host completes the instruction with zero applied entries.
"Discard each other environment" is a `discard` of `cards` over a `select` that
leaves out `trigger.subject`, the entering environment.

`activate` makes enemies activate (rr:activation: "There are two types of enemy
activations: an attack activation and a scheme activation"). Its slots: `enemy`,
required, the enemy or enemies (rr:enemy); `kind`, `attack` or `scheme`, and when
left out the attacked player's form decides (rr:activation.1: "If the player is
in hero form, the villain attacks"; rr:activation.2: "If the player is in
alter-ego form, the villain schemes"), which is how a card's "activates against
you" is written; reading a card ability by those two clauses is ours, as is
reading the form once, when the effect schedules its activations; `target`, one character, whose controller is the attacked player, and
when left out the resolving player's identity, which is ours; `amount`, added
to ATK of an attack or SCH of a scheme for that activation only; and
`dealBoostCards`, only `"false"` and only on a row that names `kind: "attack"`.
`chooseEnemy` also needs a named attack. The slot names are ours.
`{"delayUntil": {"after": "activation", "effect": …}}` resolves its effect when
the activation in progress has ended, after every ability it triggered
(rr:delayed-effect; rr:activation.8); placing the point there is ours. `after`
takes only `activation`, and no `condition` or `during` beside it.

```json
{ "activate": { "enemy": "theVillain", "kind": "attack", "target": "you", "amount": 1 } }
{ "activate": { "enemy": { "titled": "Crossbones" }, "target": "defeater" } }
{ "delayUntil": { "after": "activation", "effect": { "activate": { "enemy": "theVillain", "kind": "attack", "target": "you", "dealBoostCards": "false" } } } }
```

`amount` is evaluated
when each activation is scheduled. It modifies that activation's ATK or SCH and
expires with its activation identity, including cancellation and nested activations.
`dealBoostCards: "false"` is a printed no-boost
attack. This suppresses normal and additional deals for that activation only;
boost cards assigned before the activation still resolve. The field defaults to
`"true"` and is rejected on a scheme.
An attack against a player already eliminated activates no enemy and
completes: `rr:player-elimination.5` resolves the rest of the ability, and
`rr:player-elimination.step.5` says eliminated players no longer participate.
Hydra Jet-Trooper's delayed attack on a player its boosted attack eliminated is
the case. A scheme with no `target` still schemes for an
eliminated resolving player: `rr:scheme-enemy-activation.step.3` places threat
without a player, as ruling `79c57a49f6e38fe0` has an eliminated player finish
Metal Shards on the main scheme. A scheme whose explicit `target` character has
left play raises.
`undefendedAttack` reads the matching completed attack in an attack-end window.
`{"minBy": {"of": {"select": {"kind": "villain"}}, "by": "threat", "on": "corresponding"}}`
and its `maxBy` select every living villain tied at the least or most threat on
its corresponding side scheme, including the active villain
(pack:mc03:new-rules: "the villain whose side scheme has the most threat").
Engine choice: their order follows the pairs as set up, including after stage
promotion. Projected evaluation uses projected threat and physical stage
membership; a trace without those facts raises. These selections name
activation targets; they do not move the active counter. Every tie is kept, and
the rows give the choice to the first player (rr:first-player.1).

`chooseCard` accepts `chooser: "firstPlayer"` when the first player must select
the target. A mandatory encounter instruction with this declaration resolves its
sole legal target without a prompt; multiple targets ask the first player.
`you`, the original resolving player, and continuation bindings retain their
meanings. Omission uses the resolving player and retains explicit target selection.
Other chooser values are rejected.
An attack accepts `chooseEnemy: "firstPlayer"` to select exactly one
enemy from its selector, rather than activating the complete pool. A single
candidate proceeds without a selection prompt; multiple candidates ask the first
player under `rr:first-player.1`. The selection preserves the outer `chosen`
character binding. This spelling is an engine choice; a scheme, dynamic
collections and other chooser values reject it. Omission retains activation of
every candidate and the existing activation-order rules.
`isEnemyAttacker` accepts a singular card selector and tests whether that in-play
card is the current enemy attack's attacker. It does not use the active-villain
counter or a completed attack. Stage-transition projection refuses this condition
when it cannot establish the future attack relationship.
With no active enemy attack, promotion can prove a newly entering constant
inactive when its sole branch requires `isEnemyAttacker: "this"` (directly or
as the first AND operand). An earlier test, an ability-level `when`, an ELSE
branch, another selector, or an active attack keeps
the existing unsupported-stage-constant boundary.
Form-qualified `WhenRevealed` abilities retain their authored ordinals while only
the revealing player's current form is offered and resolved.

A constant gives a keyword to a class of attacks with `during` as a map (see
"What lasts for an attack, a thwart or an activation"): `{"attack": {"actor":
"this", "source": "basicPower"}}` for a basic ATK only and `{"attack": {"actor":
"you", "source": {"trait": "ARROW"}}}` for attacks made with a card of that trait.
Such grants do not become unrestricted character keywords. Damage, retaliation
and consequence previews share the engine's attacker/source/basic-power query.

### What lasts for an attack, a thwart or an activation

`during` on `grant` names the activity in progress the grant lasts for:
`attack`, `thwart` or `activation`. `rr:lasting-effects`: an effect may last
"until the end of this attack"; `rr:lasting-effects.6`: such an effect "can only
be initiated during that time period", so the ability is not offered when no
activity of that kind is in progress. An enemy's attack and its activation end
together (`rr:attack-enemy-activation.step.6`), so `attack` and `activation`
name the same period for an enemy; `activation` also names its scheme
(`rr:activation`). Writing the activity as the value of `during` is an engine
choice.

`{"grant": {"card": X, "keyword": F, "amount": N, "during": A}}` modifies the
card for that one activity: "+3 ATK for that attack". With `trait` in place of
`keyword` the card has the trait for it. The effect ends when the activity
does, by whichever path: its normal end, an attack or thwart that aborts
because its character left play (`rr:consequential-damage.2.1`: it "is not
considered to have attacked or thwarted"), or an activation that is replaced or
cancelled (`rr:activation.6`).

`{"grant": {"keyword": K, "during": "attack"}}` names no card: the attack in
progress gains the keyword. `rr:overkill.1`, `rr:piercing.1` and `rr:ranged.1`
each define their keyword on "this attack", so the subject is the attack and
never its attacker; no card reads as having the keyword, and nothing expires,
because the attack itself holds it. `K` is `overkill`, `piercing` or `ranged`;
a `card` beside one of them, and a thwart or an activation as the subject, are
refused when the book loads. Writing the subject as the absence of `card` is an
engine choice.

`{"grant": {"ignores": X, "during": "thwart"}}` names no card either: the thwart
ignores `X`. `rr:ignore`: "An ability that ignores some ability, icon, or cost
treats that ability, icon, or cost as not being in effect or present while that
ability is resolving." `X` is one name or a list of names, each something a rule
of a thwart reads: `crisis` (`rr:crisis-icon.1`: "Player cards cannot remove
threat from the main scheme") and `patrol` (`rr:patrol.1`: "The engaged player
cannot thwart the main scheme"). The names are an engine catalog; no rule of an
attack or an activation reads one, so only `thwart` can be written. Spelling it
as a slot of `grant` is an engine choice.

It stands only in the effect of a `thwart`, leading it, alone or under an `if`
with no `else`, with something else following; anywhere else, in a thwart of
several schemes, with a `card`, an unknown name, an empty list or a name twice,
it is refused when the book loads. The thwart ignores those things for
everything that is the thwart: whether it may be made against its target, and
every removal its own effect makes. Another ability resolving in a window the
thwart opens ignores nothing, and the thwart's end ends it.

The test of an `if` is read wherever the thwart's target is judged, on the
board as it then stands: when the ability is offered (for an event, under each
payment that could be made, so "if you paid with a mental resource" asks for
that resource while only it makes the target valid), and once more when the
thwart is scheduled, after costs. What it reads then is what the thwart ignores
until it ends; nothing reads the test again. Reading it then is an engine
choice. `rr:target.3.3`: "The cost of an ability or game function is not
considered when determining if that ability or game function can affect a
target", so a thwart whose target was valid when its ability was initiated is
still made when paying turned its own test false: it ignores nothing, and
whatever binds its target stops its removal.

`during` as a map names a class of activities and not the one in progress:
`{"grant": {"keyword": K, "during": {"attack": {"actor": X, "source": S}}}}`
gives K to every attack X makes with S. "Black Knight's basic attack gains
piercing" and "each of your Arrow attacks gain ranged" are sentences about
attacks, so the subject is still the attack (`rr:piercing.1`, `rr:ranged.1`,
`rr:overkill.1`) and no card reads as having the keyword. `actor` takes what
`card` takes. `source` is what the attack is made with: `basicPower`
(`rr:attack-player-ability-type.1`: "A hero or ally can use their basic attack
power to attack an enemy"), or the criteria of the card whose labelled ability
the attack is (`rr:attack-player-ability-type.2`): `kind`, `trait`, `notTrait`,
`title`, `set`, `class`, read of that card wherever it is, since an event is
never in play. A basic attack is made with no card and meets no card criteria.
Without `source` every attack by the actor is meant. Writing a class as a map
under `during` is an engine choice.

A class has one statistic: the consequential damage its ally takes after each
such attack or thwart (`rr:consequential-damage.1`). "Gentle takes +1
consequential damage after he attacks the villain" is `{"grant": {"keyword":
"attack_consequential_damage", "amount": 1, "during": {"attack": {"actor":
"this", "target": {"kind": "villain"}}}}}`. The keyword is the field of the
class's own kind (`thwart_consequential_damage` for a class of thwarts) and the
amount a written number. The ally's own field is not changed: the step that
deals the damage adds what each class admitting that attack states, and an
ally's basic-power offer reads the same amount for each enemy it could choose.
`target` takes the criteria `source` takes, of the enemy or scheme attacked or
thwarted, read of that card when the damage is dealt (an engine choice). A
thwart made with ATK is still a thwart (ruling `e4ca350534760edd`). That step
records whether a basic power was used and, for a labelled ability, the card it
is on, so a class statistic takes `source: "basicPower"`, card criteria or
none. A keyword for a class stated by its target, any other statistic and a
computed amount are refused when the book loads.

A class is stated only by a constant ability with no condition, cost or limit
of its own; an `if` in its effect is read each time the class is. It is judged
whenever an attack's keywords are read, against that attack: before the attack
exists, for an offer's preview, as while it resolves. A class of thwarts, what
a class ignores, a statistic for a class and a criterion on the target are
refused when the book loads, each by name.

A keyword for the attack in progress (`during: "attack"`, no `card`) standing
outside an attack's effect is refused when the book loads where its ability can
never have an attack (`rr:lasting-effects.6`): on a constant or setup ability,
and on one answering `WhenAttackEnds` or `WhenBasicAttackEnds`. The table of
what each triggering condition says about its own activity is
`ActivityInitiation`; it is an engine table, read off where each condition is
produced. Any other placement is left to the board.

Which activity is decided by where the grant stands, innermost first; the order
is an engine choice:

- In the effect of an `attack` or a `thwart`, it names that attack or thwart.
  A keyword the attack gains must lead that effect, alone or under an `if`
  with no `else`, with something else following: the attack has the keyword
  from its start, before its target is offered, so the consequence preview,
  the ranged check and the damage all read it. Applying it at the start
  wherever the sentence stands in the printed text is an engine choice. The
  test of an `if` is read when the attack begins.
- Otherwise it names the activity its ability answers: the attack whose
  initiation it interrupts, the activation whose boost card it is. In the
  window after "The attack ends" that attack is over, and the grant names
  nothing.
- Otherwise it names the innermost activity of that kind in progress.

Activities nest: an attack a player makes while an enemy attacks, or while
another player attack resolves, is its own activity. What was begun for it ends
with it, and what was begun for the attack around it stays.

A labelled attack or thwart is in progress until its own effect has finished.
`rr:attack-player-ability-type.2`: "resolving that ability is considered to
attack the specified target", and `.2.1`: it "is considered a single attack,
even if that attack deals multiple instances of damage"; `rr:thwart.2` and
`.2.1` say the same of a thwart. An effect that stops part-way, for a choice or
for work it scheduled, has not ended its attack: what lasts for the attack is in
force for the rest of the effect, and the attack ends, with its "after"
window, when the effect's last step is done. What follows the `attack` or
`thwart` in the containing ability comes after that window.

`delayUntil` takes the same `during`: the delayed effect waits for its condition
in that one activity (`rr:delayed-effect.1`), and is dropped unresolved when the
activity is aborted, replaced or cancelled before the condition occurs. Dropping
it is an engine choice. A `delayUntil` on `WhenAttackEnds` with no `during`
waits for the end of the attack it was made in.

`dealDamage` in the effect of an `attack` is that attack's damage
(`rr:attack-player-ability-type.2.1`: "An ability labeled as an attack is
considered a single attack, even if that attack deals multiple instances of
damage"). It takes `cards` and `amount`, or `total` in place of `amount`
(below, "A power aimed at a selection"); `maximum` and `ignoresTough` are
refused there. Damage the resolving player's own identity takes there is not the
attack's damage and stays ordinary damage (ruling 1a4413236d2a28d8: "using
Aggressive Energy to pay for Berserker Barrage will not increase the damage
Wolverine takes from its ability, just the damage he deals with it"); the
lowering reads that from the lowered selection, `you` or the identity `inForm`.
A `select` whose kinds include no villain and no minion is refused when the book
loads, and any other recipient that turns out not to be an enemy raises
`RulesNotImplementedException`: no rule says what an attack's damage to a card
of another kind is.

One instruction is one sentence, and a sentence that damages several cards
places all of its damage before any recipient is defeated. No Rules Reference
clause says so; rulings do (4856d56ac3ed46f1: "You cannot target the villain
with Shield Toss if you are engaged with a Guard minion because the damage is
dealt simultaneously. Melee works different because it is split into two effects
that each deal 3 damage"; 4272a331899c0afd: "single-sentence abilities have their
effects resolve simultaneously in MC, e.g. 'Deal 2 damage to each enemy.'"). The
placement is read from the kind of selection the instruction names, when the
book loads: a binding, a title, the last card of a selection and the queries for
the one villain or main scheme name one card; every other selection is a set and
one placement, even when it keeps one card. Deciding by the kind and not by a
count during play is an engine choice. Steps of a `seq` are separate sentences.

The implemented vocabulary covers these groups:

- control flow such as sequences, conditions, alternatives and repetition;
- player questions and resumable choices;
- card, player, area and occurrence bindings;
- resource, discard, exhaustion, counter, damage and other printed costs;
- damage, healing, threat, status, movement, reveal and activation effects;
- queries over cards, areas, traits, printed values and live state;
- lasting and constant modifiers with explicit expiry;
- setup placement and rules metadata that belongs to a printed card; and
- result-sensitive branches such as “if no damage was healed this way.”

`AbilityLowering` under `src/Marvel.Cards/Dsl/` defines the admitted vocabulary;
the types describe its operations and `src/Marvel.Cards/Run/` implements them.
Every new node needs malformed-data tests, rule-cited behavior tests and a real
supported card that needs it.

### Current vocabulary index

The Core ability book currently uses the following additional node, relation,
query, selector, and value names. This compact index is intentionally exhaustive;
`AbilityDataTests` checks the dataset against it so a new word cannot enter the
language without documentation.

```text
activation after allies alliesAndSupportsYouControl
alsoAttackEachOtherHero among
atLeast atRandom attachedThis attackDamageDealt attackDamaged
automaticTarget canAutomaticThwart canLegalPractice canThwart
canMakeTheCall cancelOccurrence cancelWhenRevealed changeForm countDiscardedInstead decreaseBoostCount
choose chooseCard chooseDiscardToShuffle chooseTopForHand
countersOn damagedHero dealDamage dealEncounterCards
bottom deck defeatedByYou delayUntil
discardHandOfKind discardHandWithResource discardTop discardUntil discardable
doubleResourceFor drawToPrintedHandSize dynamic
eachPlayer else encounterDeck encounterDiscardPile enemies incomingDamage
enemiesEngagedWithChosenPlayer enemiesWithTrait exists
finalStep generate generateTopDiscard giveAdditionalBoost
chooseHealRecipients grantCharactersControlledBy grantEach grantUntil hasStatus hasTrait heroBasicDefended heroDefended
identitiesWithinPerPlayerLimit inForm increaseBoostCount indirectDamage initiated isEnemyAttacker isFirstPlayer isKind isTitle
isYourIdentity keyword kind legalPractice mainScheme makeTheCall markThisRound markedThisRound maxBy measure minions
minionsEngagedWithYou minionsInThisGameArea moveAttackDamage moveCard mul namedInPlay nemesisMinion obligationsInThisGameArea onto options overkill
inspectEncounterTop peekTop perPlayer placeAccelerationToken
placeCounters placeThreat playFromHand playIgnoringResourceCost power powerAmount cardsDiscarded
preventDamage preventDamageFrom preventDamageWhile preventDamageWithCounters preventPlayerAttackDamage preventThreat
preventThreatRemoval putIntoPlay
recoverDiscardedByResource reduceNextCardCost remainingHealth removeCounters stunUndamagedDefendersAttacker
removeThreat removedFromGame replaceReady replaceStatus replaceThreatWithDamage requireAllyDefender revealed
ownerDiscardPile ownerHand position resolveSpecials scheme schemes search
seqEachTargeted shuffle shuffled sideSchemes soakDamage sourceKind sourceTrait spend star
spendX startingCounters statusCards takeDamage then threatCause
theMainScheme theVillain titleInPlay titled topOf
uncountedDiscarded undefendedAttack union until upgradesAndSupportsYouControl
upgradesYouControl wasDefeated withStatus withTrait
yourNemesisSetAside
```

### The vocabulary gate

Cards stay data, so that adding a card never needs a new build. The cost is
that a word added for one card regrows the tail. `DslVocabularyGateTests`
stops that from the source side, as the index above does from the book side.

The test compiles `src/Marvel.Cards` and collects every word the lowering
under `Dsl/` can match: each compile-time string constant there, wherever the
constant is declared, and the member names of each enum the lowering parses
or prints by name. A word is such a constant that starts with a letter and has
no white space or slash; prose and error-path labels are excluded. A second
test refuses any string comparison in the lowering with no constant side,
apart from four reviewed comparisons of one data value with another, so a word
cannot be matched where the inventory does not look. Envelope fields, argument
slots, bindings, named queries, results and areas are all words to the gate.
The gate does not read
engine catalogs the lowering consults by membership, such as granted keywords,
step conditions, state fields and resource types in `src/Marvel.Rules`: a name
added there is an engine change, reviewed as one.

`tests/Marvel.Architecture.Tests/dsl-vocabulary.txt` holds the reviewed split:

- **kernel**: a distinct mechanic, with its sort, the `rr:` or `pack:` rule
  that makes it one, and a one-line justification. The rule id must resolve.
  A kernel word that no rule names, such as a random draw (`atRandom`), cites
  `ours` instead: the engine chose it. Those words have a ceiling of their own.
- **structure**: not a mechanic but the shape a mechanic is written in. That is
  either an envelope field (`abilities`, `trigger`, `timing`, `effect`) or an
  argument slot of a sort (`amount`, `card`, `from`, `to`). Each one
  names its home, which is the envelope or sort it belongs to, and gives a
  one-line justification. Structure words have a ceiling of their own.
- **legacy**: today's tail. It may only shrink. A new word is kernel or
  structure, or it is not added.
- **instruction**: the `AbilityFixedInstruction` members, which may only go
  away.

Every sort and home comes from a closed set:

- **Sorts**: `effect`, `amount`, `condition`, `selector`, `binding`, `area`,
  `duration` and `trigger`, which are sorts of term, and `value` and `field`.
- **Homes**: the sorts of term, plus the envelopes `row`, `ability`, `trigger`
  and `macro`.

A kernel word of sort `field` is not a term. It is a field of a row, of one
ability or of that ability's trigger, whose name is a mechanic a rule names. It states a fact of the card or of
that ability, is never written inside an effect, and has a fixed shape, so it is
not a home for a structure word. The sort is ours.

A kernel word of sort `value` is not a term. It is one value of a closed set a
rule defines, standing in a slot a kernel word reads: `stunned`, `confused` and
`tough` in the `status` slot of `giveStatus` (`rr:status-cards.2`: "The three
status card types are"), and `alter-ego` in the `to` slot of `changeForm`
(`rr:form-change-form`: "A player can be in either hero or alter-ego form").
`hero` is the other form, and keeps its one line as a selector. `true` and
`false` are the two ways a card lies in the `faceUp` slot of `flip` and
`select` (`rr:flip`: "the face that was faceup is now facedown"); one reader
takes them in every slot that asks yes or no. A value is
kernel only when all three of these hold:

- a rule defines the set and closes it;
- one general path handles every value at run time, with nothing written in
  the card runner to execute one of them;
- a kernel word reads the slot it stands in.

The gate checks the rule id and nothing else of this: each line is a reviewed
claim. What a status card then does is rules-engine code that names it, at the
rule's own site, as the rule does.

The ability types are kernel words of sort `trigger`, values of the trigger's
`timing` field: `Constant`, `Setup`, `Resource`, `Action`, `ForcedAction`,
`Interrupt`, `ForcedInterrupt`, `WhenDefeated`, `WhenCompleted`, `Boost`,
`WhenRevealed`, `Response`, `ForcedResponse` and `Special`. Each is a bold
timing trigger with a rule of its own, or the absence of one (`rr:ability.5`).
They do not share one run-time path. The windowed types are placed by one
table (`AbilityTypes.PriorityOf` and `IsMandatory`); each of the others has an
entry point where its rule says it resolves. None is written for a card or a
scenario, so each is a distinct mechanic that a rule names. `Keyword` and
`StatusForcedInterrupt` stay legacy: no card prints either as a timing
trigger, and no row uses one.

These values stay legacy:

- a value of a set no rule closes: the timing points (`EndOfPhase` and the
  rest), because `rr:lasting-effects` introduces durations with "such as";
- a value that only a legacy word's slot reads, which goes when its word goes:
  the forms `changeForm` reads, the aspect names;
- a value one operation is written for, such as `R`, `Y` and `other-hero`.

A cost is a position that effects stand in, not a sort, so no kernel word has
the sort cost. A line whose sort or home is outside these sets is malformed and
fails the gate. So does a line with no justification, or a word listed in two
classes.

A word is structure only where it is one of these:

- an envelope field;
- part of a macro's shape (`macros`, `use`, `params`, `body`, `caption`, and the
  parameter sort names);
- a slot that a kernel word reads.

A slot that only a legacy word reads, such as `profile` for `defeatedWithProfile`, stays legacy
and goes when its word goes. A field whose name is a mechanic stays legacy until it is reviewed
as a kernel word of sort `field`, with the rule that names it: the limits and maxima
(`limitPerRound`, `limitPerPhase` and the `maxPer` words), `would` (`rr:would`) and `anyPlayer`
(`rr:ability.8`) and `startingCounters` (`rr:all-purpose-counter`) are.

The legacy, instruction, `ours` and structure counts have ceilings in the test,
and the count of card-code literals in `src/Marvel.Rules` and `src/Marvel.Cards`
has its own. A ceiling may only go down: when a count falls below it, the test
asks for the ceiling to follow. Two ceilings may rise, by reviewed exception:

- the `ours` ceiling, when a general mechanic has no rule to cite, as a random
  draw (`atRandom`), a test that a card exists (`exists`), a sum (`add`), a
  comparison (`atLeast`) and a union of selections (`union`) have none;
- the structure ceiling, when a kernel word needs a new slot, as `if` needs
  `test` and `else`, or when a rule names a part of the envelope, as
  rr:ability.13 names the form in a bold timing trigger (`form`).

A word the lowering no longer matches must be deleted from the file.

All of these choices are ours:

- the first kernel/legacy split, in which a word is kernel only where two
  independent classifications both named it a kernel mechanic under its
  current spelling;
- the structure class;
- the names of the sorts and homes;
- the three conditions on a value;
- the ceilings.

### The soundness harness

The vocabulary gate counts words; `tests/Marvel.Content.Tests/Soundness` checks
what they do. `SoundnessGrammar` builds well-sorted programs from the
card-moving and token words: every operation with every value of each
argument's sort, then 160 programs of depth 2 drawn from a seeded MT19937 stream,
joined by `seq`, `and`, `then` or `otherwise`. A selector family then puts each of a
fixed set of general selectors, every criterion of `select` alone and some
together, in each card position: the candidates of `chooseCard`, whose answer
`chosen` names, the cards of `exhaust` and `dealDamage`, the one card of
`placeCounters`, and a second choice that leaves out the first's answer. A condition family puts each of those
selectors, and each selection outside play, under `count` as an amount, alone,
and under `exists` as the test of `if` and under `count` after a step that
takes the mover out of play or changes the player's form, joined by `seq`,
`then` or `and`. A conditional family puts `exists` over those same selections,
and each other condition an Action can test, alone, negated and with an `else`,
around an effect that always applies. The two share one list of selections. A subject family
gives a card outside play to each effect that acts only in play: written,
chosen, and moved out of play by an earlier step. An arrival family moves the
mover into an open area that a later step reads. An amount family puts
`countersOn` over a bound card, over selections of none, one and several cards
and over areas outside play, with `add` and `perPlayer` written with no
operand, a negative one and a sum beyond the engine's range, as the count of an
effect and under `atLeast` and `not` as the test of `if`, alone and after a
step that places the counter counted or takes its holder out of play. A repeat
family puts counts that are zero on some scene under `forEach`, alone and beside
a step that always applies. A discard-until family discards from a player's
deck and from the encounter deck until a card meets a criterion of its own or
a relation to a card named beforehand, alone and before a draw. A names family names the answers of one choice, of
two nested choices read in both orders, and of a choice under `forEach`, puts a
name in each position a reference takes, and takes a named card out of play
before it is read; `NamedChoiceTests` holds each name to the card its own
prompt was answered with, read from the answers and the board. Each
program runs as Black Cat's Action
on three canonical Core scenes shared by every program, so no cell has a
fixture of its own. A program the loader accepts is sound on a scene when:

- nothing throws except `RulesNotImplementedException`, and that only before the
  Action is offered;
- an offered Action changes the state when it resolves
  (`rr:initiating-abilities.step.2`; ruling:342e7b62e13a6806, "you cannot
  trigger an ability that has no effect (assuming you know it will have no
  effect)");
- no card that stays in an area outside play has its damage, tokens or recorded
  state changed (`play`, rr:in-play-and-out-of-play.4);
- reversing every deck changes neither whether it is offered nor its affordance;
- neither changes when the cards of every deck are replaced, each deck keeping
  its size (`membership`): the dealt board is compared with the same board whose
  decks hold copies of one face it never deals, and two boards of equal decks,
  one holding every printed face of the deck's kinds and one a single face;
- offering draws nothing from the seeded stream, and two runs of one deal with
  the same answers end in the same state having drawn as many words;
- every area a card enters or leaves is one the engine's area-mutation query
  declares;
- every change is one `World.Digest()` records;
- the offer has a description.

The membership property also runs over every shipped ability whose effect or
condition names a pool outside play. Its effect and condition become the
mover's Action, without its trigger, cost or form, so a Core scene can offer it;
each failure in the allowlist names the admission path that reads the deck.

A cost family puts each cost that asks its player nothing before the arrow of
each conditional and of a repeat of none. Paying a cost always changes the
state, so such a program is held to more: the same cost is paid on a second
deal for an effect that only places one counter, and the program is unsound if
it leaves the same board, since its effect then changed nothing.

Window families run an ability as an Interrupt, a Response, a Forced Interrupt
and a Forced Response. Three recipes make an occurrence on every scene: Black
Cat's basic attack on the villain, the villain's attack on the player, and that
attack defended by Black Cat. None of the three shared scenes has the identity in hero form or threat
to remove, so no recipe makes a thwart, a hero's basic power or a played card;
the only subject an occurrence carries is the attack's boost card. A window
nobody has an ability in closes without a prompt, so the book also gives the
identity a witness: an optional ability with the same triggering condition and
no role, never taken. The game stops at the witness's offer, and the harness
reads there whether the generated ability is offered beside it. The properties
above are then read in the window:

- `roles`: the ability is offered, or if forced resolves, only when each role
  its trigger writes holds of the occurrence's participant, and whenever they
  all hold if its effect can always resolve. A forced ability is never offered
  as a choice (rr:forced.1). The harness reads each participant from the board
  itself, at the deal and at every stop, and follows the contract
  `OccurrenceRoleCapture` states: an actor's or target's kind, owner and
  controller as its occurrence was first seen, title and traits as the window
  opens, and what was last read in play of a card that has left it;
- hidden order and membership hold while no card of a hidden deck has been
  turned faceup;
- the game that resolved the ability is compared with the game that declined
  it or, for a forced ability, the game whose book lacks it. Areas and cards
  outside play are compared only when that other game changes nothing after the
  window, so every difference is the ability's own.

The role family writes each role absent, as each of the four words and as
criteria, on the mover and on the identity, in windows that include ones
opened after the target was defeated. A changed-facts family has the bearer
change the identity's form in the interrupt window of the villain's attack and
asks about the response window of the same occurrence. An effect family runs
the card-moving and token leaves, each in-play effect on `trigger.actor`
and `trigger.target`, and a draw by `trigger.player`, in four windows.
`soundness-allowlist.txt` holds the failures known today. The test holds the
cells to it exactly, so a fix removes its line and the ceiling falls; the list
is the work queue.

A form family (`SoundnessForms`) has scenes of its own beside `dealt`, so each
form is read where the player is in it and where they are not. `heroic` shows
the identity's hero face. `formed` adds a faceup card whose face prints "Mass
form", made after the deal as a probe, since the Spider-Man deal holds none;
`masked` turns that card facedown. Each form a row can name (hero, alter-ego,
a keyword type, a type with the title of the granting face) is the test of
`if`, alone, negated, with an `else` and after a form change. The identity
`inForm` and the `form` criterion of `select` stand in each position a card is
read. `FormReadingTests` holds each program to its answer on each scene: it is
offered exactly while the player is in the form.

`held-out-cards.json` beside it measures what the DSL can author. It holds two
samples of 60 unimplemented printed cards, six of each type, drawn by one rule
at two sets of offsets. Every card has a row, written from its printed text as
the most faithful one the DSL allows, and a list of the primitives that text
needs and no word provides. Its class is computed, not recorded:

- **a**: the row loads, and every word in it is a kernel or structure word in
  the vocabulary ledger;
- **c**: it loads and uses a legacy word;
- **d**: it does not load, or its list of missing primitives is not empty.

A row's words are its field names and the string values that are ledger words.
The ledger lists named queries as legacy, so a row with a `query` is class c. Rows for the
first sample were authored against the DSL; nobody tunes the second toward
passing. Each sample's counts may only improve. The rule is our choice.

Rows of both samples are written again once the primitive they waited for
exists, so their counts follow the work done on them. `blind-held-out-cards.json`
is a third sample of 60 cards that is frozen: drawn by a seeded rule its notes
state, from cards in neither sample and printing nothing the book or a sample
already holds, and authored once. Nobody respells a row there or empties its
list of missing primitives. `BlindHeldOutCardTests` computes the same classes,
holds their counts, and holds a SHA-256 of the cards, so an edit to any row
fails until the digest is changed in review. A class there moves only when the
ledger or the loader does: a legacy word that becomes kernel turns its rows
from c to a, and a word that is removed turns the rows using it to d, which is
the one reason its recorded ceiling may be raised. Freezing it is our choice.

### Every effect record describes itself

An offer's description is asked of the shape-specific describers first: they
word the shipped cards precisely, some from the board, and a macro's caption
names what it wrote. Where none answers, `AbilityEffectPhrase` words the
effect from its records, so a program built from kernel words in book data
has a description without wording of its own and without a new build.

`AbilityEffectPhrase.For` holds one arm per effect record, as
`AbilityEffectAdmission.For` does, and raises for a record without one;
`AbilityEffectPhraseTests` holds every record to an arm. It is its own switch,
not a member of the admission row, because a phrase decides nothing about
what the engine allows. A frame's phrase is its children's joined by how it
resolves them: `seq` by a semicolon, `and` as "at the same time", a dependent
`then` by the printed word "then" (`rr:then`), `otherwise` as "if that
changes nothing". Selections, amounts, conditions and players each have a
phrase of their own, one arm per record or value.

A phrase reads the record alone, never the board. A card from a hidden area is
named by where it comes from, "the top card of your deck", and an amount the
board decides by what it measures, never its current value. All of the wording
is ours.

### Macros

A macro names a composition of DSL words in book data, so a composite needs no
word of its own and adding one needs no build. A book, or any fragment parsed
beside it as a mod would be, has a `macros` section:

```json
"macros": {
  "spendAny": {
    "params": { "count": "amount" },
    "caption": "Spend {count} resource(s) of any type",
    "body": { "spend": { "count": { "$": "count" } } }
  }
}
```

and a row uses one with `{"use": {"spendAny": {"count": 1}}}` wherever an
effect, cost, condition, selector or amount may stand in its `effect`, `cost`
or `when`. All of this spelling is ours; no rule names macros.

- **`use` is explicit.** A macro name is never looked up as a word, so a macro
  cannot shadow a kernel word, and the vocabulary gate counts kernel words
  only. The macro words themselves are structure words, at home in `macro`.
- **Parameters are typed by sort**: `amount`, `condition`, `selector`,
  `effect`, `duration`, `word` or `player`. Each argument is checked at the
  use site by the lowering for that position, so an argument the kernel
  would refuse is reported where it was written.
- **Substitution is on parsed trees.** `{"$": "count"}` in a body is a hole
  for that argument, which is placed there as one subtree. A hole inside an
  argument belongs to no macro and is refused: arguments are hygienic.
- **No recursion.** A body may use other macros, but definitions form a
  directed acyclic graph and a cycle is a load error. Uses nest at most 8
  deep and one ability expands to at most 1024 values; both bounds are ours.
  A name defined in two fragments is an error, never an override.
- **Expansion runs first.** Each ability's `effect`, `cost` and `when` are
  expanded before any of it is lowered, so every validator sees only kernel
  words. A failure inside an expansion names the use site and the path inside
  each macro, for example
  `'01005' ability 0 at 'effect': in macro 'pair' at 'seq/0/draw/count': …`.
- **Provenance is for captions and diagnostics only.**
  `AbilityProgram.Expansions` records which macro wrote each expanded
  position, with its caption filled from the use's literal arguments.
  Execution and legality read only the kernel nodes. A captioned macro that
  is an ability's whole effect labels its offer, and one that is its cost or
  a step of it describes that part of the cost.
- **The canonical lowered text leaves provenance out.** Moving a row to a
  macro whose body is the words the row already wrote changes no face's
  digest, which is the proof that the move changed nothing.

A caption placeholder may name only an `amount`, `word` or `player`
parameter, and the argument must then be a literal number or word.

### The general selector

`select` is the one general card selector. It names every card in play that
meets a closed filter:

```json
{ "select": { "kind": ["upgrade", "support"], "controller": "you" } }
{ "select": { "kind": "ally", "trait": "AVENGER", "except": "this" } }
```

Each field is optional and narrows the selection; an empty `select` names
every card in play.

| Field | Keeps a card when | Rule |
|---|---|---|
| `in` | it is in one of the named areas outside play rather than in play; only `moveCard` and `reveal` take such cards ("Cards outside play") | rr:in-play-and-out-of-play.4, .8, .9 |
| `kind` | its current kind is the one named, or one of a list: `hero`, `alterEgo`, `ally`, `support`, `upgrade`, `minion`, `attachment`, `obligation`, `environment`, `villain`, `mainScheme`, `sideScheme`. `nemesisMinion` is the minion its nemesis set designates (rr:nemesis-encounter-set.3; .3.1 where the set holds several), so "your set-aside nemesis minion" is `{"in": "yourNemesisSetAside", "kind": "nemesisMinion"}`; it is named alone, and a trigger role does not take it (ours) | rr:in-play-and-out-of-play.1, .2 |
| `controller` | `you`: the resolving player controls it | rr:ownership-and-control.8 |
| `owner` | `you`: the resolving player owns it | rr:ownership-and-control |
| `engagedWith` | `you` or `chosenPlayer`: it is a minion engaged with that player | rr:engage, rr:player-s-play-area.3 |
| `trait` | it has that trait now, granted traits included | rr:traits.1 |
| `notTrait` | it lacks that trait now | rr:traits.1 |
| `title` | its current title is exactly that and, in play, it is a card the title refers to for this ability's card ("A title shared in play", below) | rr:referential-ability, rr:identity.2; outside play, ours |
| `form` | it is faceup and its showing face grants a form of that type: `hero` or `alter-ego` for an identity face, otherwise the type its "[type] form" keyword prints, in lower case (`mass`, `suit`). In play only | rr:identity, rr:form-change-form.6 |
| `set` | it is printed in that card set, as the card dataset names the set (`doctor_strange`, `rocket`) | rr:encounter-set, rr:identity-specific-card.2 |
| `class` | its printed classification is the one named, or one of a list (`Hero`, `Basic`, `Aggression`, …), as the card dataset prints it; "an aspect card" is the list of aspects | rr:classifications |
| `playArea` | `you`, `aPlayer` or `villain`: it is in that play area; an attachment is in its host's and an engaged minion in its player's. In play only | rr:play-area.3, rr:villain-s-play-area.2, rr:player-s-play-area.3 |
| `except` | it is not the card a binding names (`this`, `chosen`, `trigger.target`, …): "another"; or it is none of the cards a receipt (`discarded`, `exhausted`) still names | ours |
| `attachedTo` | it is attached to the one card a reference names (`this`, `theVillain`, an identity `inForm`, …). In play, a card stored beneath another and a boost card are not attached; with `in: "beneath"` it names the card the stored cards are beneath | rr:attach-to.1, rr:in-play-and-out-of-play.10 |
| `correspondingTo` | it is the card a scenario pairs with the one card a reference names: the side scheme of a villain, or the living villain of a side scheme. In play only, and only with `kind: "villain"` or `kind: "sideScheme"` alone | pack:mc03:additional-setup |
| `same` | for each key it holds, it shares that printed characteristic with at least one card the key's reference names: `{"set": <reference>}`, `{"copy": <reference>}`, or both ("Relations to referenced cards") | rr:encounter-set, rr:identity-specific-card.2, rr:copy; comparing two cards is ours |
| `notSame` | for each key it holds, it shares that printed characteristic with no card the key's reference names: "a different" | as `same` |
| `notHosts` | no card its reference names is attached to it (rr:attach-to); it takes a reference as a key of `same` does: `"notHosts": {"select": {"same": {"copy": "this"}, "except": "this"}}` is "without another copy of this card attached" | cards in play |
| `hosts` | at least one card its reference names is attached to it (rr:attach-to); it takes the references `notHosts` does: `"hosts": {"select": {"kind": "upgrade", "controller": "you"}}` is "with an upgrade you control attached" | cards in play |
| `value` | it prints at least a written number of one statistic: `{"by": "health", "printed": "true", "atLeast": 6}`, `{"by": "cost", "atLeast": 2}`, `{"by": "printedResources", "resource": "energy", "atLeast": 1}` | rr:printed; the comparison is ours |

**A title shared in play.** rr:referential-ability: "If an ability refers to a title
shared by multiple cards in the game, that ability refers only to the card(s)
that match the criteria highest in this list": the card the ability is printed
on, then "cards associated with the same identity", then player cards for a
player card's ability and encounter cards for an encounter card's. `title` in a
selection over play is such a reference, and the list is applied to it once,
before any candidate and before the selection's other criteria: the cards in
play holding the title are ranked, and only those the highest criterion keeps
can be selected. So `{"select": {"kind": "minion", "title": "Spider-Man"}}` on a
player card finds no minion while a player card of that title is in play;
applying the list to the title first is ours. A card holds every title printed
on it (rr:identity.2), so an identity whose other face shows still decides its
criterion, and the selection is then empty rather than falling to a lower one.
The first criterion applies to a source in play, since only a card in play is a
candidate. A card given a profile holds the profile's title; where another card
in play shares it the engine raises, because no rule ranks a card whose printed
set is hidden. Outside play (`in`, a `search`'s `for`), in a trigger role and in
a test of one card, `title` compares the title alone; those are ours. The
legacy `titled` reference applies the same list.

The contract:

- **What it reads.** Without `in`, only cards in play (rr:in-play-and-out-of-play.4: "Card
  abilities only interact with, and can only target, cards that are in play"),
  and only their public characteristics: effective kind, current traits and
  title, printed set and classification, controller, owner, play area, and the player a minion is engaged with. It then never reads a deck, a hand, a discard pile or
  a card stored facedown, so evaluating it reveals nothing and draws nothing
  from the seeded stream. With `in`, only the take step reads it, as it reads
  `topOf` and `atRandom` ("Cards outside play", below). Under `pack:mc11:game-areas` a card the
  source cannot affect is never selected.
- **Order.** One order, whatever the filter: the identities first, in player
  order (rr:in-player-order: the first player, then the others clockwise),
  then every other card as the board holds it, area by area as the world made
  them and each from its first card to its last. The order is ours and depends
  only on the world's state. No rule orders the cards one effect affects or
  the options a choice offers: rr:each-player.1 gives the first player the
  order in which players resolve an effect and rr:first-player.3 the order of
  simultaneous effects, and the engine asks neither. A choice offers its
  candidates in this order and a recorded game holds it.
  `inObjectIdOrder` re-sorts it where printed text needs the stable object
  order.
- **Whether a card may be attacked is the attack's to say.** The selector
  names enemies by what they are. rr:attack-player-ability-type.4: "Hero and
  ally attacks can target any enemy, unless a card ability (such as guard) is
  preventing that enemy from being attacked", so that is a property of the
  attack and not of the enemy. `attack` decides it for the enemy it would
  target: guard (rr:guard.1), a scenario's restriction to one villain, a
  prohibition on the attacking character, and an enemy that cannot take the
  damage. `chooseCard` keeps only the candidates its body can affect, so
  `{"chooseCard": {"from": {"use": {"enemies": {}}}, "effect": {"attack": …}}}`
  offers exactly the enemies the attack may target, and a counted or divided
  attack narrows its `target` pool the same way. On a board projected through
  an ability's earlier steps the attack answers again, from the guard and
  engagement that board holds, so a step that removes a guard or engages one
  changes what a later attack does. `AbilityAttackTargets` is the one owner.
- **Whether a scheme may be thwarted is the thwart's to say.** The selector
  names schemes by what they are. rr:patrol.1: "The engaged player cannot
  thwart the main scheme"; rr:crisis-icon.1: "Player cards cannot remove
  threat from the main scheme"; and a thwart removes threat from "a scheme
  with at least one threat" (rr:thwart.1.1). `thwart` decides those for the
  scheme it would target, so a choice whose body thwarts offers only the
  schemes that thwart may target, and a thwart aimed at a selection and
  `legalPractice` narrow their pool of schemes the same way. `canThwart` asks whether any scheme of
  a selector passes. Threat removed without a thwart is not bound by patrol:
  `removeThreat` applies the crisis icon and the scheme's threat itself, as
  ruling `ca713a04a3ff5491` separates initiating a thwart from removing
  threat. `AbilityThwartTargets` is the one owner.
- **Kinds that name a rule's group.** `villain` keeps leaders too
  (`pack:mc56:leaders`: a leader functions exactly like a villain), and
  `sideScheme` keeps player side schemes (rr:player-side-scheme.5: effects that
  refer to "side schemes" also refer to them). A villain or main scheme is the
  top stage of its stack, and the filter keeps whichever stage is in play when
  it reads. A description names `["villain", "minion"]` "enemy" (rr:enemy),
  `["mainScheme", "sideScheme"]` "scheme" (rr:scheme-card-type), and an
  identity beside allies that the resolving player controls "character"
  (rr:character).
- **Identities and characters are kinds.** `["hero", "alterEgo"]` names every
  identity, and a choice among them is a choice of player; `"hero"` names the
  identities in hero form (rr:form-change-form.5: an alter-ego is not a hero);
  `["hero", "alterEgo", "ally"]` names every friendly character, and with
  `"villain"` and `"minion"` every character (rr:character).
- **Where an effect acts on one card.** A slot that takes one card, such as
  the `card` of `placeCounters`, reads the selection's only card, and no card
  when it selects none. When it selects several, the player would choose
  (rr:choose-game-element.1), which only `chooseCard` asks, so the engine
  raises `RulesNotImplementedException`. An amount is different: it totals
  what it measures over every card selected ("Amounts and comparison").
- **Closed.** No arithmetic and no joins. Its one test of a value compares a
  printed value of the card with a written integer (`value`). `by` is `cost`,
  `printedResources` (with or without `resource`), or a characteristic with
  `"printed": "true"`; `atLeast` is a written number, zero or more. A printed
  value is a fact of the face (rr:printed: what is "physically printed on the
  card"), so it reads the same in a deck, a hand, in play and of a card an
  occurrence captured, and `value` is legal in `select`, in a search's `for`,
  in a trigger role and in a class's `source`. A card with a temporary profile
  is read by the values the profile defines. A wild icon is its own value and
  does not match another type (rr:wild-resource.3). Refused at load: a
  statistic of the board (`threat`, `damage`, `remainingHealth`, `basicPower`,
  a characteristic without `printed`), `boostIcons`, `type` and `traits`
  (`kind` and `trait` say those), and an `atLeast` that is an amount. The only
  relations it reads between two game elements are `except`, `engagedWith`,
  `attachedTo`, `correspondingTo`, and the tests `same`, `notSame`, `hosts`
  and `notHosts` make against cards named before the candidate is read.
- **Relations to referenced cards.** `same` and `notSame` compare a candidate
  with the cards a reference names, on one printed characteristic per key.
  `set` is the set a card is printed in, as the `set` criterion reads it; a
  card printed in no set is in none, so it shares a set with no card, which is
  ours. `copy` is rr:copy's: "any other card that shares the same title and
  subtitle (if any)", read from what is printed; a card is a copy of itself, so
  "another copy" adds `except`. A reference is a card binding (`this`,
  `chosen`, `trigger.target`, …), `{"bound": name}`, a receipt (`exhausted`,
  `discarded`), `theVillain`, `theMainScheme`, or one `{"select": {…}}`. It
  names none, one or several cards, and a relation holds when it holds with at
  least one of them: with no card named, `same` keeps nothing and `notSame`
  keeps every card. `revealed` names here every card the resolution has
  revealed. Every reference is evaluated once, before any candidate and without
  sight of it, and a candidate is then tested for membership, so a relation
  adds no join. A `select` used as a reference states no `select` in a relation
  of its own, and reads play, `in: "beneath"` or a discard pile; both limits
  are ours. A referenced card lying facedown in play or beneath a card raises
  `RulesNotImplementedException`: no rule says its set or title is known to
  compare (rr:in-play-and-out-of-play.10), while a candidate is read by its
  face as every criterion reads it. A trigger role and an activity's `source`
  take no relation. `AbilityCardRelations` is the one reader of a relation's
  kind.

  `notHosts` takes the same references and keeps a card in play that none of
  the referenced cards is attached to. rr:attach-to: an attached card is
  "placed beneath and slightly overlapped by" the game element it is attached
  to; a card stored beneath another is "not considered attached" (rr:tuck.1)
  and never counts. With no card named it keeps every card. `hosts` is the
  other answer to the same question: it keeps a card in play that at least one
  of the referenced cards is attached to, and with no card named it keeps
  none. Both read where a referenced card is, not what is printed on it, so a
  facedown referenced card is read like any other.

  ```json
  { "count": { "select": { "in": "beneath", "attachedTo": "you", "same": { "set": "trigger.target" } } } }
  { "search": { "in": ["encounterDeck", "encounterDiscardPile"], "for": { "kind": "obligation", "notSame": { "copy": "revealed" } }, "then": { "reveal": "chosen" } } }
  { "maxBy": { "of": { "select": { "kind": "minion", "notHosts": { "select": { "same": { "copy": "this" }, "except": "this" } } } }, "by": "health", "printed": "true" } }
  ```
- **Refused at load.** An unknown field or kind, an empty kind list, a kind
  named twice, and `except`, `attachedTo` or `correspondingTo` naming anything
  but a card binding (`attachedTo` and `correspondingTo` also take `theVillain`
  and `theMainScheme`); `except`, `attachedTo` and `correspondingTo` take no
  `select`. An empty `same` or `notSame`, a key of either other than `set` or
  `copy`, and a reference that is a wrapper, a ranked selection, a named query,
  `union`, `topOf` or `atRandom`; a `select` reference that states a `select`
  in a relation of its own, or that names a hand, the status cards or a
  set-aside area. `hosts` or `notHosts` with `in`, in a search's `for`, or over a `select`
  reference that states `in`: only a card in play is attached to another
  (rr:attach-to.1). `correspondingTo` loads only with `kind: "villain"` or
  `kind: "sideScheme"` alone, the two kinds a scenario pairs. A trait both
  required and excluded loads, and selects nothing. `engagedWith` loads only
  with `kind: "minion"` alone: only a minion engages a player (rr:engage), and
  `engagedWith` names no other player. `chosenPlayer` raises
  `RulesNotImplementedException` when no choice has named a player.
- **Projected boards.** Admission asks the same filter of a board projected
  through earlier steps: a card that left play is gone, a card that entered is
  kept when it meets the filter, and traits are the projected ones. A
  projection records that a card entered play but not where, so a filter on
  control that such a card would otherwise meet raises
  `RulesNotImplementedException` rather than guess its controller. A projection
  does record whom a minion engages, and `engagedWith` reads that. It records
  the host a projected step gives a card, and `attachedTo` reads that; a host
  that left play has nothing attached (rr:attach-to.1). `correspondingTo` reads
  the projection's active villain, stages and hosts. `same` and `notSame` ask
  the projection which cards their reference names, which is what the board
  those steps leave would name: a `select` reference is the projection's own
  selection; a referenced card a projected step took out of play is named no
  longer, unless its binding follows it there as `this` and `chosen` do
  (`this` until a projected step puts the source into play again as a new
  copy, rr:leaves-play.1); and the set, title and subtitle are those of the
  face the projection holds. `hosts` and `notHosts` read the host the projection holds
  for each referenced card, as `attachedTo` does, and raise
  `RulesNotImplementedException` for a referenced card a projected step put
  into play, whose host the projection does not record. `revealed` as a reference raises
  `RulesNotImplementedException` once an earlier step may have revealed a card
  the projection does not hold.
- **Traces.** A trace over repeated or ordered steps follows a filter on
  control, engagement or traits, which can change while an ability resolves,
  and one that can keep a villain, whose stage a traced defeat can replace by
  the next: the trace's villain is the stage it has in play. It reads a kind or
  title once. A trace carries no hosts: `attachedTo` reads the board's, less
  those of a host the trace discarded, and raises
  `RulesNotImplementedException` once an earlier step may have attached a card:
  an `attach`, a `moveCard` to `attachedTo`, or a
  `putIntoPlay` or `reveal`, whose card attaches where its own row says. The
  villain is the exception to a discarded host: its attachments carry to the
  stage a projected or traced defeat reveals (rr:villain-defeat.3.2), so
  `attachedTo: "theVillain"` reads them there.
  `correspondingTo` reads the trace's villain and stages, and raises without
  traced stages rather than read the board's. `same` and `notSame` read what
  is printed once; a `select` reference is asked of the trace card by card, and
  any other reference names the board's cards less those the trace discarded,
  `this` and `chosen` excepted as on a projection. `hosts` and `notHosts` read the board's
  hosts as `attachedTo` does, with the same raise after a step that may attach
  a card and the same carry to a villain's next stage.
- **Corresponding cards.** pack:mc03:additional-setup places "each side scheme
  directly above its corresponding villain". The pairs are fixed at setup, and a
  villain's later stage keeps its side scheme (rr:villain-defeat.3.1). A
  reference that names no card, or a side scheme that left play, selects
  nothing. A scenario that pairs no cards, a card in no pair, and a living
  villain whose side scheme is not in play each raise
  `RulesNotImplementedException`: no rule says what corresponds then.
- **The singular references are bindings.** `"theVillain"` and
  `"theMainScheme"` are bare words, written wherever a card is named, as `this`
  is. Each names one card or none, never a set, so it stands in a one-card slot
  without asking and without the only-match rule; `select` with the kind names
  every villain or main scheme in play. `theVillain` is the villain a card's
  text means by "the villain": the active villain where a scenario marks one
  (`pack:mc03:new-rules`: "Any card effect that refers to “the villain” only
  refers to the active villain"); where the table is split into game areas, the
  one villain the referring card can affect (`pack:mc11:game-areas`), raising
  when a card in no game area reaches several; otherwise the villain in play. A
  faceup boost card refers from its activating enemy's place, which is our
  reading (ruling 5ecfc71ddff64d39). `theMainScheme` is the main scheme in the
  referring card's game area, else the central one (`pack:mc11:areas`); that
  preference is ours. The reference is read each time an instruction needs it,
  so a step that moves the active counter changes what a later step names. A
  projected defeat that reveals the villain's next stage, and a trace over
  repeated steps, follow the reference to the stage in play. Other packs let a
  player choose which villain a triggered player ability means
  (`pack:mc21:the-active-villain`, `pack:mc45:active-villain`); no shipped
  scenario plays under them, and a binding does not ask. The spellings are
  ours.

`AbilityCardFilters` is the owner of these semantics for the cards in play,
live and projected; `AbilityCardFilterAreas` reads the areas outside play with
its criteria and `AbilityCardFilterTraces` answers for a trace. Every analysis
asks one of the three. A relation that compares a candidate with the cards a
reference names is held as one entry of the filter's list of relations:
`AbilityCardFilterReferences` says which cards a reference names, before any
candidate is read, and `AbilityCardRelations` is the one place a relation's
kind is tested. `AbilityCardFilterPhrases` words a description from the criteria: "an
upgrade you control", "another ally", "all upgrades or supports you control".
That wording is ours.

#### Cards outside play

`in` names the areas outside play the filter reads instead of play, in the
order it reads them: one area or a list of `yourHand`, `yourDeck`,
`yourDiscardPile`, `encounterDeck`, `encounterDiscardPile`,
`scenarioSetAside`, `yourNemesisSetAside` and `statusCards`. rr:in-play-and-out-of-play.4
lets an ability reach a card out of play when its text "specifically refers to
an out-of-play area", and .8, .9 and rr:set-aside-set-aside name these.
`yourNemesisSetAside` is the resolving player's nemesis set while it is set
aside (rr:nemesis-encounter-set: "each player sets aside the cards from their
associated nemesis set, out of play"); a selection and a `search` name it, and
no deck effect such as `shuffle` does. `beneath` is one more, named
alone and with `attachedTo`: the cards stored beneath the card that binding
names (rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play
cards are out of play"; that a card stored faceup there is out of play too is
ours). A `search` names no such area.

```json
{ "moveCard": { "cards": { "select": { "in": "encounterDiscardPile", "trait": "TEMPORAL" } }, "to": "encounterDeck", "position": "shuffled" } }
{ "moveCard": { "cards": { "select": { "in": ["yourDeck", "yourDiscardPile"], "kind": "upgrade" } }, "to": "yourHand" } }
{ "chooseCard": { "from": { "select": { "in": "yourDiscardPile", "title": "Bamf!" } }, "effect": { "moveCard": { "card": "chosen", "to": "yourHand" } } } }
{ "placeThreat": { "scheme": "this", "amount": { "measure": { "of": { "select": { "in": "beneath", "attachedTo": "this" } }, "total": "cost" } } } }
```

Which areas are open and which hidden:

| Area | Admission may read it | Why |
|---|---|---|
| `yourDiscardPile`, `encounterDiscardPile` | yes | rr:discard-pile.2: "Each discard pile is open information" |
| `yourHand` | yes, for the resolving player | ours: no rule says a player sees their own hand |
| `scenarioSetAside` | yes | ours: the set-aside cards are the ones a scenario names |
| `statusCards` | yes | ours: a status card lies faceup on its character |
| `yourNemesisSetAside` | yes | ours: no rule says who may look at a set-aside nemesis set |
| `beneath` | yes, while no earlier step of the ability can have stored or released a card there; after one the engine raises `RulesNotImplementedException` | ours: the engine reads what a card holds beneath it, as it counts and returns those cards |
| `yourDeck`, `encounterDeck` | only how many cards it holds | rr:search: a player looks through a deck only when searching it; rr:look-looked-at |

The contract:

- **An open area is read like play.** A selection that names only open areas
  loads wherever an ability may refer to a card outside play: the candidates of
  `chooseCard`, the card of `putIntoPlay`, the cards of `attach`, a
  condition such as `exists`, an amount such as `count`.
  `AbilityCardFilterAreas.Open` reads it, for the live board and a trace alike. A
  projected board reads it as the ability's earlier steps leave it: its cards
  less those a step took, with those a followed `discard` or `moveCard` put
  into a discard pile or a hand (`AbilityOpenAreaProjection`), so a later
  `chooseCard` in the same `seq`, or after `then`, may answer with a card an
  earlier step put there (`rr:then.1`). Every card it reads is public, so
  admission may count them, and the hidden-membership twin holds: replacing
  what the decks hold changes no offer.
- **A choice there is a choice of target.** "Return a copy of Bamf! from your
  discard pile" chooses a card; it does not search. rr:choose-game-element.2:
  "If a player card ability requires the choosing of one or more targets, and
  there are no valid targets for any part of the ability, the ability cannot be
  initiated", so `chooseCard` over an open area
  is offered only while a card there is a valid target, and asks the player
  among them (rr:choose-game-element.1), however many match. A printed *search*
  is exempt from that rule (ruling:3bdad6b3608ce352) and is not written this
  way.
- **One card named, several found.** A position that names one card without
  asking, such as the card of `putIntoPlay`, takes the only match, finds
  nothing when none matches, and raises `RulesNotImplementedException` when
  several do: rr:choose-game-element.1 makes that the player's choice, and
  only `chooseCard` asks.
- **Only a take reads a hidden area.** A deck is read once, by the step that
  takes its cards: a `search`, which takes one, and `moveCard` with `cards`,
  which takes each, both through `AbilityTakenCardsExecution`, as `topOf` and
  `atRandom` are. Reading a deck there is a search: it publishes
  `InformationKind.Search`, and the cards searched do not leave the area
  (rr:search.2). No check, projection, trace or description reads the cards
  before.
- **Admission of a take sees a public plan.** An open area is counted as it is:
  its matching cards. A hidden area is known only by how many cards it holds,
  so an ability that searches a deck is offered whenever the deck holds a card,
  and may find nothing. Permuting a deck changes no offer and no description.
- **Order.** Area by area as `in` lists them, each from its first card to its
  last; a deck's last card is its top. The order is ours.
- **Only some effects act outside play.** rr:in-play-and-out-of-play.4: "Card
  abilities only interact with, and can only target, cards that are in play
  (unless the ability text specifically refers to an out-of-play area)."
  `AbilitySubjectAreas` says, for every effect record and with no default,
  where each card selection it carries may be. A move, a reveal, a discard,
  putting a card into play, attaching or storing cards, dealing an encounter
  card and the candidates of a choice take cards from any area; every other
  record acts only on cards in play. The loader refuses one of those given a
  selection that names an area outside play, or `chosen` straight after a
  `chooseCard` or `search` among cards outside play; once an earlier step of
  the same `seq` has taken the chosen card, as `putIntoPlay` does, it is judged
  on the board. A card that leaves play while an ability resolves is a new copy
  (rr:leaves-play.1) and is no longer bound, so the effect passes it by.
- **Refused at load.** A hidden area in a `select` anywhere but the `cards` of
  `moveCard`: in `chooseCard`, `putIntoPlay`, `attach`, `exists` and every
  other position that reads cards, each of which a `search` states; `controller`
  with `in` (rr:ownership-and-control.8: "you control" refers only to cards in
  play); `engagedWith` with `in`; `attachedTo` with any `in` but `beneath`
  (rr:attach-to.1: an attached card is in play), `beneath` without it, and
  `beneath` beside another area; the kinds `hero`, `alterEgo`, `villain` and
  `mainScheme` with `in`; an area named twice; `playArea` with `in`
  (rr:play-area.1 puts a hand, deck and discard pile in their player's play area, so it
  would say nothing there). A take of one card
  (`moveCard` with `card`, or `reveal`) that would search a deck: rr:search.1
  gives the player the choice among what a search finds, which a take does not
  ask and a `search` does. A `reveal` of a player's area, which holds no encounter card
  (rr:reveal.step.4). A `discard` of cards outside play. An encounter card into
  a player's hand, deck or discard pile (rr:ownership-and-control), and a card
  into an area it is selected from, or onto the top of the deck it is selected
  from (rr:move.1).
- **Several in an open area.** A take of one card from open areas (`moveCard`
  with `card`, or `reveal`) raises `RulesNotImplementedException` before the
  offer when several cards match, since the take does not ask; `chooseCard`
  over the same selection asks.
  It raises the same way when an earlier step of the effect, or the payment,
  may change what those areas hold: the board then cannot say which card the
  take will name, and the engine does not guess. That is ours.
- **Empty decks.** A take that moves the last card out of your deck applies
  rr:player-deck.1, and out of the encounter deck rr:encounter-deck.1.
- **The engine shuffles a searched deck.** rr:search.3: "If any portion of a
  deck is searched, upon completion of that game step, game function, or card
  ability, shuffle that entire deck." A deck read by `search`, or by `moveCard`
  with `cards`, is shuffled once when the ability completes, however often the
  ability read it (rr:shuffle.2), so a row writes no `shuffle` for it.
- **A setup instruction that takes each card.** `moveCard` with `cards` and a
  `select` that names areas outside play takes each card found, and a deck it
  reads is shuffled when the ability completes. pack:mc10:side-scheme-deck:
  "search the encounter deck for each side scheme and shuffle them together
  into their own deck" is
  `{"moveCard": {"cards": {"select": {"in": "encounterDeck", "kind": "sideScheme"}}, "to": {"area": "side_scheme_deck"}, "position": "shuffled"}}`.
- **A discard from hand.** `discard` accepts a `select` whose only area is
  `yourHand` (rr:discard.3: "discarded from a player's hand or from play").
  A discard from a deck or a discard pile by criteria is refused.

#### Search

`search` is a choice inside the take: it reads its areas, and asks only when
it finds several cards.

```json
{ "search": { "in": ["yourDeck", "yourDiscardPile"], "for": { "kind": "ally" },
              "then": { "putIntoPlay": { "card": "chosen" } } } }
{ "search": { "in": "yourDeck", "top": 5, "for": { "kind": "event" },
              "then": { "moveCard": { "card": "chosen", "to": "yourHand" } } } }
{ "search": { "in": ["encounterDeck", "encounterDiscardPile"], "for": { "title": "Madame Hydra" },
              "then": { "putIntoPlay": { "card": "chosen" } } } }
```

| Field | Means |
|---|---|
| `in` | the areas searched, as `select` names them: one or a list |
| `top` | only that many cards from the top of the one deck `in` names |
| `for` | the criteria: `kind`, `owner`, `trait`, `notTrait`, `title`, `set`, `class`, `except`, and the relations `same` and `notSame`: `notSame: {"copy": "revealed"}` is not a copy (rr:copy: same title and subtitle) of any card the resolution has revealed |
| `then` | what is done with the card found, which it names `chosen` |

The contract:

- **Admission knows only that there is a card to search.** A search is offered
  when one of its areas holds a card, whatever the card is
  (ruling:3bdad6b3608ce352: a search needs "1 or more cards" to search, not a
  card to find). An area that is empty when the ability is initiated still
  admits the search when the cost or an earlier step may fill it; that is ours.
  Replacing what a deck holds changes no offer and no description.
- **The candidates exist only inside the take.** The step reads its areas when
  it resolves and at no other time. It finds nothing: `then` is skipped. It
  finds one card: that card is `chosen`, with no question (rr:search). It finds
  several: the resolving player chooses (rr:search.1), and an encounter card
  that names no player asks the first player (rr:first-player.2). The
  candidates are not narrowed by what `then` could do with them: `then`
  resolves as much as it can (ruling:99bd5c5d639281e8).
- **The question holds no card.** A pending search stores its address in the
  program. The prompt and the answer each read the areas again, so a replayed
  answer meets the same candidates, and one outside them is refused. Only the
  searching player is shown the candidates
  (`Prompt.ExposesConcealedCandidates`).
- **`chosen` is the found card only inside `then`.** After `then`, `chosen` is
  whatever it was before the search. That is ours.
- **The rest stay.** rr:search.2: "Cards being searched are not considered to
  leave the searched area." A search has no disposition for the cards it did
  not take.
- **The shuffle follows the ability.** Each searched deck is shuffled once when
  the ability completes, a search of its top cards included
  (ruling:b216c9af67e04d26: "the entire deck is shuffled"). Completion is the
  engine's: the ability's own steps have resolved, and so has everything the
  ability owns, so a card the search put into play or revealed resolves its own
  abilities against the deck as it was searched. Where the rulebook leaves that
  order open, the choice is ours. `AbilityExecution.RecordSearch` holds the
  decks, and `AbilityExecutions` shuffles them, in the order first searched,
  each drawing from the one seeded stream. A deck the shuffle reorders counts
  as the ability resolving (rr:resolve.1); a deck of fewer than two cards has
  no order to change.
- **Refused at load.** `top` with anything but one deck in `in`; `in` or a
  play-only criterion in `for`; a choice or another search anywhere in `then`,
  since one resolution binds one `chosen`; a written `shuffle` of a deck that
  the same resolution searches, which would shuffle it twice (a `shuffle` on
  the branch of an `if` that does not search is the card's own instruction and
  stays). A cost is never a search: the cost words are their own list. `find`
  (rr:find) is not a word.
- **A search takes one card.** "Search for each" is `moveCard` with `cards`
  over a selection that names the deck.

### Conditions and counts over the selector

A condition asks a question of the board, and an amount measures it. The two
kernel forms read the one selector and nothing else:

```json
{ "if": { "test": { "exists": { "select": { "kind": "minion", "trait": "DEFENDER" } } },
          "then": { "dealDamage": { "cards": "you", "amount": 2 } } } }
{ "placeThreat": { "scheme": "this", "amount": { "count": { "select": { "kind": "environment", "trait": "SPELL" } } } } }
```

| Word | Sort | Means | Rule |
|---|---|---|---|
| `if` | effect, amount | resolves `then` when `test` holds and `else`, if written, when it does not; as an amount it is one of two values, and an unwritten `else` is 0 | rr:otherwise.1.1 |
| `exists` | condition | the selector selects at least one card | ours |
| `count` | amount | how many cards the selector selects | rr:for-each |

rr:otherwise.1.1 names an effect with "a condition that is not true", and its
example reads "If you are in hero form, take 2 damage. Otherwise, …".
rr:for-each: "the number of a countable game element". No rule names a test
that a card exists, so `exists` is ours.

The contract:

- **What they read.** What the selector reads: cards in play, or the open
  areas a `select` names with `in`. `exists` is `count` above zero; neither has
  a criterion of its own.
- **A deck is refused at load.** A condition or an amount may not say what a
  hidden area holds (rr:search: a player looks through a deck only when
  searching it), so `select` with a deck under `exists` or `count` does not
  load. A printed "search your deck for X; if you do" is a `search`.
- **One answer on every board.** `AbilityCardFilters` selects the cards for the
  live board, for a board projected through earlier steps and for a traced one,
  and `exists` and `count` are that selection's size on each. Admission asks
  the projected board, so a test that an earlier step makes true or false is
  judged as it will be when it resolves: a card that left play is gone, one
  that entered is kept, and an identity a projected step turned to its other
  form is read by that face (rr:form-change-form).
- **Where a projection cannot say, either branch may resolve.** A projection
  records the cards that leave an area outside play and not the ones that
  arrive, so after the cost or an earlier step it does not decide `exists`
  over a hand, a discard pile or the set-aside cards. Admission then holds
  that `then` or `else` may resolve, and never asks the live board about a
  board that step has changed. That is ours.
- **How steps are joined decides the board.** After `seq` or `then` a test
  reads the board the earlier step leaves (rr:then). Effects joined by `and`
  resolve simultaneously (rr:and), so the group is traced in every order and a
  test beside a step is not held to the board after it. An `otherwise` effect
  follows one that changed nothing, and reads the board as it is.
- **Stated, never evaluated, in a description.** "there is a DEFENDER minion
  in play", "the number of all DEFENDER minions": a phrase reads the record
  and not the board.

`when` takes the same conditions for an ability's play or trigger condition.

The trigger's `form` field is the other condition a printed card carries
before its colon. rr:ability.13: "If the bold timing trigger of an ability
contains the word "Hero" or "Alter-Ego," the ability can only be used if the
player triggering the ability is in the specified form." It is a field of the
trigger envelope, beside `timing`, and one check reads either value.

### Amounts and comparison

An amount is a number an effect or a comparison reads. Beside a printed
integer, `count` and `if`, seven more kernel words build one, and `not` turns a
condition around:

```json
{ "grant": { "card": "this", "keyword": "attack",
             "amount": { "countersOn": { "card": "this", "counter": "momentum" } } } }
{ "placeCounters": { "card": "this", "counter": "charge", "count": { "perPlayer": 3 } } }
{ "if": { "test": { "not": { "atLeast": { "value": { "count": { "select": { "kind": "environment" } } }, "count": 1 } } },
          "then": { "gainSurge": 1 } } }
{ "dealDamage": { "cards": "chosen", "amount": { "min": [10, { "mul": [2, { "countersOn": { "card": "this", "counter": "energy" } }] }] } } }
{ "draw": { "player": "you", "count": { "floorDiv": { "value": { "count": { "select": { "in": "yourHand" } } }, "divisor": 2 } } } }
```

| Word | Sort | Means | Rule |
|---|---|---|---|
| `countersOn` | amount | how many counters of the named type are on `card` | rr:all-purpose-counter |
| `perPlayer` | amount | the printed value times the players who started the scenario | rr:per-player-icon |
| `add` | amount | the sum of its operands; no operand is 0 | ours |
| `min` | amount | the least of its operands, of which there is at least one | rr:max-maximum.6 |
| `mul` | amount | one amount taken a written number of times; with no operand it is 1 | rr:for-each |
| `floorDiv` | amount | `value` divided by the written positive `divisor`, rounded down | ours |
| `atLeast` | condition | `value` is `count` or more | ours |
| `not` | condition | its condition does not hold | rr:otherwise.1.1 |

rr:all-purpose-counter: "Card abilities can create and define a number of
different counter types". rr:per-player-icon: the icon "next to a value
multiplies that value by the number of players who **started** the scenario".
rr:otherwise.1.1 names "a condition that is not true". No rule names a sum or
a comparison of two values, so `add` and `atLeast` are ours.
rr:max-maximum.6: "The parenthetical "(to a maximum of [value])" within an
ability imposes a maximum on that ability", which is every printed use of
`min`. rr:for-each: "an effect is repeated based on the number of a countable
game element", which a card prints as "N for each" and `mul` writes; that a
factor may be negative, so that `add` can subtract, is ours. No rule names a
division. Cards print "for every 2" and "half, rounded down", and
rr:modifiers.5 rounds up only "after all modifiers have been applied", so
`floorDiv` is ours.

The contract:

- **What a card value reads.** `card` of `countersOn`, like `of` of `measure`,
  takes a reference to one card (a binding such as `this`, `you` or `chosen`,
  a name, `titled`, `theVillain`) or a selection that names a set (`select`,
  `union`, `minBy` and `maxBy`, a receipt). A reference is one card or none,
  and raises where it finds several. A set is totalled over every card of it,
  as `count` is their number; it never asks which one. That split and that
  total are ours. No card is 0 (rr:non-numerical-variable: a value nothing
  defines is "equal to 0").
- **A deck is refused at load.** `select` with a deck under `countersOn` does
  not load, as under `exists` and `count`: an amount may not say what a hidden
  area holds (rr:search).
- **Refused at load.** A negative `perPlayer` value: no printed value beside
  the icon is below zero. An operand of `add` that is not an amount, and a
  `value` or `count` of `atLeast` that is not one. A `min` of no operand. A
  `mul` with more than one operand that is not a written integer: a product
  of two amounts read from the board is no "N for each". A `divisor` that is
  not a written positive integer.
- **Arithmetic is total.** An amount is a finite tree, so evaluating it ends.
  A sum beyond the engine's range stays at the greatest or least value instead
  of wrapping, and so do a product and a per-player value. Only the result is
  held there, so the order of the operands never changes it. A division rounds
  toward the lesser number, below zero as above it. That is ours. A sum may be
  below zero; the effect that reads it decides what a negative amount does.
- **One evaluator.** `AbilityExpressionEvaluation` computes every amount and
  tests every condition, over the selector evaluation of the board it is
  asked about. A trace that follows a villain to its next stage adds the
  operands it traced with the same bounded sum and product. A
  comparison after a step that can change what it reads is not answered
  ahead of time: admission holds that either branch may resolve, and the test
  is read when it resolves.
- **The other comparisons are written with these.** At most *n* is
  `not atLeast n + 1`; fewer than is `not atLeast`; "there is no" is `not`
  over `exists`.
- **Stated, never evaluated, in a description.** "the number of momentum
  counters on this card", "3 per player", "… is at least 3": a phrase reads
  the record and not the board.

`atLeast` keeps the slot names `value` and `count`; `count` is the number slot
of several kernel words as well as the amount word.

The threat, damage and statistics of a card are read by `measure`
("Measures"). Not yet in this form: the conditions `and` and `or`, and the conditions
that test one bound card (`hasTrait`, `isKind`). Each stays legacy until it
reads the selector the same way. A filter on a trigger's subject, actor or
target is written on the trigger ("Which occurrences a trigger answers").

### Choice bindings

A choice binds its answer so that later steps of the same ability can name it.
Two kernel words read the latest answer, and `bound` reads an answer by the name
its row gave it (below); all three cite `rr:choose-game-element`, whose
first clause makes the resolving player the one who chooses.

| Word | Names | Set by |
|---|---|---|
| `chosen` | a card | a `chooseCard` answer, a chosen cost card, a scheme choice, and, for the length of the power, the target a power was aimed at |
| `chosenPlayer` | a player: the owner of the card the latest `chooseCard` answer named, or, before any answer, of the `chosen` card | a `chooseCard` answer; a power's target or a cost card does not replace an answer |

- **Scope.** A binding belongs to one resolving copy of one ability. Another
  ability, or another copy of the same one, has bindings of its own.
- **Lifetime.** A binding holds from the answer until the next choice of the
  same resolution replaces it, or the resolution ends. It outlives the body of
  the `chooseCard` that made it, so a step after the choice still names it. A
  power's target is `chosen` only while the power resolves; the outer binding
  is back for the steps after it. The choice of a status card to remove gives
  the outer binding back after its body too. A paused resolution keeps its
  bindings: a continuation records them.
- **Identity.** A binding names one card in one place, as an incarnation. When
  that card leaves the area it was chosen in and comes back, it is a new
  object, and `chosen` names nothing; only a villain's next stage, which
  `rr:villain-defeat.3.1` calls the same character, is followed.
- **A chosen card that left play.** `chosen` still names the physical card
  after it leaves play, until it returns as a new copy. A name bound with `as`,
  a trigger role and an `exhausted` receipt card do not: each names nothing once
  its card is out of play (`rr:leaves-play.1`). The difference is ours and is
  kept on purpose. A condition reads what the chosen card was after it is gone
  (`hasTrait`, `isKind`, `wasDefeatedByDamage`), the projections that admit an
  ability follow the card the same way, and an instruction that acts only on
  cards in play does not act on it. `putIntoPlay` of `chosen` binds `chosen`
  again to the copy that entered, so a later step acts on that ally. A row that
  means the card a step discarded writes `discarded`.
- **Before any choice.** Reading `chosenPlayer` when no card has been chosen
  raises; it never guesses a player.
- **One `chosen`.** A second card choice replaces `chosen`. A resolution that
  must read two chosen cards after the second answer gives the first a name.

#### Named choices

`"as": <name>` on a `chooseCard` gives its answer a name, and
`{"bound": <name>}` reads it wherever a card binding stands: a card position,
`except`, `attachedTo`, a member of `union`. `chosen` still names the latest
answer.

```json
{ "chooseCard": { "from": { "select": { "kind": "ally" } }, "as": "guard",
    "effect": { "chooseCard": { "from": { "select": { "kind": ["villain", "minion"] } }, "as": "foe",
        "effect": { "seq": [ { "exhaust": { "bound": "guard" } },
                             { "dealDamage": { "cards": { "bound": "foe" }, "amount": 2 } } ] } } } } }
```

No rule names a chosen element afterwards (`rr:choose-game-element` only has
the player choose it), so every part of this is ours:

- **A choice's name holds one card.** A choice's answer, and the targets of a
  power aimed at a selection ("A power aimed at a selection", below), are the
  only things a name is bound to; a power's name holds its several targets. An occurrence's participants keep their reserved words
  (`trigger.actor`, `trigger.target`, and `trigger.player` for its player), a
  number stays a `result`, and a player is read from a card as `chosenPlayer`
  reads one. Those kinds are bound at other times, by the occurrence or by a
  step that counts, and are not given a second spelling here.
- **Scope is the choice's own `effect`.** A name is read nowhere else: not in
  its choice's `from`, not in a step after the choice, not in an `otherwise`
  beside it. So a read never meets a name no answer has filled. A choice nested
  in the effect reads the outer name, which is how two choices are told apart.
  An effect that resolves at a later timing point (`delayUntil`, `eachTime`)
  starts with no names.
- **One name, one choice.** A name may not be given again inside the effect of
  the choice that has it. A choice inside `forEach` or `eachPlayer` binds its
  name again each time round.
- **Spelling.** A lower-case letter, then letters and digits. The explicit
  `bound` keeps a row's name apart from every DSL word, now and later.
- **Macros.** Names are checked on the expanded row, so a name a macro body
  writes follows the same rule at its use site.
- **In play only.** A named choice is made among cards in play: `as` is taken
  only by a choice whose `from` is a `select` without `in`, the one selection
  that says of every card it keeps that it is in play. Any other is refused
  when the book loads.
- **Identity.** A name names nothing once its card has left play or is a later
  copy (`rr:leaves-play.1`: "a new copy of the card"); a villain's next stage is
  followed (`rr:villain-defeat.3.1`). This is the rule `trigger.actor` and
  `trigger.target` follow. `trigger.subject`, the card the occurrence was
  about (`rr:triggering-condition`), follows it for a subject captured in play;
  one that was never in play, a revealed treachery or a played event, is named
  where it lies. It follows no villain to its next stage: the subject keeps no
  record of a successor, so naming a villain stage that left play while a
  villain is in play raises `RulesNotImplementedException`. An occurrence
  records who controlled each participant: an identity or ally by its play
  area, any other player card by the play area that holds it or else by its
  owner (`rr:ownership-and-control.2`, `.4`), an encounter card by the
  scenario. A role's `controller: "you"` reads that. `chosen` differs today: it goes on naming a card
  that has left play until that card enters play again.
- **Admission.** A choice is admitted by binding each candidate in turn and
  judging its effect, a nested choice inside an outer candidate; a name is bound
  with its candidate. A read that reaches no bound name raises
  `RulesNotImplementedException` before the offer.
- **A paused resolution keeps its names**, as it keeps `chosen`.
- **Descriptions.** The choice reads "choose an ally as “guard”" and a read
  reads "the card chosen as “guard”", so the row's own word ties the two.

### Boost-icon counts

Ruling 6962a015e8597900: "Boost icons are counted whenever a game step or card
ability determines the exact number of boost icons on an encounter card." The
engine makes each such count an occurrence, `WhenBoostIconsCounted`, with an
interrupt window. A boost card turned faceup during an enemy activation is
counted in that faceup occurrence (ruling 937d6ff4f970a1da); an authored
ability counts the encounter cards a node reads immediately before that node
resolves, through a measure whose `total` is `boostIcons` and through
`boostIcons: <card>`. A counted card keeps its number for the rest of that
resolution. Engine choice: a count that no interrupt could observe completes
without a window, so a game with no count interrupt keeps its outcomes; the
boost faceup window's label still names `WhenBoostIconsCounted`.

`boostIcons: <card>` reads one bound card's counted boost icons.
`{"measure": {"of": "discarded", "total": "star"}}` counts the cards discarded
in this resolution that print a star in their boost area; rr:boost-boost-icon.1
says a star "is not itself considered a boost icon", so it is not a boost count.
`uncountedDiscarded` selects the cards this resolution discarded and has not
counted yet, so the player chooses the order in which a per-card count resolves
(rulings a5028ed150b39433 and 805b3f9b199ca68b).

Inside a count's interrupt, `increaseBoostCount: "trigger"` and
`decreaseBoostCount: "trigger"` change that count by one, never below zero; a
decrease needs a positive count. `countDiscardedInstead: "trigger"` replaces the
counted card with the card the same ability last discarded. Only a count still
being made can be changed. The encounter modifier `encounter_boost_icons`
granted by a constant adds to every scenario-owned encounter card's icons while
that constant is in play (ruling 805b3f9b199ca68b).

An optional interrupt with `"would": true` is offered in its own stage before
interrupts to the same occurrence without it (rr:would). Responses cannot use
`would`.

`namedInPlay: "Pietro Maximoff"` is true while a card in play has that title or
subtitle; rr:team-up.2 and ruling 82607e2d70cbf9dd treat a subtitle as a name.
`card_cost_increase` granted on an identity increases each card that player
plays by its amount.

### Powers initiated before earlier steps

`attack` and `thwart` accept `initiated: 1` when the power follows steps that
resolve before it, as in Swift Retribution (15014) and Bait and Switch (15030).
The power was initiated with its card (rr:initiating-abilities step 6), so its
target is not checked again when it begins: a guard or patrol minion gained
during the earlier steps does not stop it (rulings 6fd4652a06512d03,
ca713a04a3ff5491). As for any labelled ability, the performer's stunned or
confused status is resolved at initiation, so a status gained during the earlier
steps does not stop the power either.

### Hand plays and looked-at cards

`playIgnoringResourceCost: "game"` offers the resolving hero a card in hand to
play ignoring its resource cost, through the same scoped play as
`playSharedHeroTraitCard`. It must begin an Action without an arrow cost.
rr:ignore.1: no resources are paid, so no cost increase or reduction is applied
or consumed, and a paid-resource condition reads the empty payment (ruling
77085e3b31a219a4). rr:requirement-resources.2 excludes a card with a resource
requirement. `result: "printedCostPlayed"` then reads the
played card's printed resource cost, per player where printed.

`playFromHand: {"reduction": N, "optional": "true"}` offers the resolving player
any card in their hand to play with its resource cost reduced by N, never below
zero. The spelling is an engine choice. `optional` makes the prompt declinable
(rr:may); without it a card must be chosen when one can be played. It is a
permission to play outside the game's timing (rr:play-restrictions-and-permissions.2),
so it works in either form and in any phase; the card's own form requirement,
uniqueness, limits and other restrictions still apply. It lowers only as the whole
effect or as the whole body of a `player: "defeater"` `eachPlayer`, because nothing
resumes after the play but the frame's end. Crystal Ball (16130) uses it.

In every scoped play an event is played by triggering one of its Actions
(rr:player-turn.5.d), priced and admitted by the ordinary Action procedure at the
scoped price: its arrow cost is paid together with the reduced resource cost
(rr:cost.5), and cost targets are offered on the play. An Interrupt or Response
event is never offered, because its own triggering condition is not occurring
(rr:initiating-abilities step 2). An event with more than one Action that can be
triggered at once raises, since rr:event.1's choice between them has no prompt.
When no card can be played, the scoped play resolves nothing without asking.

`chooseTopForHand` accepts `rest: "bottomOfDeck"`: the cards not added to hand
go to the bottom of the deck. With two or more of them the player answers one
ordered choice, top to bottom; the last card named becomes the bottom card.
The default `rest` is `discard`.

`WhenHeroThwartRemovesAllThreat` joins a thwart's occurrence when a removal by
that thwart takes a scheme's last threat while the thwarting identity is in
hero form. Answer it with `alsoHappened` on `WhenThwartEnds`.

### Forms

A player's forms are read off the faceup faces in play and never stored
(`Forms.Grants`, [forms.md](forms.md)). The identity's face gives hero or
alter-ego form (rr:identity). rr:form-change-form.6: "Cards with the '[type]
form' keyword grant an identity unique forms". Printed text names such a form
by the face granting it and the keyword's type, "Dense mass form", so a row
names a form by a `form` type and an optional `title`. Both are card data in
the card dataset's spelling, the type in lower case; neither is a word of the
DSL, so a new form needs no build.

`inForm` reads a form in two positions, with the same slots:

```json
{ "inForm": { "player": "you", "form": "hero" } }
{ "inForm": { "player": "you", "form": "mass", "title": "Dense" } }
```

- As a condition it is true while the player is in the form. With `title` the
  form must be the one a face of that title grants. `player` is any player a
  condition can name.
- Where a card is read it names that player's identity while they are in the
  form, and no card otherwise. rr:form-change-form.5: "While a player is in
  alter-ego form, card abilities that interact with their hero do not interact
  with their identity", and .4 says the same of the alter-ego. It is one card
  or none, so it also stands where one card is read: `attachedTo`, the row
  field `attachTo` and the host of `statusCardsOn`. Only `player: "you"` is
  read there; that limit is ours, since no printed card refers to another
  player's identity in one form.

The criterion `form` of `select` keeps the cards that grant a form, "your suit
form upgrade":

```json
{ "select": { "form": "suit", "owner": "you" } }
```

The criterion `faceUp` of `select` keeps the cards in play lying one way:
`"true"` the faceup ones, `"false"` the facedown ones; without it both are
kept. A facedown card is still read by its face for the other criteria, which
is ours, so `form` with `"faceUp": "false"` keeps the facedown cards whose face
would grant the form, "a facedown energy form upgrade":

```json
{ "select": { "kind": "upgrade", "form": "energy", "faceUp": "false", "controller": "you" } }
```

A selection outside play does not take `faceUp`; that refusal is ours.

A trigger's `form` field stays `hero` or `alter-ego`: rr:ability.13 names only
those two before a bold timing word. A keyword form on a trigger is a `when`
condition.

A description words a form as printed text does: "you are in Dense mass
form", "your hero", "your alter-ego", "suit form upgrade". "Your identity in
Dense mass form", for an identity read in a keyword form, is ours.

An admission trace that follows a form change holds a hero or alter-ego form
to the identity's projected face. It reads a keyword form off the cards as
they lie, and refuses a projected step that moves a card granting one. It
refuses a titled hero or alter-ego form once the identity may have turned,
since rr:form-change-form says only that the identity is then in the other of
the two.

### Flip

rr:flip: "When instructed to flip a card, turn that card upside down so that
the face that was faceup is now facedown." A card stores two facts, the side
that shows and whether it lies faceup, and `flip` changes one of them on every
card it selects:

```json
{ "flip": { "card": "this" } }
{ "flip": { "card": "chosen", "to": { "faceUp": "true" } } }
{ "flip": { "card": { "select": { "form": "energy", "owner": "you" } }, "to": { "faceUp": "false" } } }
```

- **Without `to` the card is turned over.** A card of two sides shows the
  other one. A card of one side has a card back, so it lies the other way up.
  A card of three or more sides raises `RulesNotImplementedException`:
  rr:flip.1 says such a card flips "any time the faceup side of the card
  changes" and not which side it arrives at.
- **With `to` it is turned faceup or facedown where it lies**, "flip that card
  faceup". A card already lying that way is not flipped, and a double-sided
  card is never turned facedown (rr:double-sided-card: "neither of its sides
  has a card back").
- **What the card keeps** is `CardFlip.Turn`'s to say, for every flip in the
  engine: an identity keeps everything (rr:form-change-form.2); a side of the
  same card type keeps "all attached cards, tucked cards, status cards, and
  tokens" (rr:flip.2.1); a side of a different card type discards them
  (rr:flip.2.2), and with them the damage on an ally or minion, which is
  damage tokens (rr:damage.2). A card turned facedown or faceup where it lies
  keeps everything, and every flipped card stays ready or exhausted and the
  same copy; those two are ours.
- **The flip is an occurrence.** Each card is flipped by its own step: the
  interrupt window, then the turn, then the response window (rr:interrupt.3).
  A flip after which a player's forms differ is a form change
  (rr:form-change-form.6.2: it "does count as changing form for the purpose
  of triggering card effects") and answers `WhenFormChanged` for that player;
  it never spends the one voluntary change (rr:form-change-form.3). Every
  flip, a change of form by flipping the identity included
  (rr:form-change-form.1), answers `WhenCardFlipped`. The flipped card is the
  `subject`, so a row on the side that then shows reads "after you change to
  this form" as `{"event": "WhenFormChanged", "subject": "this"}` and "after
  this card flips to this side" as `{"event": "WhenCardFlipped", "subject":
  "this"}`. A card lying facedown has no active ability, so neither answers
  for a card that was turned facedown.
- **Which cards it flips.** Only cards in play. A card that cannot be turned
  the way asked is not a valid target (rr:target.3), and the effect resolves
  against the others (rr:target.4.1). An identity that cannot change form
  cannot be flipped (rr:cannot.1). A card with a temporary identity, such as a
  facedown Drone, raises. So does turning facedown a card that is not an
  upgrade or a support: printed text turns a player's upgrades facedown where
  they lie (21001b), and no rule says what a facedown character, scheme or
  encounter card in play is.
- **Nothing may follow it.** A flip changes the kind, title, traits and
  abilities of its card and the forms of its player, and no projection follows
  that. An ability in which any effect could resolve after a `flip` raises
  `RulesNotImplementedException` before it is offered: a flip is the last step
  of a `seq`, the continuation of a `then`, a branch of `if`, an option of
  `choose` or the body of `chooseCard`, and never under `and`, a repeat or any
  other frame. That limit is ours.

`changeForm` stays the word for "change to hero form": it names the form, asks
which of several faces is meant, and is refused by a card that says a player
cannot change form. Its turn is the same `CardFlip.Turn`.

### Identity form destinations

The engine chooses `changeForm.to` spellings. `hero` and `alter-ego` name a
form; `other-hero` names the other hero face when a hero face is active; and
`{"face":"12001c"}` names an exact face of the changing physical identity.
A current destination has no effect. A foreign face or a generic form with
multiple possible destinations is unsupported and raises rather than choosing.
Form-change effects do not consume the voluntary form-change receipt.

Exact and other-hero destinations are currently admitted only as standalone
instructions. A composed ability containing either raises during preflight:
the existing dependent and repeated traces do not yet project an exact face or
its traits. This boundary does not admit Ant-Man content.

## Generic selection and temporary identities

`peekTop: "anyDeck"` first asks which nonempty deck to inspect. Its subsequent
`CardLook` prompt grants only the acting player sight of that deck's top card,
including its full printed text, until acknowledgement. It neither moves the
card nor shuffles. The selected card, area and incarnation live in the existing
ability continuation; visibility is prompt-scoped rather than a face-up mutation.
The villain and main-scheme decks expose their current in-play top stages.

`inspectEncounterTop: {"count":3,"result":"treacheriesLookedAt"}` privately
shows up to the requested number of encounter deck cards, in top-to-bottom
order, without moving, revealing, shuffling or replenishing them. Its single
acknowledgement retains the treachery count as `result: "treacheriesLookedAt"`
for subsequent effects. Alternatively, `result: "boostIconsLookedAt"` retains
the sum of printed numeric boost icons on those inspected cards; star icons and
boost ability text contribute nothing. The result is recorded on acknowledgement,
and admission does not inspect hidden printed values to predict it.
Only the acting seat receives those prompt context
faces; acknowledgement revokes that visibility. The pending decision excludes
intervening game actions. This inspection does not support pre-then completion.

`inspectDiscardOrderEncounterTop: 3` privately retains up to three physical
encounter top cards, discards one chosen card, then asks for the remaining
physical cards in top-to-bottom order. The cards remain in that deck during
inspection; only the acting seat sees their faces until the ordered return.
The discard follows ordinary encounter-deck reset rules.

`{"select":{"kind":["hero","ally"]} }` selects hero-form identities and allies.
`{"select":{"kind":["hero","alterEgo","ally"]} }` includes identities in either form for effects that
name friendly characters; it is not appropriate when printed text names heroes.
`allies` includes other players' allies, while `"controller": "you"` restricts
selection to the resolving player's control.

`withStatus` filters a selection to in-play characters currently afflicted by
`tough`, `stunned`, or `confused`. For example,
`{"count":{"withStatus":{"cards":{"select":{"kind":["hero","alterEgo","ally"]} },"status":"stunned"}}}`
counts stunned friendly characters across all players. An identity in either form
and each in-play ally can count; an enemy, a card out of play, and a Steady
character with only one stunned card do not. The selector reads the current
board when its numeric expression resolves, and projected admission reads
projected status counts and Steady.

`withTrait` filters by current engine traits. Black Panther's upgrades are data:
`{"withTrait":{"cards":{"use":{"upgradesYouControl":{}}},"trait":"BLACK_PANTHER"}}`.
`inObjectIdOrder` sorts a selection by ascending stable physical object id.
Projected engagement retains membership, not movement chronology. An unordered
`last` over engaged enemies after projected re-engagement raises
`RulesNotImplementedException`; explicit object-id ordering remains supported.
The global Drone relation authors this order; engaged relations retain area order.
The `faceUp` criterion of `select` filters physical facing; it never assigns meaning to a concealed card.
`last` selects the final card in the operand's existing order, retaining topmost
public discard semantics. `inPlayerArea` takes `area` and `player`, and
`withMatchingPlayerArea` filters identities by matching cards in their player's
public `area`, optionally by `kind` and `trait`. These public area operations
reject hidden decks and hands. Querying an empty area does not allocate it.

`defineProfile` declares an immutable blank-minion identity at an unconditional,
cost-free Constant ability root. Its fields are `id`, `title`, `kind` (`minion`),
`traits`, and integer `baseValues` (`SCH`, `ATK`, `HP`; positive HP required).
`engageTopAsMinion` takes `player`, `count`, and a declared `profile` id. Lowering
rejects missing, duplicate, nested and unknown definitions before gameplay.
The generic engine operation moves the top physical player card into engagement,
assigns that identity, and turns it facedown without activating the underlying
printed abilities, resources, keywords or traits. Base values precede ordinary
continuous modifiers. Ultron's profile is authored on 01140; selectors compose
Minion, DRONE trait and facing as required by each card's printed text.

`defeatedWithProfile` takes a declared `profile` and optional `faceUp`
(`"true"` or `"false"`; absent, either facing). It selects the physical cards defeated
with that assignment in the current occurrence, using captured incarnation and
facing facts. It requires that each selected copy has left play and has not
reentered. `moveCard` with `to: "ownerDiscardPile"` places every selected
physical card on top of its owner's discard. Ultron Drones authors its Forced Response through these
operations; profile loss on departure does not erase the current defeat's facts.
An unrelated defeat or a new incarnation cannot reuse that provenance.

The physical card owns its printed faces and stable object id. Its composed
`CardInstanceState` owns the current copy's profile, damage, readiness and tokens.
An in-play move preserves that state. Leaving play detaches it immediately;
ordinary minion defeat returns the underlying physical card to its owner's
public discard and restores printed characteristics. Active resolutions retain
only their own last-known source quantities, serialized under reserved
`__continuation.source_state.` result keys; a new resolution reads the new copy.
The hidden digest records the assignment.

## Questions and continuations

An ability may stop for player input. The engine puts a typed decision on the
agenda and keeps enough information to resume the same ability and node.

The continuation records stable data such as the source card, ability address,
selected targets, paid resources and intermediate results. It never stores a C#
delegate or a copy of the effect tree.

Card-labelled attacks and thwarts carry one `CardPowerContinuation` intact from
the interpreter to the queued power and back. Rules owns status replacement,
legal targets, source/performer identity, target incarnation, enclosing
occurrence, timing and the reveal's gained-Surge fact. Cards owns the
continuation's structural path,
bindings and resumption. `CardPowerInvocation` describes the power being
initiated; it does not flatten the interpreter's suspended work into arguments.
`AbilityPowerResolution` resumes the power and its containing ability, while
`AbilityWindowResolution` owns activation of an ordinary window ability.

This preserves the engine contract:

```text
(state, input) -> (state, prompt, events)
```

No gameplay thread blocks while waiting for input. Replaying the same decisions
against the same seed reaches the same continuation points.

Delayed activation effects live in `AbilityGameRuntime`, separately from the
compiled program. Completing an activation consumes its ordered list before
running the effects. Continuation result maps and card bindings remain local to
their resolution; agenda continuations capture the data needed to resume them.

An effect delayed `after` an activation receives `activationDamageToYou`: `1` when that
activation dealt damage to the resolving player's identity, otherwise `0`.
This is recipient evidence, not a damage quantity. Ally-only damage does not
qualify; overkill dealt to the identity does. Damage dealt remains distinct from
damage taken or prevented under `rr:damage.3.2`.

An effect delayed `after` an activation reads that activation through
`{"measure": {"of": "activation", ...}}`. Its `defeats` are the character
defeats in that exact activation's immutable completed attack receipt:
`CompletedEnemyAttack.DefeatedCharacters` retains each defeated card, its kind
and its incarnation before departure or player elimination. The count survives
delayed choices in the ordinary result memory. It is zero for surviving or
prevented recipients, schemes and canceled attacks. A queued activation has its
own identity (`rr:activation.8`) and cannot contribute to this receipt.

`wasDefeatedByDamage` takes a card selector and tests whether the most recent
direct damage node in this resolution defeated that exact card incarnation.
The receipt survives suspended choices and the defeated card leaving play or
returning; a retained `chosen` binding identifies the original incarnation.
An empty receipt is false. An attack-damage completion clears this direct-damage
receipt and does not supply attack-defeat results. Selecting the latest receipt is an
engine convention for expressing printed "defeated this way" conditions; this
does not change `wasDefeated`, which reads defeats in the current occurrence.

An actor role of `you` requires the player's identity, rather than an ally they
control. `WhenBasicAttackEnds` distinguishes completed basic attacks from card
ability attacks within `WhenAttackEnds`, as required by One-Two Punch.

Card and selector evaluation uses `AbilityQueryContext`, which captures binding
incarnations and ordered power targets while reading the board in place. The
query services receive no event sink or execution continuation.
`AbilityExpressionContext` also captures result bindings, discarded cards,
payment and the current power amount. Numeric and predicate evaluation use
these inputs through the concrete `AbilityExpressionEvaluation` collaborator.

Each evaluation returns its information observations. Live effect consumers
publish them when resolving a number, condition or card selection. Repetition
counts and per-card alteration conditions use the same boundary. Legality,
projection and prompt construction do not publish observations. Short-circuited
branches neither read cards nor report exposure.

Preflight can refuse a singular area lookup through a narrow admission policy.
That policy receives only the requested area types. It cannot execute an effect
through the evaluator. Counter-placement preflight admits its numeric reads
before payment, using separate candidate bindings when an earlier choice is
pending. Live resolution recomputes the amount from the resulting state.

## Costs and legality

An ability known to have no effect is not initiated. ruling:342e7b62e13a6806:
"you cannot trigger an ability that has no effect (assuming you know it will
have no effect)"; ruling:e015aa6cd98e8ef2: such an ability "will have no
effect, and therefore cannot be initiated". Both were asked of an ability whose
cost could be paid, and `rr:target.3.3` leaves the cost out of whether an
ability can affect a target. An `if` whose test is false and that has no `else`
answers admission *inert*: it asks for no target and changes nothing. An effect
beside it that applies outweighs it (`rr:target.3.4`), and an ability whose
effects are all inert is not offered, played or initiated. "Assuming you know"
is read narrowly, and that reading is ours: the `if` is inert only when no
payment, earlier step or later binding can change what its test reads. A
`forEach` whose count is zero repeats nothing and answers inert on the same
terms; that is the ruling's own case, an ability that counts icons of which
there are none.
Admission is asked before the cost is paid (`rr:initiating-abilities.step.2`
precedes step 5), so it answers each test as the payment leaves it, where that
is known. `AbilityPaymentFacts` states, for every cost record, which kinds of
fact paying it changes, and for every condition, amount and selection record
which it reads: readiness, damage, status cards, tokens, the cost's own choice,
the resources paid, the cards in play, and the cards in each kind of area
outside play. A payment that writes nothing the test reads leaves the test as
the board reads it. A cost the area projection follows card by card (healing,
damage and the defeat it causes, a card discarded or returned to hand with what
is attached to it, counters removed, threat that leaves the main scheme short
of its target) is traced, and a test the projection decides is answered on the
board the trace leaves; so `discard this -> if this is in play` is not offered
and `discard this -> if this is not in play` is. Everything else is not known:
the `if` is not inert, and the ability may be initiated, as the ruling allows
for "costs on incomplete information". An ability that answers the payment
itself is not anticipated. Which facts are told apart, and that last reading,
are ours.

A card a cost takes from the top of your deck is not one the projection names
(`rr:deck`), but how many cards each pile holds is public, and the trace follows
that. A deck that keeps a card puts unnamed cards in its owner's discard pile:
a selection with no criterion but its areas selects each of them, so the pile
is known to hold a card, and one with a criterion may or may not, which stays
unknown. A deck that empties is made anew from its discard pile, and its player
is dealt an encounter card, which may empty the encounter deck in turn
(`rr:player-deck.1`, `rr:encounter-deck.1`); a pile made into a deck is known
to hold nothing. The dealt card is followed, unnamed, to its player's dealt
encounter cards; the acceleration token is not followed. A
test is answered on the traced board when it reads nothing the trace does not
follow.

A current trait is a printed one or one a continuous effect grants or removes,
so it depends on a pile, a hand or a counter only where a constant ability of a
card in play reads one: `AbilityConstantReads` collects what those abilities
read, and a constant of a shape it does not know is not narrowed. A modified
value is still taken to depend on every such fact. Both readings are ours.

`cost: {"discardUntilMinionEngaged":"you"}` discards from the encounter deck
until a minion is discarded, then puts that exact physical minion into play
engaged with the resolving player. These two instructions together are the arrow
cost. Offers inspect available counts and legal effects, without inspecting
hidden deck identities. The retained payment waits for entry, Quickstrike and
engagement responses before initiating the effect once. A no-match or prevented
entry leaves the cost unpaid and completes the event without its effect;
encounter exhaustion still resets the deck and adds acceleration. The current
Defender clarifications are pinned in `datasets/rules-graph.json` as
`ruling:6e301a347a5392fb` and `ruling:a1f4982cfebcd768`.

This cost is admitted only as a standalone arrow cost. Any `and` containing it
raises `RulesNotImplementedException` during lowering before payment. Entry responses cannot expose partially paid
compound costs under `rr:cost.5`; simultaneous compound payment remains unsupported.


Target selection and payment are separate. A target answers what the effect will
act on. A payment records what the player spent to initiate it.

The engine preflights an ability before offering it. It checks the printed form,
live conditions, target availability, limits, maxima and ability to pay. An
offered affordance must remain legal when taken against the same state.

`AbilityReachabilityContext` holds immutable assumptions for one speculative
path: possible prior effects, payment changes, form changes and selected cards.
Sequence steps and continuation candidates receive separate snapshots. A child
probe cannot overwrite its parent's assumptions or leave a mode set afterward.

Elimination and damage share bounded calculations owned by `Marvel.Rules`.
`EliminationLayout` reads ordered placements and eliminated seats through
`IEliminationLayout`. It identifies the next player, retained minion trees and
cards leaving the eliminated play area. The live reader uses current placements;
the ability reader applies known departures and engagement changes without
moving cards. The shared calculation refuses unsupported permanent-attachment
departures. Live elimination still owns discard destinations, events, attack
termination and continuous-effect settlement.

`DamageAssignment` distinguishes damage dealt, damage taken and spending one
tough status card. Live damage, damage descriptions and both ability trace paths
use its step-2 calculation. Live damage supplies step-3 prevention and retains every callback,
status discard, placement and defeat window. The calculation does not predict
future choices or make an unsupported replacement safe to project.

`RuleProjection<T>` distinguishes one known result, possible alternatives and
unsupported calculations. Power analysis stores each alternative as a separate
`AbilityPowerState`; an aggregate cannot supply the first alternative's fields
as though a player selected it. Required unsupported facts raise before payment.
Damage descriptions report uncertainty without turning it into a predicted
health value. See [shared domain calculations](architecture-domain-calculations.md)
for the ownership boundary and remaining extraction candidates.

A labelled-power sequence may finish with an independent live tail, including
`giveStatus` on `chosen` guarded by `isInPlay: "chosen"`. The targeted power
retains that recipient's incarnation; use `chosen` inside its body when later
instructions must affect the same copy. Departure makes the guard false, even
if the physical card reenters before the tail runs. Damage and its defeat
interrupts, choices and responses settle before the tail and ability completion.
Suspension admission still projects the prefix to validate damage batches and
unsupported departures. Only an independent final tail permits an opaque minion
defeat interrupt to settle live. Full state projection preserves every ordered
predecessor, including a nested sequence ending with an independent draw.
If any later instruction needs a projected board read, ordinary projection and
unsupported-window guards still apply before costs. This bounded composition
does not predict hidden encounter draws or admit Black Widow content.

`AbilityInitiationEvidence` holds the checks that live resolution must retain,
including label validation and scoped target exceptions. It belongs to one
ability resolution, not the shared program. Payment or suspension cannot erase
an exception already established before the cost.

Costs are atomic where the rules require them to be. A failed component does not
leave earlier resources, cards or exhaustions spent. When the protocol cannot
represent a required choice, the engine raises before changing the board.

`AbilityPaymentRules` owns cost eligibility, pricing and complete payment-answer
validation. It reads the board, source and payer without a resolution frame or
event sink. `AbilityCostSelection` supplies card-valued choices and identifies
the physical counter pool a cost can remove. Shared typed-tree inspection lives
in `AbilityEffectStructure`, which receives instructions but no game state.

`AbilityEventPayment` prepares an event's resource payment before any cost moves
a card. Its plan captures selected generators, paying hands, allocated resource
types and cost modifiers. Commitment moves the event out of hand, registers its
paid resources, spends the generators and consumes those modifiers. Preparation
and commitment occur together after initiation revalidation; the plan is not a
saveable continuation.

`AbilityCostPayment` prepares an ordered arrow-cost plan from the complete
validated answer. It captures selected cards, resource requirements, variable
amounts and source incarnation. Commitment takes only the counter-pool reader,
trigger and event sink; it returns healed damage, spent energy and suspension,
not a general effect frame. Taking damage precedes irreversible costs; combined
resource components spend once; other components retain authored order.
`AbilityCardOperations` shares exhaustion and counter removal with effects,
using `ICardCounterPools` from the executing interpreter. Event damage modifiers
are read live through `AbilityEventModifiers`, including after earlier costs.
The runner owns post-payment continuation and copies the typed payment results
into that ability's result scope.

## Results and ordered resolution

Effect interpretation reports whether an effect applied. This is gameplay state,
not coverage bookkeeping. Conditional text such as “otherwise” and “if no damage
was healed this way” depends on the result of the preceding effect.

Structural nodes do not claim their children’s work. A scheduled attack,
activation, reveal or choice finishes only after its continuation knows what
happened. Cancellation remains distinct from successful resolution.

Text after `then` resolves only when the text before it resolved in full, and
text after `otherwise` only when it did not resolve at all (`rr:then`,
`rr:otherwise.1.2`). Admission must know which before the ability is offered,
so `AbilityEffectResolution.For` holds one arm per effect record that says how
completely the effect resolves on the board: not at all, in part or in full.
It is exhaustive in the way the admission row is, and
`AbilityEffectResolutionTests` holds every record to an arm. The rules do not
define "fully resolve" (ruling:d7c29493c75f9d8a), so an arm answers only where a
rule or ruling decides and the resolution itself reports the same measure
(`AbilityCompletionSupport`): an amount that can fall short is measured against
what is there, an effect on several cards across the cards it can affect
(`rr:target.4.1`), and damage counts as dealt whether or not it is then
prevented (ruling:e4fb5b0b155bb23f). Every other arm raises
`RulesNotImplementedException` by name before the offer: one for an effect
whose outcome a player's later choice decides, one for an effect nothing
measures. Which arms answer is ours.

A dependent pair that an area projection passes through is judged on the
projected board. Healing, threat removal, a form change and hit-point
assignment read the projection. Any other effect answers as its record does on
the live board, which is the projected board only while no projected step has
changed it; after one has, it raises by name.

`grant` and `grantEach` name no duration, so they are a constant ability's own
effect and apply while its card is in play. A lasting effect has "a specified
duration" (`rr:lasting-effects`); an ability that resolves writes `grantUntil`
for a timing point or `grant` with `during` for an activity in progress,
and a book that puts a grant with no duration anywhere else is refused when it
loads.

A source leaving play does not stop the ability it already initiated. The tree
continues with its captured source and occurrence context unless a rule or node
explicitly stops it.

## Constant effects

`{"isInPlay":"chosen"}` asks whether the retained selected incarnation is
currently in play. It is false after departure, including when the same physical
card has reentered as a new incarnation. Retained out-of-play facts remain
available to other conditions. A follow-up that engages an attacked enemy can
combine this condition with its printed trait requirement before `putIntoPlay`.
This condition also participates in projected entry and departure checks.

Constant abilities describe values the engine reads from the current board.
They do not run once and cache their answer. The interpreter evaluates their
conditions against the same projected state used for legality and resolution.

Temporary grants name their expiry, such as the end of an attack, activation,
phase or round. An unknown field or duration fails rather than registering a
modifier that nothing reads.

## Authoring a supported card

Use this order:

1. Read the joined, corrected printed face in `datasets/cards/`.
2. Check `datasets/marvelcdb-faq/`, `datasets/rulings/` and applicable rules
   packs for a ruling or product rule.
3. Add or update the card row in `datasets/abilities/abilities.json`.
4. Use an existing node when it has the exact printed meaning.
5. Add a node only when a supported card exposes a missing reusable concept.
6. Add rule-cited behavior tests and mutation coverage for every new decision.
7. Run the full dataset, behavior and test gates.

Do not author from an old implementation or a live card website. Printed text
comes from `datasets/cards/`, and rules come from the vendored authorities.

### The parts of a cost and spending resources

The text before the arrow is one part, or two or more parts joined by `and`:
`"cost": {"and": [{"spend": "energy"}, {"heal": {"card": "you", "amount": 1}}]}`.
`rr:cost.5`: "If multiple costs for a single card or ability require payment,
those costs must be paid simultaneously", which is what `and` says (`rr:and`).
`seq` is refused before the arrow, because its sentences resolve each fully
before the next (`rr:then`) and a payment does not: taken damage is prepared
first, every `spend` is merged into one price, and defeats are settled after
all parts. A cost that prints "then" is still paid together; writing it `and`
is ours. The parts are one flat list, so `and` does not nest there. That is
ours too.

A part is written with the word an effect uses for the same thing, and lowers
through the effect lowering: `exhaust`, `discard`, `moveCard`, `removeCounters`,
`heal`, `dealDamage`, `takeDamage`, `placeThreat` and `discardTop` have one
spelling on both sides of the arrow. `AbilityEffectPayment.For` says for every
effect record whether it may stand there, and any other word is refused when the
book loads: "'draw' cannot stand before the arrow". A payment commits every
part in one decision (`rr:initiating-abilities.step.5`), so before the arrow a
record takes only the shapes a payment can bind before anything changes: the
card is `this`, `you` or a titled card you control, and an amount is a positive
integer (for `removeCounters`, also every counter of the name on the card, or a number the payer chooses). Which records pay, and in which shapes, is ours; `AbilityCostShape`
refuses every other shape when the book loads. Words that only a cost uses keep
their own lowering: `spend`, `spendX`, the deck and campaign procedures
(`dealEncounterCard`, `discardUntilMinionEngaged`, `invocationTop`,
`consumeCampaignCard`) and the chosen costs described below. Each has an effect
record of its own (`AbilityCostEffect`, and `AbilityEffect.Spend` for a price),
with an arm in every effect table that says it is performed only while paying.

A compiled ability's cost is the effect record of each part, in the order
written (`CompiledCardAbility.Cost`; empty for an ability without one), and the
payment reads those records and nothing else. A part can be paid when its
record can be initiated and resolves in full (`rr:cost-arrow-icon`,
`rr:cost.10`): `AbilityCostContract` asks the record's own arms in
`AbilityEffectAdmission` and `AbilityEffectResolution`. A `heal` part is asked
that on each board the payment projects: the damage an earlier part or a
damaging resource ability deals is there to heal, and the effect record reads
damage from that board. Four things are the payment's own and stay outside the
effect tables, which is ours:

- a price (`spend`) is allocated once across every generator of the whole
  payment (`rr:cost.4`);
- a choice made while paying is counted among the cards its `select` holds, in
  the order the board holds them, less the card being played or used and, for
  an exhaust, less the exhausted ones (`rr:exhausted.2`); a cost that names a
  card by its title names exactly one, and choosing among two is not what it
  asks;
- a deck-top discard is paid when the deck holds that many cards
  (`AbilityDeckCosts.CanDiscard`): the tables do not say what resolving one in
  full is;
- the deck and campaign procedures answer by their own procedure, and a random
  discard from hand resolves in full when the hand holds that many other cards.

No effect arm asks whether it is being paid. The descriptions a player reads
for a cost are `AbilityCostDescription`'s, written from the same records.

A resource type is written by the name `rr:resource.2` gives it: `energy`,
`mental`, `physical` or `wild`. Every slot that takes a type takes the name:
`spend`, `generate`, `printedResources`, the `resource` slot of `measure`,
of a chosen-number `spend`, of `chooseDiscardToShuffle` and of
`discardResourceIcons`,
the `resource` criterion of `select`, `discardHandWithResource`,
`recoverDiscardedByResource` and `printedCostResource`. Where a
slot takes several resources it takes a list of two or more names, one name for
each resource, and one resource is written as the bare name. The letters `Y`,
`B`, `R` and `G` are the engine's wire format (`Marvel.Rules.Play.Resources`)
and are not a book spelling. That the book writes the rule's names is ours.

`spend` (`rr:cost.3`: "To pay a resource cost, a player spends resources that
they generate") has one spelling for each price:

```json
{ "spend": "energy" }                                // one energy resource (rr:resource.4)
{ "spend": ["energy", "mental", "physical"] }        // one of each named type
{ "spend": ["physical", "physical"] }                // two physical resources
{ "spend": { "count": 2 } }                          // 2 resources of any type (rr:resource.3)
{ "spend": { "count": 2, "distinct": 1 } }           // 2 resources, each declared a different type
{ "spend": { "printed": ["energy", "mental"] } }     // those types, printed resources only (rr:printed.1)
```

`count` is a positive integer. `distinct` is the marker `1` and is refused
with a count above the four types. `printed` takes no other slot; under it a
wild resource is not another type (`rr:printed.1.1`). Two `spend` parts under
one `and` add up to one price. The spellings are ours.

### A chosen number, and reading a payment afterwards

`{"spend": {"count": "anyNumber", "resource": "energy"}}` is "spend X energy
resources": the payer chooses the number (`rr:cost.9`), at least one, of the one
type `resource` names. That it is at least one and names one type is ours.
`resource` is refused with an integer `count`: three energy is written
`["energy", "energy", "energy"]`.

A row reads a payment with `measure` over one of two receipts. `paid`
(`rr:cost.3.1`): "Resources generated to pay for an ability on a card are
considered to have been paid for that card". `overpaid` (`rr:cost.4.1`): they
"are considered to have been overpaid for that cost and were not paid for that
cost". A payment holds resources, not cards, so the measure takes `resource`
alone, and neither word stands in a card position.

```json
{ "atLeast": { "value": { "measure": { "of": "paid", "resource": "energy" } }, "count": 1 } }
{ "measure": { "of": "paid" } }
{ "measure": { "of": "overpaid" } }
{ "measure": { "of": "overpaid", "resource": "energy" } }
```

What the engine keeps decides what a row may read, and each limit is ours:

- **A type that was paid is a yes-or-no question.** It is written as `atLeast`
  with `count` 1 and refused at load anywhere else. A wild resource the payer
  does not declare is declared by a search that compares only whether a type
  was paid (`rr:wild-resource.1`), so a count of a type could be a guess. Each
  resource counts as the type its payer declared.
- **The number paid is the chosen number.** `paid` without `resource` is
  admitted only when the ability's cost is a chosen number, and reads that X.
- **Overpaid resources are kept for a card entering play.** `overpaid` is
  admitted only on the card's own `WhenCardEntersPlay` ability, and one ability
  reads one overpaid type, since one overpaid wild would count toward each.

### Counters removed this way

`removeCounters` takes its `count` as a number or as any amount. "Remove all"
and "remove each" are the amount that counts them, `countersOn` of the same card
and counter:

```json
{ "removeCounters": { "card": "this", "counter": "barrage",
                      "count": { "countersOn": { "card": "this", "counter": "barrage" } } } }
```

After the arrow the amount is read when the removal resolves, and the removal
takes what the card holds up to it (`rr:and.1`: "Resolve as much of each effect
as possible"). Before the arrow the whole count is owed
(`rr:cost-arrow-icon`), so a counter cost takes a written number, "each", or a
number the payer chooses; any other amount there is refused at load until a
printed card needs one, and a cost of "each" on a card holding none cannot be
paid. `rr:cost.9` gives "any number" and "up to" a minimum of one; holding
"each" to it is ours.

### A chosen number of counters

Before the arrow, and only there, the `count` of `removeCounters` may be a
number the payer chooses: `{"upTo": N}` (`rr:choose-game-element.3`) or
`"anyNumber"` (`rr:choose-game-element.4`), the spellings a `chooseCard`
before the arrow takes. `rr:cost.9`: "If a cost requires a number of game
elements equal to 'any number' or 'up to' a given number, a minimum of one such
game element is required to pay the cost." "We Are Groot" (16006) prints
"Remove up to 4 growth counters from Groot → choose that many friendly
characters. Give each of those characters a tough status card":

```json
{ "cost": { "removeCounters": { "card": "you", "counter": "growth", "count": { "upTo": 4 } } },
  "effect": { "chooseStatusRecipients": { "from": { "select": { "kind": ["hero", "alterEgo", "ally"] } },
              "status": "tough", "count": { "measure": { "of": "removed" } } } } }
```

The payer defines the number in the payment decision, as a printed X is
defined: the offer's price carries a request named for what is counted
(`growth counters`) with the least and greatest number it will take, and the
answer carries the number under that name. The least is 1 and the greatest is
the printed ceiling or what the card holds, whichever is less; a card holding
none cannot pay. Once defined, the cost is the removal of exactly that many,
and `removed` reads it.

An ability is admitted under a number as it would be under the fixed removal of
that many, with `removed` already that number (`rr:cost.6`). The ability is
offered when some number admits it, the offered range runs from the least to
the greatest number that does, and the answered number is admitted again before
anything is paid: a number outside the range, or one the effect could do
nothing with, pays nothing (`rr:cost.10`). An ability with no resource cost is
offered at a price of `0` that carries only the request.

The limits are ours. A cost chooses one number: a chosen removal stands beside
no `spend` of `anyNumber`, no second chosen removal and no other
`removeCounters`, and is paid alone or beside an `exhaust` or a resource price;
beside any other part it raises when the book loads, since the payment's
projections of a heal, of damage and of a card leaving play follow a written
count only. It raises too as the cost of a resource ability or of a forced
ability, which no payment decision offers. A chosen number after the arrow is refused at load, since no
printed card chooses one there. The request's name is the counter's name
followed by "counters".

`{"measure": {"of": "removed"}}` is the number of counters this ability has
removed this way, by its cost and by its effects so far
(`rr:non-numerical-variable`). It holds what actually left: the whole count of
a cost, and for an effect what the card gave (ruling `a1a372ea9b59ba4e`). It
only grows while the ability resolves, is kept across a suspension, and is
never on the board. Wilt (16025) prints "Remove 3 growth counters from Groot.
If no growth counters were removed this way, this card gains surge":

```json
{ "seq": [
  { "removeCounters": { "card": "you", "counter": "growth", "count": 3 } },
  { "if": { "test": { "not": { "atLeast": { "value": { "measure": { "of": "removed" } }, "count": 1 } } },
            "then": { "gainSurge": 1 } } } ] }
```

The limits are ours. A tally is one number, so the measure takes `of` alone. It
is refused at load in an ability with no `removeCounters` in its cost or effect,
and in one whose removals name counters of more than one name. Moving a counter
is not removing one: `moveCounters` does not add to it.

### Spending as an option of a choice

A card that prints "Choose: Either spend ... or ..." is a `choose` whose
options include `{ "spend": ... }`, in printed order:

```json
{ "choose": { "options": [
  { "spend": ["energy", "mental", "physical"] },
  { "exhaust": { "select": { "kind": ["hero", "alterEgo", "ally"], "controller": "you" } } } ] } }
```

The option takes the price a cost takes: a type, a list of types, or
`{ "count": N }` for resources of any type. A price of printed resources, of
distinct types or of a chosen number is refused as an option, and `spend` as a
step of an effect is refused: it stands before the arrow or in `choose`. Both
refusals are ours. The answer that takes the option also names what pays it, so
there is one payment procedure for a cost and for an option.

The option is legal when the whole price can be paid. For a player card that is
`rr:choose-option.2.1`: an option cannot be chosen when it would "Have a cost
the player cannot pay." For an encounter card it is ruling 83a89ecd98c0099b:
"you must choose an option that you can fulfill."

When no option of an encounter card's choice is legal, a `spend` of which some
resource can be paid is offered at the largest part of its price that can be
paid. Ruling 304a4798e0b453b4: a player "must choose the option they can fully
resolve; if there isn't one, they must choose what they can most fully resolve".
Ruling 83a89ecd98c0099b, on Sonic Boom: "If you cannot fulfill either option,
then you must do as much as you can, which typically means discarding one or
two different resource icons from your hand." So Sonic Boom with every
character exhausted and only a mental and a physical resource to spend asks for
those two. Three things here are ours: only a `spend` is offered in part, and
other options are not ranked by how fully they resolve; among several largest
parts of a price the one keeping the earlier written types is charged; and a
choice of which nothing at all can be done is not asked. A price of both named
types and a number raises `RulesNotImplementedException` when part of it would
be charged, since no printed option has one.

### Damage a card says is taken

`{"takeDamage": {"cards": "you", "amount": 2}}` is damage the card says is
taken. `rr:cost.12`: "If taking damage is a cost, that cost is not considered
paid unless all of that damage was taken", against `rr:cost.11`, where damage
dealt as a cost is paid "even if some or all of that damage is prevented". The
word stands before the arrow and after it. It takes who takes the damage and
how much, and no other slot.

After the arrow it places damage exactly as `dealDamage` does. What differs is
what admission and resolution answer. Ruling e4fb5b0b155bb23f: "if you are
Tough, you cannot 'take damage' as an option on Hydra Bomber, so you must place
1 threat on the main scheme." So taken damage has no valid target, and resolves
not at all, when a card it names has a tough status card or cannot take damage;
otherwise it resolves in full. As an option of `choose` it is then not offered;
before `then` or `otherwise` it counts as not resolved. `rr:choose-option.1`
limits an encounter card's options only by valid targets, so this rests on the
ruling and not on a clause. That every card named must be able to take the
damage, and that hit points remaining are not asked, as the cost does not ask
them, is ours. A row writes `takeDamage` where the card prints "take" and
`dealDamage` where it prints "deal".

### Proving a rewrite changes nothing

A rewrite of ability rows or of lowering that should change no behaviour must
leave every face lowering to the same program. `LoweredAbilityTests` holds the
shipped book to `tests/Marvel.Content.Tests/Cards/lowered-abilities.digest`,
one digest per face of the canonical text of its lowered program, and names
each face whose program changed, appeared or disappeared. Reformatting
`abilities.json` changes no digest; changing what a face does changes that
face's.

The canonical text is the compiled abilities and the per-face facts the
program keeps (authored, placement-only, setup controller, attachment, counter
pool, scheme destination, hand resource form), written field by field with
lists in order and sets and dictionaries sorted. To read a difference, print it
on both sides and diff them:

```bash
dotnet run --project tools/Marvel.Abilities.Lowered -- dump 01001a > after.txt
# the same command on the base branch, into before.txt
diff -u before.txt after.txt
```

When the difference is intended, record the new baseline and review the
changed digest lines with the change:

```bash
dotnet run --project tools/Marvel.Abilities.Lowered -- write
```

## Fail-closed contract

Malformed authored data raises `AbilityException` before gameplay. A valid
instruction can still reach a rule situation the engine cannot implement;
that raises `RulesNotImplementedException` rather than guessing an outcome.

The engine refuses these states:

- a reachable face has no authored row;
- a card row contains an unknown field or malformed node;
- an effect names an unsupported query, binding, cost or duration;
- a required choice cannot be represented without guessing; or
- a card crosses a product boundary that setup does not support.

These failures are part of the product boundary. Replacing one with a no-op can
turn an unsupported game into a plausible, incorrect one.

### Forced “would” interrupts

A forced trigger may include `"would": true` to give it priority over ordinary
forced interrupts to the same condition (`rr:would`). Webbed Up uses this for
attack replacement; status-card priority remains higher. The parser rejects
this marker on timings other than `ForcedInterrupt` and `Interrupt`. An optional
interrupt that carries it is offered in a stage of its own, before the optional
interrupts to the same condition that do not carry it, and each stage has its
own round of passes. Scarlet Witch's Chaos Control (15001a) is one. The Core
optional damage-prevention and imminent-threat windows isolate their conditions
without the marker.

A trigger's `event` must be a condition the engine produces
(`StepConditions`), as `alsoHappened` must. A row naming any other is refused
when it is read, so it cannot load and never fire. A resource ability and a
Special are reached by a direct call and their `event` is that call's label.

`WhenCardWouldBeDiscardedFromPlay` is the condition of a card about to be
placed into a discard pile from play (`rr:discard`), whatever instructed it. Its
`subject` is that card. It is read only with interrupt timing: nothing records a
discard that happened, so a response to it is refused when the dataset is read.
A replacement is an ordinary effect that moves `trigger.subject` somewhere else;
once it has, the discard is no longer imminent (`rr:replacement-effect.1`) and no
other interrupt to it is offered. A card's attachments are discarded as it leaves
play (`rr:leaves-play.2`), so a replacement that moves a card with attachments
waits for each attachment's own window before the card moves, and a row with no
`subject` answers those discards too. `cancelOccurrence` of this occurrence raises.
A discard from a hand or a deck is not this condition
(`ruling:6c77632d95782198`). Which discards can wait for the window, and which
raise when an interrupt is waiting, is in
[timing.md](timing.md#would-discard-replacement).

`WhenCardWouldReady` is the condition of every ready instruction: the end of
the player phase, a card effect's `ready`, and a delayed ready. One instruction
readies its cards together, so `subject: "attachedTo"` or `"this"` matches each
card the instruction still would ready. `replaceReady: "attachedTo"` replaces
the imminent ready of this attachment's host (`rr:replacement-effect.1`): that
card stays exhausted while the instruction's other cards ready. It resolves only
while the host's ready is imminent. Cancelling a whole would-ready occurrence with
`cancelOccurrence` raises. A replaced card-effect ready counts as not resolved,
so `then` text after it does not resolve (`rr:then.2`). The window and its
ordering are described in [timing.md](timing.md#would-ready-replacement).

`cancelOccurrence: "trigger"` cancels the occurrence the ability is timed to
(`rr:cancel.1`: "Cancel abilities interrupt the initiation of effects and
prevent them from resolving"), whatever kind of occurrence it is. Nothing
dependent on it triggers (`rr:cancel.5.1`). `preventDamage` names
`trigger.target`, alone or as `card` beside an `amount`, and reduces the damage
about to be placed on it (`rr:prevent.1`); with no amount it prevents all of it.
`preventThreat` takes an amount and reduces the threat about to be placed
(`rr:prevent.2`). Each reads only the occurrence it interrupts, so one path
serves an enemy's activation and a card ability alike. These three, `would` and
`anyPlayer` are held by `ReplacementWordTests`.

### Campaign rewards and physical storage

`reduceFirstAllyCost` takes a positive integer in a direct, unconditional Constant
ability on an identity face. It reduces the first ally played by any player each
round while that face is active. The selected identities' compiled abilities on
all forms determine whether the engine records ally-play history; unrelated Core
and Rise of Red Skull games allocate no history effects. An accepted ally play
records history even while the reducing face is inactive. Putting an ally into
play and rejected payments do not. Pricing is read-only, and the marker expires
at the end of the round. This is the Living Legend prerequisite, not pack admission.

A cost names a card other than its source or the payer's identity by title:
`{"select": {"title": "Helicarrier", "controller": "you"}}`. `rr:cost.7`: "that
player must pay costs with cards and/or game elements they control", so the
select says both and no other criterion. Missing, uncontrolled, out-of-play and
ambiguous matches are unpayable: a title that names two controlled cards names
neither, which is ours. The card is bound by incarnation when payment is
prepared. `{"exhaust": <that select>}` exhausts it and needs it ready
(`rr:exhausted.2`). `{"moveCard": {"card": <that select>, "to": "ownerHand"}}`
returns it to its owner's hand before the post-arrow effect and discards its
attachments through ordinary departure handling; the card may be exhausted.
`consumeCampaignCard` binds a campaign TECH reward, discards it, and records its
physical campaign key as removed before resolving the ability effect. Untracked,
already removed, or non-TECH instances cannot pay this cost.

`storeBeneath` moves selected `cards` underneath a selected `host` outside play.
`faceUp` controls public visibility; optional positive `randomCount` selects without
replacement using the seeded game stream. `{"select": {"in": "beneath", "attachedTo": "this"}}`
selects those stored cards, separately from in-play attachments. Host departure discards stored cards to their
owners' discard piles.

The top 8 cards of your deck go facedown beneath a card as a repeated move:
`{"forEach": {"count": 8, "effect": {"moveCard": {"card": {"topOf": "yourDeck"}, "to": {"beneath": "this"}}}}}`.
Each move takes the deck's current top, so a deck that empties part-way resets
under `rr:player-deck.1`, dealing its encounter card, and placement continues
from the new deck (ruling a31d988626f0879e on Stolen Memories). With an empty
deck and discard pile there is no card to take (`rr:player-deck.4`).

A scenario's own deck is a declared area ("Declared areas", below). A row forms
it with `moveCard` to `{"area": <id>}` at `position: "shuffled"`, and
`{"reveal": {"topOf": {"area": <id>}}}` resolves its top card through the
ordinary encounter reveal procedure. Refilling an empty deck from its discard
pile belongs to the declaration, not to a row.

`preventSideSchemeDeparture: "this"` is a constant instruction, optionally inside
an `if`, that prevents this side scheme leaving play. It also prevents defeat
and its defeat events (ruling:25a8a46bc9925963); it does not prevent threat removal.

`allowPlayBeneath` is a Constant permission with printed `kind: "Event"` and a
`trait`. The engine may play matching owned cards stored under the live controlled
host as if in hand; the query never moves them to hand or makes them resources.

### Restricted resource abilities

A resource ability may declare `"resourceRestriction": "arrowEvent"` (Expert
Marksman), `"resourceRestriction": "aspectCard"` (Finesse), or
`"resourceRestriction": "event"` (Biokinetic Polymer Suit). The test-local
Black Widow's Gauntlet interpretation uses `"resourceRestriction": "preparationCard"`
for a Preparation card's resource or ability cost, excluding unrelated ability
costs. Its Resource
trigger has no form restriction. This spelling is an engine choice and does not
admit Black Widow content. The payment engine
checks the cost's actual card before offering or spending the source. Finesse
can pay an aspect card's printed cost or a cost within its ability
(`ruling:6800619dc41a043c`); ability-cost context does not activate card-play-only
resource multipliers. The restriction is valid only on a Resource ability and
unknown values fail admission. Printed wild icons use `G` as elsewhere in this DSL.
The event restriction includes a cost within the event's own ability; a cost paid
for a chosen ally uses that ally's context instead. The distinction follows
`ruling:5b44b2adcc60d4b7`. Hero-form requirements remain explicit trigger fields.
The Preparation interpretation applies the same matching-card semantics inferred
from the Finesse and event-cost rulings to 08007's "for a Preparation card".
The Finesse clarification is scoped pre-1.5, while the October 2024 event-cost
ruling is scoped 1.6 and reiterates the distinction between the actual card's
cost and an enclosing action. Current RR 1.8 `rr:resource-ability.1.1` requires
the specific cost type without limiting it to card play; neither cited ruling
is a Gauntlet-specific clarification. The restriction never supplies the
card context of an enclosing action to an unrelated nested ability payment.

Discard receipts are read with a measure (below): `"total": "printedResources"` and `"count": "printedResources"` read printed resource icons, including wild as its own type, without payment multipliers. `"total": "boostIcons"` counts numeric boost icons and excludes boost stars. Empty receipts yield zero. `"total": "cost"` sums the printed resource costs of the physical cards discarded in this resolution, with undefined X equal to zero. `"count": "type"` counts distinct printed card types in that same receipt. Random hand discards retain the same physical receipt as top-deck discards.
Arrow costs support `spend: {"count": N}` for a positive number of resources without a required type (the book's `spendAny` macro writes it), and `moveCard: {"card": "this", "to": "ownerHand"}` for returning the source from play to its owner; a `moveCard` cost may name no other card or destination. Event payment combines generic arrow costs with its printed price without charging twice. Returning a source discards attachments and ends its continuous effects before the post-arrow effect.
### Environment trait copying

`{"gainEnvironmentTraits":"this"}` is an unconditional, cost-free Constant
root. Its source gains the current effective traits of every environment in
play. Other grants and losses on those environments participate in the same
constant-effect fixed point. Leaving play ends that environment's contribution;
independent trait grants remain. This operation does not copy abilities.
Encounter discard searches distinguish `then: reveal`, `putIntoPlayFirstPlayer`,
`putIntoPlay` (the printed encounter destination without When Revealed),
`putIntoPlayEngaged` (engaged with the required `player`, without When Revealed),
and `attachToThis` (the resolving source overrides the attachment's printed host).
Their `kind` also accepts `attachment` and `environment`.

Card ranking accepts `remainingHealth`, including current HP modifiers and damage,
and preserves all ties for the printed chooser. These spellings are authored DSL choices; the printed card
and Rules Reference determine which criteria an ability must use.
Deck arrow costs use `discardTop: { from: "yourDeck" | "encounterDeck", count: N }` or `dealEncounterCard: "you"`. The complete cost is admitted before payment, movement uses ordinary deck-reset rules, and physical discard receipts are available to the post-arrow numeric expressions. Resource-payment discards are excluded from those receipts.

`discardUntil` can explicitly name `player: firstPlayer` for a reveal whose
recipient differs from the resolving player.

**`attach`: cards are attached.** One effect, `{"attach": {"cards": <selection>, "to": <one card in play>}}`,
with `to` optional (rr:attach-to).

```json
{ "attach": { "cards": "this", "to": "trigger.actor" } }
{ "attach": { "cards": "this" } }
```

- With `to`, the ability names the host. rr:attach-to.3.1: "If an ability
  attaches a card to a specific game element, ignore the attached card's
  'attach to' instruction, if any." The card's own phrase is not read.
- Without `to`, each card is attached to the one card its own row's `attachTo`
  allows, for the resolving player; an encounter card's ability with no
  resolving player resolves it for the first player (rr:first-player.2). This
  is the operation rr:permanent.5 names: "resolve that attachment's 'attach to'
  text". Omitting `to` where the ability repeats the card's own phrase (a Boost
  "Attach to Red Skull" on a card that prints "Attach to Red Skull") and writing
  it where the ability names a host the phrase does not is an authoring rule,
  and ours.
- A card in play moves to its new host without leaving play. A card out of
  play enters play attached through the ordinary entry procedure (ownership,
  starting counters, the keywords it prints) and is not revealed
  (rr:when-revealed-abilities.2).
- rr:attach-to.3: a card that cannot be attached "remains in its prior state or
  game area". A card is passed by when the host is not in play, when it is the
  host or already on it, when it is not an attachment, when its own phrase
  allows no card, or when it cannot be unattached. How completely the effect
  resolved is not reported, so it does not stand before `then` or `otherwise`.
- It does not stand before the arrow: no printed cost attaches a card. Ours.
- Refused when the book loads: `to` that reads an area outside play
  (rr:attach-to.1); and `attach` of `this` with no `to` on a row with no
  `attachTo`. `attachTo` is not an effect.
- Raises when it resolves: a selected card that is an upgrade (rr:upgrade.3
  lets an upgrade be attached; the engine has no path that attaches one by an
  effect); with no `to`, a card whose row has no `attachTo`, or whose phrase
  allows several cards (rr:first-player.1 gives the first player that choice,
  which only a reveal asks).
- A projected board follows the source where it attaches itself; other cards
  an `attach` moves are not projected.

The `alliesAndSupportsYouControl` macro selects the allies and supports the
resolving player controls (rr:you-your.10), excluding other players' cards,
upgrades and identities; `upgradesAndSupportsYouControl` is its parallel. Both
are `select` filters, and their names are an engine choice.

`floorDiv` takes a numeric `value` and a positive integer `divisor`, returning
mathematical floor division. Stall Tactics uses complete pairs of delay counters.
`discardResourceIcons: <number expression>` asks the resolving player to discard
a minimal hand-card group containing that many printed icons, or all available
eligible icons when fewer exist. Zero skips the choice. The object form
`{ "count": <number expression>, "resource": ["mental", "physical"] }` restricts eligible icons
to mental or physical. Omitted `resource` permits any type. This effect does not generate
resources or permit resource abilities. Wild remains its own printed type
(`rr:wild-resource.3`) and does not satisfy a mental or physical restriction.
The `cardsYouControl` macro selects the in-play cards the resolving player controls,
in object order; `discardable` filters
identity/main-scheme and permanent restrictions.

`preventAttackDamage: "attack"` prevents all damage taken from the current enemy
attack, including assigned indirect shares. It preserves damage dealt, Tough's
priority, boost effects and attack completion. The state belongs to that attack,
survives source departure and defender changes, and does not apply to later attacks.
A measure whose `total` is `cost` totals the printed costs of a selected set, allowing one threat
placement after a group of captive choices. `releaseBeneath: {removeHost: true}`
returns stored cards to their physical owners' hands before host departure can
discard them, and removes the host. Omit `removeHost` or use false when ordinary
defeat should discard the host. `{"select": {"kind": "attachment", "attachedTo": "this"}}`
selects encounter attachment cards only; upgrades and status cards are different types
(ruling:81bce25b60d865d5).
`releaseBeneath` optionally takes `rescue: "true"` for CAPTIVE allies: the player credited with the triggering defeat becomes their physical owner, the campaign records that rescue when present, and they enter that player's hand before host removal. Ordinary release preserves each card's existing owner.

The player relation `defeater` reads the triggering defeat's credited seat, including when a scenario-owned When Defeated ability has no resolving player. It refuses an uncredited defeat rather than choosing the first player.

The player relation `activatedOrEngagedPlayer` reads the seat the source is
activating against while it is the activating enemy, and its engaged player
otherwise. Ruling 13454feafb65378b reads Kang (Master of Time)'s "your play
area" this way. Its spelling is an engine choice.

### Trait-qualified Avengers costs

A chosen exhaust cost's `select` may name a `trait`, matched against the selected ready
character's current traits as well as its declared control relation. Both the
offer and payment validation use the same restriction. Its `from` names one of
three groups and the cost keeps which: the resolving player's characters
(`select` of `hero`, `alterEgo` and `ally` with `"controller": "you"`), their
allies (`"kind": "ally"` with `"controller": "you"`), or the upgrades they control on their hero
(`{"select": {"kind": "upgrade", "attachedTo": {"inForm": {"player": "you", "form": "hero"}}, "controller": "you"}}`).
Any other selection is refused at load. That closed set is ours.
A `select` with `"except": "exhausted"` leaves out the cards this ability
exhausted, so an effect saying “another” cannot ready the character that paid
its cost. The receipt is retained across later target choices and
continuations.

`reduceNextCardCost` retains its existing selected-player form. The form
`{ "player": "any", "kind": "ally", "trait": "AVENGER", "amount": 1 }`
creates one reduction usable by the next matching played card across all players
until the end of the phase. Nonmatching cards and price queries do not consume
it. Kind and trait restrictions are typed effect data; they are not inferred
from card names.

Whether a card discarded by the current resolution has a trait is `{"atLeast": {"value": {"measure": {"of": "discarded", "total": "traits", "trait": T}}, "count": 1}}`. It reads the discard receipt, including cards that have subsequently moved, rather than searching the current discard pile. The same form with `"total": "printedResources", "resource": R` tests whether a discarded card prints resource R.

The `cardSet` condition tests one selected card's printed set.
`useAttackForThwart: "trigger"` is an interrupt instruction attached to the exact
initiated thwart. It substitutes the acting character's ATK for THW and uses ATK
consequential icons for an ally. It does not grant permission to initiate a
basic thwart with a dash THW, alter fixed card-effect amounts, or change a later
thwart. A card ability's THW expressions are substituted only while that power
body resolves; unrelated interrupts retain their ordinary stat reads.

`eachPlayer` may specify `player: "defeater"` for a body explicitly assigned
by printed text to the player credited with defeating the triggering card.
This schedules only that player's resumable frame, without an ordering choice;
`you`, searches, and choices within the body use that player. Missing defeat
credit raises instead of selecting a default seat. An eliminated recipient is
not scheduled. Omitting `player` retains the all-player frame behavior.

`preventPlayerAttackDamage: "trigger.target"` prevents all damage the player
attack initiated by the triggering occurrence would deal to the attacked enemy
the trigger matched. An attack that declares several recipients offers an
attack-initiated ability keyed to the attacked enemy once per recipient
(`rr:attack-player-ability-type.5`), so that enemy may be any of them. The damage dealt to that incarnation is fixed at zero at
`rr:damage.step.1`, so its Tough status card is kept (ruling a806907d1743e0d1);
damage the same attack deals to other enemies is unaffected (ruling
310af249be272877). The prevention survives its source leaving play and ends with
the attack. The spelling is an engine choice.

Every recipient of an attack's `dealDamage` is an attacked enemy (ruling 310af249be272877).
A recipient the attacking character cannot attack, such as a Kang for the holder
of Fear of Kang, is not dealt the damage (`rr:cannot`). A recipient the attack
reaches only after its initiation window -- an enemy a later sentence
chooses -- is announced by its own attack-initiated occurrence
(`LateAttackRecipient`) before its damage, so "when [enemy] is attacked"
interrupts answer it (`rr:interrupt.3`) and share the attack's per-attack
maximums. Simultaneous placement has no such announcement; a splash recipient
whose attachment answers its host being attacked raises, and no authored card
reaches that shape.

`reflectAttackDamage: "attack"` installs a replacement on the player attack whose initiation (or later-recipient announcement) triggered it, for this attachment's host, whichever recipient that host is. Every damage instance against that target during the attack is prevented and dealt to the attacking player's identity instead. The replacement survives the attachment leaving play and ends with the owning attack.
The card interpreter supplies `UsesThwartStat` on each scheduled power from its
compiled numeric dependencies and resolved actor bindings. Stat substitution
is offered only when that exact power reads its acting character's THW; a
fixed-number effect or a reference to another character's THW offers no choice.

`putIntoPlay: {"card", "player"?, "where"?}` puts one card into play where the
rules put its type, for one player (`rr:play-put-into-play`). The row names no
place: the found card's type decides it.

| Type | Enters |
|---|---|
| minion | engaged with the player (`rr:minion`); a minion already in play changes whom it engages (`rr:engage.2`) |
| ally | the player's play area, under their control |
| attachment | on the host its row's `attachTo` gives for the player (`rr:attach-to`) |
| side scheme, environment | the villain's play area (`rr:villain-s-play-area.1`); in separate game areas, the player's |
| obligation | the player's play area (`rr:reveal.4`) |
| villain | only with `where: "yourGameArea"` |
| support | a player's supports area (`rr:support.1`); see below for which player |
| upgrade | attached to a card: the one its row's `attachTo` gives, else its controller's identity (`rr:upgrade.2`) |
| event, resource, treachery | nowhere: these types are never in play, and that the effect then does nothing is ours |
| any other type | raises `RulesNotImplementedException`: no row puts one into play |

A support or an upgrade enters "in a play area or state that matches the rules
of playing the card" (`rr:play-put-into-play.5`). With no `attachTo` on its row
and no `player` written it enters under its owner's control
(`rr:ownership-and-control.2`); a written `player` is the controller the effect
states. With an `attachTo`, each card it gives is a place: the identity of a
player for a "Play under any player's control" card, or the host of an "attach
to" upgrade, whose controller controls the upgrade
(`rr:ownership-and-control.2.1`). "Max 1 per player" and "Max 1 per [element]"
still hold (`rr:max-maximum.3`, `.4`), as does uniqueness
(`rr:unique-icon.4.1`), and a "form only" card is read against the form of the
player putting it into play (`rr:play-put-into-play.1`). With no place left the
card stays where it is; with one it enters there; with several the player
putting it into play is asked (`ChooseEntryPlacement`). The card is not played
(`rr:play-put-into-play.3`): its enters-play window opens and its played one
does not. `ruling:bd57adbe1f58a44a` is followed here and
`ruling:511f6990df80c9ef`, which disagrees, is not; the owner chose.

`player` is any player relation (`"firstPlayer"` for "engaged with the first
player"). Omitted, it is the resolving player (`rr:engage`: a minion engages the
player who put it into play "unless otherwise specified"). A scenario card's own
ability, such as a main scheme's Setup, has no resolving player, and there the
card enters for the first player (`rr:first-player.2`); that fallback is ours to
state as data, and an explicit `"you"` there raises. `where` takes one value,
`"yourGameArea"`, the one place an ability states instead of the type's
(`rr:play-put-into-play.5`: "Unless otherwise stated by the 'put into play'
effect"); it takes no `player`. Every other `where` is refused at load.

For an ally, admission
uses engine-owned ally entry legality (including uniqueness and form-only
restrictions) for that player. Resolution ignores resource costs, uses the ordinary ally-limit
and enters-play lifecycle, and resumes the containing ability after that work.
A `chosen` ally retains its new entry provenance for a later instruction; if it
leaves during entry responses, that instruction cannot affect a returned copy.

`WhenPlayerTurnEnds` is the active player's end-of-turn occurrence, before advancing to the next player. Its player binding identifies that player. `inPlayerArea` accepts `identity` for the identity occupying the selected player's play area and `obligations` for the obligations in it (rr:obligation.5 places a revealed obligation there); encounter constants can select `engagedPlayer` without assuming player ownership.
A `thwart` aimed at a selection whose one instruction is `removeThreat` with `total` allocates a total threat removal through the engine repeated-target contract, caps each scheme at its removable threat, applies event modifiers to the total once, and schedules one thwart with one removal instance per assigned scheme. Its ordered assignments remain in the existing power continuation for deterministic replay.


`firstAvailable` selects the first nonempty option in an ordered list of two to eight public title, villain, or main-scheme selectors. It preserves every candidate from that option and never consults later options when the preferred one exists. It does not stand under the row field `attachTo`, whose value is itself an ordered list.
`activationIs: "attack"` or `"scheme"` tests the currently resolving enemy activation; boost effects can restrict a grant to that activation kind. `rr:activation` names the two types ("an attack activation and a scheme activation"), and the condition is false for both while no enemy is activating.

`activatingEnemy` is the enemy whose attack or scheme is resolving
(`rr:activation`: "Whenever an enemy attacks or schemes, it is considered to
have activated"). One reading serves a villain and a minion, attacking and
scheming. A boost card whose activation has ended while its ability still
resolves names the enemy it was given to (`rr:boost-boost-icon.6`). With
neither, the word raises `RulesNotImplementedException`; it never picks an
enemy. `giveAdditionalBoost` takes its enemy in the `enemy` slot, which holds
any one-card selection (`rr:enemy`: "An enemy is a minion or villain"). With
no `during` the enemy is dealt the card whenever the effect resolves; outside its
own activation the card waits facedown on it (`rr:boost-boost-icon.6`).
`"during": "activation"` is the printed "for this activation": the card is given
only if that enemy is the one activating, and otherwise nobody is given one
(ruling `fba0af85176f8559`: "since the villain is not activating, do not give it
a boost card"). `during` takes only `activation` here. All three words are held
by `ActivationWordTests`.

```json
{ "giveAdditionalBoost": { "enemy": "theVillain", "during": "activation" } }
```

`result: "schemesCleared"` is the number of schemes whose last threat was
actually removed by the most recent removal instruction. It records committed
removal against the threat held before that instruction, so a defeated side
scheme's departure cannot erase the result. A removal that takes nothing records
zero; later conditional text cannot inherit an earlier removal's success.
Red Skull interpretations use `withoutTrait: { cards: <selector>, trait: "ELITE" }`
to exclude a live trait before presenting choices. `preventDamageWhile` accepts
`card: { titled: "Red Skull" }` to protect that in-play character while the
constant source remains in play. `putIntoPlay` with
`player: "firstPlayer"` is explicit first-player engagement.
`chooseDiscardToShuffle` defaults to at least one card and distinct titles;
`min: 0, differentTitles: "false"` represents an optional selection permitting
multiple physical cards with the same title. `resource: "mental"` (or `"physical"`,
`"energy"`, `"wild"`) restricts the selection to cards whose printed icons include that
resource; outside payment a wild icon is only a wild resource (`rr:wild-resource.3`).
`{ "exhaustAnyNumber": { "from": <selector> } }` asks the resolving player to
choose any number, including none, of the selected ready in-play cards and
exhausts them. Each card it exhausts joins the `exhausted` receipt;
with no ready candidate it asks nothing. The spelling is an engine choice.
`{"select": {"kind": "attachment", "attachedTo": "theVillain"}}` selects only encounter attachments attached to the villain a card's text means, excluding its status cards and player upgrades.
The `supportsYouControl` macro selects the resolving player's controlled supports in play.
`forEach` takes a numeric `count` and an `effect` body, repeating that body for the resolved count. It supports printed counted instructions such as one additional boost card per side scheme.

### Measures

`{"measure": {"of": <cards>, "total": <statistic>}}` is the number a card
ability defines from cards (`rr:non-numerical-variable`): one statistic, read
of each card and added up. `of` names the cards: a selection, or one of the
two receipt words for the cards an earlier part of the same ability acted on
"this way". `"count": <statistic>` is the number of different values instead;
`"mostCommon": <statistic>` is the size of the largest group of cards that
share one value; and with none of the three the measure is the number of
cards.

```json
{ "dealDamage": { "cards": "trigger.actor", "amount": { "measure": { "of": "you", "total": "attack" } } } }
{ "atLeast": { "value": { "measure": { "of": "this", "total": "threat" } }, "count": 10 } }
{ "measure": { "of": { "select": { "in": "beneath", "attachedTo": "this" } }, "total": "cost" } }
{ "measure": { "of": "you", "total": "health", "printed": "true" } }
{ "add": [1, { "measure": { "of": "discarded", "total": "boostIcons" } }] }
```

The statistics are one closed set:

| Statistic | Reads | Readings | Rule |
|---|---|---|---|
| `cost` | the printed resource cost, an undefined X being zero | total | rr:cost |
| `printedResources` | every printed resource icon, wild included and its own value, without generator multipliers; `"resource": R` keeps only icons of R | total, count | rr:resource |
| `boostIcons` | the boost icons counted this resolution | total | rr:boost-boost-icon |
| `star` | one when the card prints a star in its boost area | total | rr:star-icon |
| `type` | the printed card type | count, mostCommon | rr:card-types |
| `traits` | the card's traits; `"trait": T` keeps only T | total, count, mostCommon | rr:traits |
| `threat` | the threat on the card | total | rr:threat |
| `damage` | the damage on the card | total | rr:sustained-damage |
| `remainingHealth` | maximum hit points less damage, not below zero | total | rr:remaining-hit-points |
| a characteristic: `attack`, `thwart`, `scheme`, `defense`, `recover`, `health`, `hand_size`, `printed_stage` and the other fields a card prints a value for | the base value and every active modifier; with `"printed": "true"` the base value alone | total | rr:modifiers; rr:base-value |
| `basicPower` | the power matching the basic power in use | total | rr:basic-power |

A characteristic is not a DSL word. The lowering asks the engine's catalog
which fields a card prints a value for, and reads any of them.
rr:base-value: a base value is "a defined value before modifiers are applied.
In most cases, it is also the printed value", and a temporary profile's value
is read the same way (ruling `b1a5d2cf62e3592f`). A per-player value is
applied before any modifier, a dash and an X read zero (rr:dash-value.3,
rr:non-numerical-variable), and a printed value the card data does not give as
a number raises ("Ranked selection pools"). The names of the statistics, the
two readings and the `printed` slot are ours.

**Which cards are read.** A reference that stands for one card (a binding, a
name, `titled`, `theVillain`, `theMainScheme`) is one card or none, and raises
where it finds several. Every other selection names a set, and the measure
reads every card of it. No card is 0. A measure reads what `count` may read:
cards in play, and outside play the areas "Cards outside play" lists.

**Refused at load:**

- `total` of `type`; `count` of a statistic with no values to tell apart;
  `mostCommon` of anything but `type` and `traits` (one card may print two
  equal resource icons, so "cards" and "icons" would differ, and no printed
  text says which a largest group counts); two readings in one measure.
- `printed` beside anything but a characteristic a card prints a value for:
  `cost` and the other printed facts are printed already, and a token has no
  printed value. `"printed": "false"` is not written. One spelling each.
- `resource` except with `printedResources`; `trait` except with `traits`.
- A name that is no statistic, such as a prohibition flag.
- A deck under `of` (rr:search), and `topOf` or `atRandom` there: only the
  action that takes such a card reads it.
- `threat`, `damage`, `remainingHealth`, `basicPower` or a current
  characteristic over a `select` with `in`: a card outside play holds no token
  and takes no modifier (rr:in-play-and-out-of-play.4).
- A total, over a `minBy` or `maxBy`, of the statistic it ranks by. Every tie
  is kept, so the total adds the tied cards and is not "the highest"; the
  extreme value as a number has no spelling until a printed card needs one.

**The most common value.** Ruling `650f96ee0ca7dda4`: "three events in her
hand, which is the most common card type in her hand, so Stryfe has 3 ATK".
So `{"measure": {"of": {"select": {"in": "yourHand"}}, "mostCommon": "type"}}`
is the number of cards in the largest group, not the number of types. A card
is counted once in each group it belongs to; two values tied for the most
give the same number; no card is 0. Counting the largest group is ours.

**In a lasting grant** a measure over a receipt of recorded cards and a
measure of `basicPower` are read once, when the grant is made. Any other
measure of the board there raises `RulesNotImplementedException`: reading it
once would be a guess. A constant ability reads its measure against the
current board each time it is asked.

**Over a receipt.** The receipts are:

- `"discarded"`: the physical cards this ability discarded, as costs or effects,
  in resolution order. Event resource payments are not part of it.
- `"exhausted"`: the physical cards this ability exhausted, each once: those
  committed by a `chooseCard` cost that exhausts, and those an `exhaust` or
  `exhaustAnyNumber` effect turned from ready to exhausted. It does not count
  resource generators, automatic source exhaustion, or cards that were already
  exhausted. Its cards are read in object-id order.

A receipt is a list that only grows while its ability resolves, and it survives
later card movement and resolution continuations. A choice is different: the
next one replaces `chosen`. That difference is ours. The result bag holds no
count of either receipt; `measure` is the one way to read how many cards were
discarded or exhausted this way. The number of a receipt's cards and a printed
fact of them (`cost`, `printedResources`, `boostIcons`, `star`, `type`,
`traits`) read every card the receipt recorded, moved or not. A token and a
characteristic read the receipt cards that are still the copies acted on, by
the rule below. That split is ours.

**A receipt in a card position.** The same two words are kernel reserved card
names: `"discarded"` and `"exhausted"` stand wherever a selection does, as in
`{"ready": "exhausted"}`, and name the cards of the receipt that are still the
cards the ability acted on. The rule is the one a choice's name follows
(`rr:leaves-play.1`: a card that leaves play and returns is "a new copy of the
card"):

- A discarded card was recorded outside play. It is followed between areas
  outside play and names nothing once it enters play.
- An exhausted card was recorded in play. It names nothing once it is out of
  play or is a later copy.

A measure still counts such a card: how many cards were exhausted this way does
not change when one of them leaves. A slot that takes one card reads the
receipt's only card and raises when it holds several, as it does for `select`
("Where an effect acts on one card"). A card of a receipt is described as "the
cards discarded this way". Applying the rule to receipts, and the two reserved
words, are ours.

The receipt, field and reading spellings are engine choices. Admission projects each
legal exhaustion subset, so any field composes with that receipt. An amount that
counts a receipt an earlier step of the ability adds to is admitted as possibly
positive, since the board at admission holds none of those cards yet. A multi-card
hand discard is projected by count alone, so a field read over it raises
`RulesNotImplementedException` at admission rather than guessing which cards
would be discarded. A measure is described from its parts, in one place for
every instruction that takes an amount: "for each card exhausted this way",
"the printed resources on the cards discarded this way", "the number of
different card types among the cards discarded this way".

### Chosen-cost ranges

A choice made while paying is `chooseCard` before the arrow
(`rr:choose-game-element`):

```json
{ "chooseCard": { "from": <select>, "count": <how many>, "effect": <one paid part on "chosen"> } }
```

`count` is a positive integer for exactly that many (one when absent),
`{"upTo": N}` for up to N (`rr:choose-game-element.3`: "to a maximum of the
specified number") or `"anyNumber"` (`rr:choose-game-element.4`). `rr:cost.9`:
such a cost "requires a minimum of one such game element", so the last two ask
for at least one. `effect` is `{"exhaust": "chosen"}` or `{"discard": "chosen"}`,
paid once with each chosen card; without it the cost only chooses
(`rr:cost.7.1`) and the one card is `chosen` for the effect after the arrow. A
cost choice takes no `as` and no `chooser`, and the effect reads several chosen
cards through the `exhausted` and `discarded` receipts.

A payment asks one question of one closed group, so `from` is one of these
selects and any other is refused when the book loads. The set is ours.

| Paid part | `from` |
|---|---|
| `exhaust` | `{"kind": ["hero", "alterEgo", "ally"], "controller": "you"}`, `{"kind": "ally", "controller": "you"}`, or `{"kind": "upgrade", "attachedTo": {"inForm": {"player": "you", "form": "hero"}}, "controller": "you"}`, each with an optional `trait` |
| `discard` | `{"in": "yourHand"}`, with at most one `resource` or one `class` |
| none | `{"kind": ["mainScheme", "sideScheme"]}`, or `{"in": "yourDiscardPile", "trait": T}` |

`rr:cost.7`: "that player must pay costs with cards and/or game elements they
control", so every exhaust group is the payer's own. `rr:cost.7.1` lets a cost
that says "choose" choose a card the payer does not control, but ruling
`0335dff47c3c01b5`: "if the cost required the chosen target to exhaust as well,
the player would have to control that target". `rr:cost.8`: a card outside play
comes from the payer's own areas. The hand choice leaves out the source card.
Two choices in one cost raise `RulesNotImplementedException`: one payment
decision carries one list of chosen cards.

The `resource` criterion of `select` keeps cards that print a resource of that
type (`rr:resource.1`). A wild icon is not another type there
(`rr:wild-resource.3`; ruling `437680ffd6d92fb8`), so `"resource": "wild"` alone
keeps a card that prints only a wild icon.

Action admission checks legal physical cost selections without exhausting cards; a provided
selection is validated against the exact ready candidates and selection range.
A zero-card payment that produces no effect cannot initiate Strength in Numbers.

`eachPlayer` accepts `order: "playerOrder"` when printed text explicitly
requires first-player-then-clockwise resolution (`rr:in-player-order`). Without
that field, the first player chooses the ordering (`rr:each-player.1`). Both
forms use the same continuation frames and skip eliminated players.

`attackDamagedYou: "you"` checks whether the completed enemy attack caused the attacked identity to take damage, including overkill, independently of damage to an ally defender.

#### A power aimed at a selection

A power's `target` is one card, written as a binding, or a selection. A
selection gives the power several targets, and `"as": <name>` on the `attack` or
`thwart` names them for the power's own `effect`, where `{"bound": <name>}`
reads them (`rr:target`: a chosen element "becomes the target of that function
or ability for the duration of that function's or ability's resolution"). A
power aimed at a selection must give the name; its effect may not read `chosen`,
which names one card. A power aimed at one card reads it as `chosen` and takes
no name; where a choice inside its effect must tell the two apart, the choice
that picked the power's target gives the name.

| `target` | With | Targets | Authority |
|---|---|---|---|
| a binding | nothing | that card | `rr:attack-player-ability-type.2`, `rr:thwart.2` |
| a selection, on `attack` | `count` | up to that many distinct legal enemies, chosen together | `rr:choose-game-element.3`, `.3.1` |
| a selection, on `thwart` | nothing | every scheme selected that the thwart can be made against | `rr:target.4` |
| a selection | the effect's one instruction states `total` | the cards the player gives a share of the total | engine choice |

```json
{ "attack": { "target": { "use": { "enemies": {} } }, "count": { "measure": { "of": "discarded" } }, "as": "struck",
    "effect": { "dealDamage": { "cards": { "bound": "struck" }, "amount": 4 } } } }
{ "attack": { "target": { "use": { "enemies": {} } }, "as": "stung",
    "effect": { "dealDamage": { "cards": { "bound": "stung" }, "total": 4 } } } }
{ "thwart": { "target": { "use": { "schemes": {} } }, "as": "swept",
    "effect": { "removeThreat": { "scheme": { "bound": "swept" }, "amount": 1 } } } }
{ "thwart": { "target": { "use": { "schemes": {} } }, "as": "eased",
    "effect": { "removeThreat": { "scheme": { "bound": "eased" }, "total": 3 } } } }
```

- **The name is a set.** It holds each target once, in the order chosen, and
  `bound` reads all of them, as `discarded` and `exhausted` read a receipt. A
  name read where one card is needed (a power's own `target`) is refused when
  the book loads when it can hold several.
- **Scope and lifetime.** The name is read only in the power's own `effect`,
  is bound when the power begins to resolve against its targets, and ends with
  the power. When an ability is offered, before the power is aimed, the name
  names no cards.
- **Identity.** As any name: a target that has left play, or is a later copy,
  is no longer named (`rr:leaves-play.1`); a villain's next stage is followed
  (`rr:villain-defeat.3.1`).
- **Counted attack.** `count` is a constant or a receipt's card count
  (`measure` without `total` or `count`); the effect is one `dealDamage` of a
  constant `amount` over the name. Under `rr:choose-game-element.3` the
  selection takes the lesser of the count and the legal targets available.
- **Divided.** `total` on the instruction, in place of `amount`, is a positive
  constant. The player divides it among legal targets, naming a target once per
  point; each target given a share is dealt, or has removed, that many points in
  one simultaneous placement, and is attacked or thwarted. The power holds the
  allocation and no row reads a share. An instance modifier applies once to
  each recipient, not once to each point (ruling 8c6b0c94a40eb7a4: simultaneous
  damage is "one instance"). No rule names dividing outside
  `rr:indirect-damage`, so the form is an engine choice.
- **A thwart of each scheme** takes any effect; an attack aimed at a selection
  takes one damage instruction over its name, and a selection with neither
  `count` nor `total` is refused on an attack until a printed card needs it.
- **A thwart of several schemes cannot say what it ignores.** Each scheme is
  judged by the selection, which reads no ignored set.

Retaliation remains the containing attack's aftermath. A second instruction
over a set in one attack is not implemented and raises.

Counted targets retain incarnation bindings and public attack facts through
interrupts. Damage resolves only against the original copies still in play;
departed recipients retain their attacked facts with zero damage taken. A new copy
receives neither the old attack's damage nor its retaliation obligation. Damage
results are correlated by physical recipient, so a missing earlier target cannot
shift another target's result. The next stage of the same villain retains the
shared retaliation behavior. After-attack forced-keyword ordering still blocks
Captain America admission. The counted form does not admit arbitrary compound
bodies.


`preventThwarting` is a constant card selection prohibition scoped to threat removed
by basic or labeled thwarting. Non-thwart threat removal remains legal. Projection
supports unconditional `this`/`attachedTo` prohibitions, departed sources, and area
projection attachment-host changes; unsupported projected predicates refuse.
`{"select": {"kind": "villain", "correspondingTo": "attachedTo"}}` selects the
living villain that corresponds to the side scheme the source is attached to,
independently of the active counter. It requires a scenario that pairs villains
with side schemes and never falls back to the active villain.


`removeStatuses: { cards, statuses }` removes every physical status card of the
listed kinds from selected in-play characters. `statuses` is a nonempty distinct
list using `stunned`, `confused`, or `tough`. Completion is Full when at least one
status card was actually removed and None when none was removed; dependent
`otherwise` observes the committed removals. Invalid character targets are omitted,
and unrelated status kinds remain. Unsupported projected compositions raise before
execution rather than infer future status membership.


A hand choice whose select says `"class": "Hero"` asks for a hand card printing that
classification, as `resource` does for a resource; `Hero` is the
hero-specific class (rr:identity-specific-card). Offers, selection requests,
validation and event availability all use the filtered hand. Its spelling is an
engine choice.

A `discard` of `atRandom` cards has a valid target only while a selected player holds a card,
and one of `{"topOf": "yourDeck"}` only while your deck holds one.
An encounter option whose only effect is that discard is therefore not offered to
a player with an empty hand: the player must choose an option they can fully
resolve (ruling 304a4798e0b453b4, `rr:choose-option.1`).

A search's `notSame: {"copy": "revealed"}` leaves out every copy of a card the resolving
invocation has already revealed, across all its `eachPlayer` frames (rr:copy).
The invocation records each card its `reveal` instruction schedules. Lowering
admits the binding only in the effect of an ability that also reveals a card,
never in its `when` or cost; an evaluation that belongs to no ability
resolution raises `RulesNotImplementedException`.

`{"discard": {"atRandom": {"player": "you", "count": N}}}` is a positive fixed-count
arrow cost. Offer and
admission queries inspect only affordability; commitment samples physical cards
from the seeded game RNG without replacement. The resulting discard receipt can
supply a count to the effect, but admission that depends on the random cards'
printed facts explicitly raises. One random instruction may combine with fixed
exhaustion costs. Multiple random instructions, simultaneous resource spending or
other cost kinds, and event printed-payment composition explicitly raise before
payment. Descriptions state that the hand discard is random; no card-selection
prompt is offered for this cost.

### Ranked selection pools

`minBy` and `maxBy` rank every card in their explicit `of` selector and retain
all ties. `by` names any statistic of "Measures" that gives a card one number:
`cost`, `threat`, `damage`, `remainingHealth`, or a characteristic (`attack`,
`scheme`, `health` and the rest), which `"printed": "true"` reads as its base
value: "the highest printed hit points" is `"by": "health", "printed": "true"`.
Refused at load: a statistic that gives no one number (`printedResources`,
`type`, `traits`, `boostIcons`, `star`, `basicPower`), `printed` beside
anything but a characteristic, and a ranking by a characteristic whose
`select` writes a kind that has none. Ruling `e42804287abaeed1`: "Since
Alter-Egos do not have an ATK value, they are not valid targets", so the row
leaves that kind out. Which kinds have a characteristic is the engine field
catalog's answer, and asking it is ours. The refusal reads the kinds a
`select` writes; a selection that writes none is not refused, and a card
without the value reads 0 there (rr:dash-value.3). A
kind is not asked about a value read `on` its corresponding card. A live
ranking by `thwart` raises `RulesNotImplementedException`: a selection cannot
say whether the thwart is made with ATK. Threat reads the projected scheme state during
admission.

**One reader.** A ranking and a measure each read a statistic of a card
("Measures" lists them), and `AbilityStatisticReading` is the one place that
reads one: on the live board, on
a board projected through earlier steps and on a traced one. So a value means
the same wherever it is written, and each board answers from its own state: a
projected board ranks by SCH with the modifiers it holds, and a live query
asked at a projected payment step reads threat and damage from the tokens that
step leaves. A board that cannot answer a statistic raises
`RulesNotImplementedException`. So does a printed value the card data does not
give as a number: hit points printed as unbounded, and what remains of them,
and a stage printed as a
letter and a numeral (ruling c76378de0cc4c207: "A1 of Hela is her Stage 1"),
which the card data holds whole. A stage printed as a letter alone has no
stage number (the same ruling) and reads 0, as a dash and an undefined X do
(rr:dash-value.3, rr:non-numerical-variable). That one reader answers all of
them is ours. `on: "corresponding"` reads the value on the card a scenario pairs
with each ranked card (see `correspondingTo`) instead of on the card itself; a
ranked card with no corresponding card in play raises, and the cards are
yielded in the order the pairs were set up, which is ours. Ranking alone does not imply removal; a removal effect ranks an
explicit `discardable` pool when permanent cards must be excluded before the
comparison (rr:permanent.4.1).

`otherVillainSideSchemes` selects live schemes paired with living villains other
than the source attachment's physical host, in scenario group order. It excludes
unpaired schemes and follows projected stage membership and attachment hosts. A
missing topology or unpaired host raises; a departed source or defeated host has
no targets. A living selected villain must retain its live paired scheme. The
selector spelling is an authored DSL choice motivated by Wrecker's Command
(07007); it does not itself implement simultaneous threat placement.

`grant: { card: "attachedTo", keyword: "excessDamageAsThreat" }` represents a continuous excess-damage routing instruction. This engine modifier is not a printed game keyword. Admission requires a direct, unconditional, cost-free Constant unit grant to attachedTo; conditional, scoped, lasting and activated forms raise during lowering. Attack and direct damage retain unprevented excess against preplacement remaining health and the physical corresponding scheme; routed excess replaces overkill spill and schedules normal threat placement before attack-end responses.

`requireAttackedPlayerAllyDefender: "attack"` installs a forced-interrupt
requirement for the current enemy attack activation. It requires an ally
controlled by the originally attacked player when one can legally defend. Basic
defense still requires readiness; card-declared defense follows its own readiness rules. Its
persistent scope contains the activation id, attacking enemy and attacked identity;
other activations and other players cannot inherit it. This instruction differs
from the constant `requireAllyDefender: "engagedPlayer"` policy.

### Ordered threat-move endpoints

`moveThreat` accepts singular endpoint selectors and a `select` that keeps
only scheme kinds, such as the book's `sideSchemes` macro, optionally wrapped
in `minBy` or `maxBy` with `by: "threat"` (rr:move: threat moves between
schemes). Both pools
are evaluated independently before identical source/destination pairs are
excluded (`rr:move.1`). More than one legal ordered pair asks the first player
to choose; one pair resolves directly and no legal pair completes without moving.
A destination bound to `this` may also be the exact resolving source support in
its controller's play area. This bounded non-scheme destination receives only
actually removed `k_threat` tokens, after source defeat completes; it does not
open scheme-placement windows (`rr:move.7`). Physical ownership does not change
which controller can act. Other non-scheme destinations remain unsupported.
The receipt's `Placed` amount means tokens received, including support storage.

The engine chooses pair ordering by source and then destination object id.
The exact offered incarnations survive suspension; leaving and reentering
does not authorize a replacement endpoint. The existing move receipt owns the
subsequent removal, destination placement and response windows.

`amount: "all"` requests the selected source's threat when the move is scheduled;
a numeric expression retains ordinary requested-amount semantics. Result slots
still describe the completed move. These DSL spellings and the single pair prompt
are engine choices. No expansion card is admitted by this syntax.

`attack_hand_discard_cost` is an engine-selected derived modifier for additional
hand cards paid to initiate a basic attack. A constant `grant` to the attacking
character supplies the quantity. It does not add a registered digest field.
The basic-power offer checks the controller's hand and describes this cost.
The attack then asks for exactly that many physical hand cards before paying
them simultaneously with exhaustion. Stun cancels only after payment, including
when no enemy can be targeted. Permission to attack without exhausting does not
waive this separate cost. The suspended cost decision reconstructs through the
ordinary session decision replay; it does not introduce a separate save format.

`attack_resource_cost` is the engine-selected derived modifier for resources of
any type a hero spends as an additional cost to make a basic attack. The attack
asks for a resource payment priced from the controller's generators and pays it
simultaneously with exhaustion (`rr:cost.10`); responses to spent cards resolve
before the attack. One attack carrying both additional costs raises.

`basic_attack_divided` and `basic_thwart_divided` let the hero holding the
modifier divide a basic attack's or thwart's final amount among every legal
target, one share per point. The player declares one target, then allocates;
each enemy dealt at least 1 damage is attacked and each scheme given a share is
thwarted. Guard, crisis and each scheme's threat bound the candidates. Both
spellings are engine choices.

`inAttackChain: "attack"` is a strict typed condition on the current scheduled
work. It is true during an enemy attack and schemes causally initiated by that
attack, including suspended boost choices and deeper causal activations. A
standalone scheme is false even in hero form. The immutable historical attack
origin survives completion and departure; unrelated later work has no origin.
This spelling is an engine choice implementing ruling:8369361114d2929b's
interpretation of "this attack". Combine it with the player's form condition and
`delayUntil` `after` an activation; it neither moves the active counter nor schedules an attack.
Activations remain sequential under rr:activation.8.

`grantUntil` accepts `EndOfNextPlayerTurn` only for a unit
`form_change_prohibited` grant to `you`. It applies immediately and expires
at the end of that player's next turn, including when it starts during another
player's turn or the villain phase. It remains after the source leaves play.
The current turn is not the next turn. Other targets, amounts and fields are not
admitted for this duration.

A `grantUntil` amount of `{"count":{"inPlayerArea":{"area":...,"player":"you"}}}`
captures the resolving player's seat and counts that player's zone live, as
rr:lasting-effects.3 requires; other player relations raise. Live amounts are
admitted for `attack`, `scheme` and `boost_const`. A lasting `boost_const` grant
on a boost card adds icons counted at rr:attack-enemy-activation.step.3.c.

`grantCharactersWithTrait` registers a live lasting combat bonus:
`{"trait":"AVENGER","fields":["attack","thwart"],"amount":1,"until":"EndOfPhase"}`.
The affected set includes all in-play characters with the current effective
trait, across players, including later entrants. It is not a snapshot. Only
positive constant ATK/THW bonuses are admitted; other fields raise explicitly.
Trait reads filter trait-modifying effects before testing live affected sets,
so unrelated combat bonuses cannot recursively consult their own trait filter.


`WhenPlayerTurnBegins` is an observed occurrence before the active player's
ordinary actions, including the first turn and later rounds. A `player: "you"`
response belongs to the controller whose turn begins. Observation checks live
printed ability declarations; an unobserved empty occurrence is omitted.
`putIntoPlay` of an ally retains successful physical ally-entry
completion through ally-limit and entry-response windows for dependent `then`
text. Unavailable entry has no completion. A `chooseCard` conditional with no
reachable branch does not offer an unaffected candidate.

`discardHandOfKind: "event"` discards every event in the resolving player's hand
(rr:you-your.8) without a choice and records them in the `discarded` receipt, so
"if no events are discarded this way" reads `{"measure": {"of": "discarded"}}`. Only `event` is admitted.

A hand choice whose select says `"resource": "physical"` asks for a hand card
printing that resource. A wild icon does not qualify (rr:wild-resource.3;
ruling:437680ffd6d92fb8). The condition `heroBasicDefended: "you"` is true when
the resolver's identity made a basic defense against the completed attack. It
is false for a defense-labeled ability (rr:defend-defense.4.3), unlike
`heroDefended`. rr:defend-defense.7.2 times "after you use a basic power" for a
defense after the attack.

`discardHandCards: <number>` asks the resolving player to choose exactly the
computed number of distinct cards from their own hand, capped by available
cards. Zero completes without a selection prompt. The entire group is selected
in one engine-owned request; invalid or foreign selections leave state unchanged.
The physical discarded cards are retained in the ordinary discard receipt.
This operation suspends and is not admitted as a dependent-completion predecessor.


`grant`/`grantEach` may use the derived `thwart_prohibited` modifier. A positive
value prevents the selected character from performing basic or labeled thwarts,
including an attempt canceled by Confused. It does not prevent nonthwart threat
removal or another character's thwart. The field is an engine-selected constant
modifier name, not a registered card-state or digest field.

`grantEach` may give an identity the derived `hero_specific_play_prohibited`
modifier. A positive value prevents that identity's player from playing cards
with the printed `Hero` class: ordinary plays, action events and timing-window
events, rechecked when an offered play is answered (`rr:cannot`). Discarding such
a card is not playing it. `obligation_alter_ego_action_prohibited` granted to an
identity withholds every Alter-Ego Action on an obligation from that player, at
offer and at execution. Both are engine-selected constant modifier names, not
registered card-state or digest fields.

`grantEach` may give an identity the derived `kang_attack_prohibited` modifier.
A positive value prevents that character, and only that character, from
attacking an enemy whose title is "Kang (...)" (Fear of Kang; rulings
af0e9693cc645666 and 8da857fcc70a81a2). Basic attacks and card attacks both read it for the performing character
(`rr:you-your.12`, `.15`), so an ally's attack is unaffected. The name is an
engine choice, not a registered card-state or digest field.

`trigger.discardedEvent` binds the exact physical event named by a card-play
occurrence only while it remains in the playing owner's discard pile and that
owner is the resolving player. It binds nothing before discard or after removal
from the game. This engine-selected binding supports post-resolution recovery
without selecting a different copy of the same printed card.

`recruitDiscarded: {"trait":"GOBLIN"}` puts the first physical discarded minion
with that printed trait into play engaged with the resolving player. Receipt order
is discard order, including after the encounter deck resets; current discard-pile
membership is not the selection. The string form continues to require at most one
physical match for its named face. Putting the card into play does not reveal it.
The object spelling and printed-trait filter are engine choices.


`modifyPlayedEvent: { "quantity": "damage", "amount": 2 }` increases every
instance of damage from the physical event in `WhenEventPlayInitiated`.
`quantity: "threatRemoval"` instead increases actual removal, independently of
threat prevention. The quantity names and positive fixed amount syntax are engine
choices. The modifier is retired at event disposal, before recovery responses,
including canceled event plays. Controller, hero form and printed trait conditions
remain explicit authored trigger requirements. This mechanism alone does not admit
Embiggen!, Shrink, or Ms. Marvel's pack; printed removal caps and characteristic
nested/cancellation/prevention proofs remain separate delivery work.

### Moving cards

`{"moveCard": {"card": <selector>, "to": <destination>, "position": <position>}}`
moves the selected card to one area (`rr:move`); with `cards` in place of `card`
it moves each selected card. `card` is printed "it": the one card a selection
names, read the way other single-card instructions read it, so an ambiguous
selection after an earlier effect is refused before any cost is paid. It is the one word for a move
between areas; discarding and putting into play keep words of their own, because
the rules attach leave-play and enter-play consequences to them. The destinations
are:

| `to` | Area |
|---|---|
| `removedFromGame` | out of play for the rest of the game (`rr:removed-from-the-game`) |
| `yourHand` | the resolving player's hand; a Linked card changes owner |
| `ownerHand` | each moved card's owner's hand (`rr:ownership-and-control`) |
| `ownerDiscardPile` | each moved card's owner's discard pile, without discarding it |
| `yourDeck`, `ownerDeck`, `encounterDeck` | a deck, which needs a `position` |
| `{"beneath": <selector>}` | facedown beneath the one host card selected, out of play (`rr:in-play-and-out-of-play.10`) |
| `{"attachedTo": <selector>}` | facedown and attached to the one host card selected |

A move onto another card needs its host in play, and never places a card on
itself (`rr:move.2`); the host is found before any card is taken, so a hidden
card stays where it is when there is nowhere to put it. A card from play
leaves its in-play state as it goes. Both place facedown, because every printed
placement onto a card says so; a faceup one is refused until a card prints it,
which is our choice. Host departure discards the cards beneath it as for
`storeBeneath`.

A move into a deck names its `position`: `top`, `bottom` or `shuffled`
(`rr:deck.1`); any other destination refuses one. `top` and `bottom` keep the
other cards' order and consume no randomness; `shuffled` moves every selected
card and then shuffles each destination deck once (`rr:shuffle`), and an
eliminated owner's cards are removed from the game instead
(`rr:ownership-and-control.7.2`). Only `yourDeck` takes `top` or `bottom`; the
book refuses another deck at those positions when it loads, which is our choice.

A selection with no card moves nothing (`rr:move.2`). A card in an owner's area
needs an owning player, and a side scheme that may not leave play stays. A card
leaving play loses its attachments and ends its continuous effects; one removed
from the game also resets its in-play state. A move's completion for `then`
counts the cards it actually moved against the one card, or every card, it names. A hand conceals what enters it,
except that a card returned from play to its owner's hand keeps its public face. The spellings of the destinations and positions are ours, and so are
the event verbs of each destination.

### Deck tops and random cards

Two selectors name cards that nobody may see before an action takes them, so
only that action reads them. Any other place refuses them when the book is
lowered, and every check of an ability answers from public facts instead.

`{"topOf": <deck>}` is the top card of one deck (`rr:deck`). The deck is
`encounterDeck`, `yourDeck`,
`{"area": <id>}`, a deck the setup dataset declares ("Declared areas", below),
or `{"villainDeckOf": <single-card selection>}`, the encounter deck of one villain
in a scenario that gives each villain its own (`pack:mc03:additional-setup`).
Selecting it is not a search: it shows nobody the card.

`{"atRandom": {"player": <player or each>, "count": <number>}}` is that many
cards drawn at random from each named player's hand, in player order. No rule
defines a random draw, so its order is ours, and `docs/rng-contract.md` holds it:
one draw from the seeded stream per card, each from the hand that remains, when
the action resolves and never when an ability is checked.

`moveCard`, `discard` and `reveal` take these cards through one take, and then
each applies its own rules to the card: a move's destination steps, a discard's
(`rr:discard`), or the reveal procedure (`rr:reveal`). Taking a deck's card
applies that deck's empty-deck rule: an encounter or villain deck, or a declared
deck that has a discard pile, is reset as its card leaves (`rr:encounter-deck.1`,
`pack:mc10:side-scheme-deck`), and
your deck once the action has placed its card (`rr:player-deck.1`). Before
resolution a check knows only how many cards the source can yield and which
areas the take reads.

The book refuses, when it loads, a source an action's rules forbid:

| | `moveCard` | `discard` | `reveal` |
|---|---|---|---|
| `yourDeck` | any destination but the top of your deck (`rr:move.1`) | yes | no: a reveal is of an encounter card (`rr:reveal.step.4`) |
| `encounterDeck` | out of the game, into the encounter deck, or onto another card; never a player's hand, deck or discard pile (`rr:ownership-and-control`, `rr:player-deck`) | no | yes |
| `villainDeckOf` | as an encounter deck's top, except into the encounter deck, which is ours to refuse | no | yes |
| `atRandom` | any destination but a hand | yes | no, our reading: a hand holds no encounter card |

A discard does not take an encounter or villain deck's top, because such a deck
resets after a discarded card is in its pile (`rr:encounter-deck.2`); `discardTop`
discards from the encounter deck. A discard from a declared deck is refused as
our choice: `pack:mc10:experimental-weapons-deck` places a weapon in the
encounter discard pile only once it has entered play. A random hand card has no
other place in its own hand (`rr:move.1`), and moving one from another player's
hand into yours is refused as our choice.

```json
{ "reveal": { "topOf": "encounterDeck" } }
{ "reveal": { "topOf": { "villainDeckOf": "chosen" } } }
{ "moveCard": { "card": { "topOf": "yourDeck" }, "to": "yourHand" } }
{ "moveCard": { "card": { "topOf": { "area": "experimental_weapons_deck" } }, "to": "removedFromGame" } }
{ "discard": { "topOf": "yourDeck" } }
{ "discard": { "atRandom": { "player": "you", "count": 1 } } }
{ "moveCard": { "cards": { "atRandom": { "player": "you", "count": 1 } }, "to": "removedFromGame" } }
{ "moveCard": { "cards": { "atRandom": { "player": "each", "count": 1 } }, "to": { "attachedTo": "this" } } }
```

A discard of taken cards records the discarded cards, `discarded` and `resourceTypes`
for later sentences, as other discards do.

### Declared areas

`{"area": <id>}` names an out-of-play place that the setup dataset declares
(`docs/setup-dataset.md`, "Declared areas"; `docs/places.md`).
`rr:in-play-and-out-of-play.4`: "Card abilities only interact with, and can only
target, cards that are in play, unless the ability text specifically refers to an
out-of-play area or element." The id is the row's data, as a `title` is: the
lowering compares it with nothing, and it is no word of the vocabulary. It stands
where a place already stands, and the slot says what the place must be:

| Slot | Form | The place must be |
|---|---|---|
| `select`'s `in` (so also `count`, `measure`, `exists`, `chooseCard`) | `{"select": {"in": {"area": "<id>"}, "kind": "ally"}}` | open: a pile or a discard pile |
| `moveCard`'s `to`, with no `position` | `{"moveCard": {"card": X, "to": {"area": "<id>"}}}` | open |
| `moveCard`'s `to`, with `"position": "shuffled"` | `{"moveCard": {"cards": X, "to": {"area": "<id>"}, "position": "shuffled"}}` | a deck |
| `topOf`, under `reveal` or `moveCard` | `{"reveal": {"topOf": {"area": "<id>"}}}` | a deck |

A selection names one declared area alone; a list that mixes one with another
area is refused. A declared deck is hidden (`rr:deck.1`): no selection reads its
cards, a card enters it only `shuffled`, and only the action that takes its top
card reads that card. A deck with a discard pile is refilled from it around the
take, as its insert says. `discard` of a declared deck's top, `shuffle`, `search`
and `putIntoPlay` of its top are refused until a printed card needs one. A card
from a declared area goes to its owner's hand, deck or discard pile, which are
read from the card when it moves, and not to "your" hand or deck. Each of these
refusals is ours.

What entering one does is the engine's (`DeclaredAreaMoves`): a card from play
leaves play (`rr:leaves-play`), a card enters a deck facedown and an open place
faceup, and a double-sided card, an identity, a villain or a main scheme raises.

**Binding.** The lowering never reads the setup dataset. `AbilityLowering.Book(book)`
lowers a row on its own and records each id with no declaration; such a program
can be classed and digested, and cannot phrase or run an ability that names an
area. `AbilityLowering.Book(book, declarations)` is the entry a game's book comes
through (`DatasetGameFactory.Load`): an `AbilityAreaBinder`, outside
`src/Marvel.Cards/Dsl/`, answers each id with its declaration and refuses, at the
row's location, an id the dataset does not declare and a use that does not fit
the declared kind. The lowered-book digest is taken from the first entry, so it
is a function of the book alone. An `attachTo` and a trigger's role filter name
no declared area. The program records which ids each face names
(`AbilityProgram.AreasNamed`), and creating a game raises if a dealt face names
an area that game's scenario, encounter sets and identities do not bring
(`AbilityAreaDeal`).

Admission answers per kind of place, as for every area: each declared pile is
one `DeclaredPile` to the area query, so an answer may be wider than the change
and is never narrower. A card revealed from a declared deck resolves as any
revealed card does, so that reveal may change any area. A card taken from a
hidden deck into a declared pile is not followed there, as one taken into a
discard pile is not.

### Distinct resource arrow costs

Arrow costs also support `spend: {"count": N, "distinct": 1}` for one through four resources whose
paid declarations must all have different types. This is an engine spelling for
the printed constraint, not a list of alternative fixed-type actions. Each wild
icon declares its own type (`rr:wild-resource.1`, `.1.1`). Pricing retains the
constraint in `ResourceCost.DistinctTypes`; preparation snapshots the selected
allocation, validates it before any cost, and retains it while resource generators
suspend. Event printed costs combined with this arrow cost remain unsupported.

Ordinary single arrow prices keep an implicit resource component. Their durable
prompt has `Components: null`, with typed requirements such as `["Y"]` or the
generic requirement `[""]`. Combined event and simultaneous ordinary prices retain
that generic requirement on the corresponding explicit component. These are
engine choices preserving exact replay-v24 prompt identity; distinct-resource
prices carry an explicit component to retain their additional constraint.
Combined event pricing has exactly two components: its printed price and one
aggregate arrow price. A sequence of ordinary arrow resource costs contributes
its summed amount and concatenated typed requirements to that aggregate, matching
the committed event payment ledger and its paid-resource receipt.

`chooseCardsToHand` takes a `from` card selector and positive `maximum`. It offers
one physical-card group with zero through that maximum distinct ids; the entire
answer is validated before any card moves. Only out-of-play player-owned cards outside the resolving hand
are candidates. The selected cards enter the resolving player's hand faceup,
preserving physical ownership. `from: {"select": {"in": "beneath", "attachedTo": "this"}}` selects only the
source host's stored cards. The selector follows the captured source incarnation; it cannot retrieve from a
reentered new copy. An ongoing ability may finish after its source leaves play. Costs precede the
choice; accepting an empty group does not undo costs. This operation suspends and
resumes the ordinary ability continuation once. Its spelling and movement order
(the submitted physical-id order) are engine choices.

### Committed effect exhaustion

An `exhaust` effect adds each card it turns from ready to exhausted to the
`exhausted` receipt that `measure` reads, beside the cards a chosen exhaust
cost committed. A card that was already exhausted is not added, and later
readying does not remove one. That an effect and a cost share the receipt is
ours.

Live resolution can consume this receipt after the exhaustion commits, including
after nested choices. Area and labelled-power projections cannot produce it.
They reject projected trees combining exhaustion and reads of this receipt,
including exhaustion in prior sequence steps, before payment. The guard is
conservative across branches and instruction order; it raises
`RulesNotImplementedException` rather than substituting a live or zero receipt.
Ordinary When Revealed exhaustion followed by healing or Surge resolves live.

## Ordinary play from discard

`{"allowPlayFromDiscard":"this"}` is a standalone, unconditional, cost-free
Constant permission on an ally. It permits that physical card to be offered
through ordinary play from its owner's own discard pile during that player's
turn. It neither makes the discard pile a hand nor makes its cards resources.
Printed cost, discounts, generators, uniqueness and mandatory ally-limit entry
all use the ordinary play pipeline. The bounded permission has no `when`, cost,
limit or maximum and does not generalize to other card kinds or another owner.

### Complete in-play census

An empty `select` names every card in play, whoever controls it, whatever its
kind and whatever it is attached to, and `Places.CanAffect` decides game-area
reach, central shared cards included. Family Feud (06027) counts
`{"select": {"trait": "ASGARD"}}` in one `count`, which snapshots the
additional threat; its printed starting threat remains the ordinary reveal
pipeline's responsibility. Areas outside play, the cards beneath a card in
either orientation included, contribute nothing and produce no search
information. A projection and a trace follow the selection as they follow any
`select`.

### Variable energy arrow cost with a printed event price

An event whose sole arrow cost is `{"spend": {"count": "anyNumber", "resource": "energy"}}` uses one payment with
separate components for its adjusted printed price and X energy. The displayed
sum (for example `1+X`) is an engine spelling; the component contracts own
allocation. The player defines positive X and assigns each used physical icon
once. Wild declarations, overgeneration and suspended resource abilities use the
ordinary payment pipeline. Printed-price reductions affect only that component;
the committed number paid, read with `{"measure": {"of": "paid"}}`, remains the chosen X.

Action admission evaluates feasible future positive X receipts against the same
adjusted combined price and typed allocation bounds as payment. Effect admission
reads the proposed energy result without committing generators, discounts or RNG.
Payment-dependent branches additionally require a feasible declared receipt; the
selected payment and X are checked again for a valid effect before any cost is
committed. Synthetic damage, trait-conditional, no-effect and suspended-generator
coverage exercises this boundary without admitting an expansion ability.

This bounded spelling retains the existing positive-X requirement. It does not
admit zero-X variants whose other effects or modifiers make them significant,
or sequences containing variable arrow costs. Synthetic payment coverage does
not admit Lightning Strike, ignore-tough damage, or Thor's product.

`reduceSelfCostPerEngagedMinion` takes a positive integer and requires a direct,
unconditional Constant ability on `this`. It reads only the physical candidate
in the playing seat's hand and counts that seat's current engaged minions. It
supplies a read-only reduction to the existing card payment calculation, stacks
with existing discounts, and stops at zero. It registers no continuous effect
from the hand and consumes no resource or RNG state. The engine chooses this
bounded instruction and pricing-port spelling; printed 06011 supplies the
behavior. The accepted cost snapshot survives resource-generator suspension.
This mechanism does not admit the Thor product or author its actual ability row.


`reduceSelfCostPerControlledTrait` takes `{ "trait": "PREPARATION", "amount": 1 }`.
The engine chooses this instruction spelling. Like the engaged-minion variant,
it requires a direct unconditional Constant ability on `this` and supplies only
a candidate pricing reduction. Printed 08002 requires one reduction for every
Preparation card its future controller currently controls in play, across card
kinds and in-play areas. The census uses live traits and `CardControl`, so
ownership does not replace changed control; cards in hand or discard are excluded.
Final payment validation owns the zero floor, discount consumption, uniqueness
and ally limit. An accepted payment retains its price through resource suspension.
Test-local Winter Soldier coverage does not admit Black Widow publicly.


## Basic-use interrupt prerequisite

A trigger's `source: "basicPower"` asks that its occurrence's attack or thwart
be made with a basic power (`rr:attack-player-ability-type.1`, `rr:thwart.1`):
`{"event": "WhenAttackInitiated", "source": "basicPower", "actor": "you"}` is
"when your hero makes a basic attack", including permission to attack without
exhausting. It excludes fixed card attacks, labeled attack continuations and a
late recipient of an attack; `actor` says whose basic power. `source` is
refused on a condition whose occurrence is never a character using a basic
power, and with anything but `basicPower`: an occurrence holds no card its
attack was made with.
"+3 ATK for this attack" is the character's statistic for that attack
(`rr:modifiers.6`: an ability that causes a character to "get" a statistic
"modifies the character's statistic while it is active"), written as a card
grant lasting for the activity: `{"grant": {"card": "you", "keyword": "attack",
"amount": 3, "during": "attack"}}`. Whatever reads that ATK while the attack is
in progress reads it with the 3 (ruling `5e2188b043634dba`), and it is floored
with the rest of the statistic (`rr:modifiers.4`). The typed `BasicUse` holds the
performer's incarnation and which power is in use, and no number.

"+2 to that power for this use" does not say which statistic: `{"grant": {"card":
"you", "keyword": "basicPower", "amount": 2, "during": "basicPower"}}`. As
`during`, `basicPower` is the use of a basic power the ability answers, an attack
or a thwart, and ends when it does (ruling `cb11e1c1799d63a8`). As `keyword` it is
the statistic that use is made with when the grant is made: ATK for an attack,
THW for a thwart, and ATK for a thwart of a scheme with assault (`rr:assault.3`:
"Abilities that increase a character's 'basic power' can be used to increase
that character's ATK when that character thwarts a scheme with assault"). If an
ability then has the thwart made with ATK (04139), what was added moves with it
(ruling `9cfb9119e5c7f0d7`: it "boosts the stat currently being used to perform
the associated action"); a named "+2 THW for that thwart" does not, and adds
nothing to a thwart of a scheme with assault (`rr:assault.1`; ruling
`ab18aeca6ae4f2e1`: "the additional THW wouldn't have any effect on her removed
threat, because Assault uses her ATK"). The two are
written together, and only by an ability that answers a use of a basic power:
`WhenBasicPowerInitiated`, or an attack or thwart with `source: "basicPower"`.
Any other row is refused when the book loads. Reading the statistic once and
moving it on a substitution is an engine choice.

A computed amount that comes to 0 makes no modifier; a written constant always
does. A grant whose activity is over, or whose card is gone, when its step is
reached does nothing (`rr:lasting-effects.6`).

A chosen exhaust cost accepts `from: {"select": {"kind": "upgrade", "attachedTo": {"inForm": {"player": "you", "form": "hero"}}, "controller": "you"}}` and an optional
current `trait`. Candidates must be ready upgrades controlled by the resolving
player and physically attached to that player's hero. Exact selected cards are
validated before payment and the existing prepared payment binds their
incarnations. `CostDescription` names attachment/exhaustion; the effect describes
the one-attack bonus and the interrupt prompt states the statistic in use as it stands.
Compound arrow sequences containing this relation raise before execution because
their simultaneous-payment transaction is not represented. This prerequisite
neither authors 06015 nor admits Thor or Teamwork.

`WhenBasicPowerInitiated` is a character using its basic attack or thwart power,
carried by the same occurrence as the attack's or the thwart's own initiation
(`rr:basic-power.1`); `actor` says which character. The name is an engine choice.
`{"measure": {"of": X, "total": "basicPower"}}` is the matching power of X in
that use ("add that ally's matching power to your hero's power for this use"):
the modified statistic the use is made with for the character using the power,
and the one the basic power names, ATK or THW, for any other card, never below 0
(`rr:modifiers.4`). The basic use's nominal attack or thwart selects another
card's statistic even if the user substitutes another statistic for its own
power or thwarts a scheme with assault: no rule says what "matching" is then,
and reading it as the power the card names is an engine choice. It is read when
the effect resolves, so `"of": "exhausted"` reads the ally a chosen cost
exhausted as it stands then; one that left play is a new copy
(`rr:leaves-play.1`) and reads nothing.

A grant for an attack, thwart or use whose amount is a measure of a card's
current statistic adds nothing when that statistic is 0, so it cannot be initiated then
(`rr:target.3`; ruling `5bbba476a198a90c`). A single chosen exhaustion is
offered, and accepted, only for a card under which the effect is admitted, and
each candidate's prompt line says what the effect reads of it.

`{"grant": {"card": X, "keyword": "takes_no_consequential_damage", "during":
"basicPower"}}` marks the consequential-damage step the answered use queued
(`rr:consequential-damage.2`: "the ally does not take consequential damage"): X,
when it is the character using the power, is dealt none for that use. It takes
no `amount`, is refused under any other `during`, and writes nothing a digest
reads. No damage is dealt, so a Tough status card stays; that reading is ours.

`WhenConsequentialDamageWouldBeDealt` is `WhenDamageWouldBeDealt` for the
consequential damage of an attack or thwart (`rr:consequential-damage.1`), an
`Interrupt` with `damage: "taken"`. The same occurrence carries both conditions,
so an interrupt to any damage answers it too. The name is an engine choice.

`{"grant": {"card": X, "ignores": ["guard", "patrol", "crisis"]}}` with no
`during` has X ignore what is named in every attack and thwart it performs and
every ability it resolves, for as long as the ability applies (`rr:ignore`).
One function, `Ignorable.By`, is what each judge of `rr:guard.1`, `rr:patrol.1`
and `rr:crisis-icon.1` asks of the performer.

This engine-chosen bounded shape permits one matching application directly or
inside sequential effects. Matching applications inside another power, branch,
choice or repetition, unpaired effects/costs and compound matching costs are
rejected at lowering. Cost selection requires the live agenda occurrence;
out-of-agenda direct matching invocations are refused before payment. Positive
adjusted event prices and supplied generators are outside this payment boundary.
This mechanism does not author the 06032 ability-book row or admit its product.

Attached-upgrade costs additionally refuse any supplied resource payment during
preparation, including gratuitous generation at price zero. Event-price preflight
raises for a positive adjusted price or required icons before payment. A discount
to zero remains within the no-generation boundary. Dedicated negative tests
assert untouched source, generator, Weapon, digest, RNG and pending work.

### Original card price at entry

For an entry response on the card that was played, a measure of `paid` reads the
original card-play price, excluding excess generated icons. It does not read the
response ability's own resource cost. The receipt belongs to the played/entry
occurrence and identifies the physical card, its entered incarnation and the
playing seat. Mandatory ally-limit choices and suspended resource generators
retain that receipt. Putting an ally into play, revealing it, and ignoring its
resource cost create no paid-resource credit from an earlier entry.

Ordinary card play retains submitted `ResourceAllocation` declarations and
validates them before exposing the card or committing a contributor. Wild icons
use the declared type; an undeclared wild does not imply energy. Without an
explicit allocation, the existing deterministic `Resources.Paid` selection
excludes overpayment. The receipt is transient engine data reconstructed by
command replay; it adds no card state or digest field.
`dealDamage` accepts `ignoresTough: 1`, an engine-chosen marker for one
instruction's damage instances. It bypasses Tough prevention without discarding
those physical status cards, and leaves damage replacement, other prevention,
and defeat handling intact. It creates no attack or piercing context. Direct
damage recipients retain their physical incarnation. Multi-recipient damage
finishes all replacements and prevention before placing every share, then settles
defeat windows. The property is retained in area, labelled-power and repeated-effect projections. Unsupported
follow-on projections still raise before costs; in particular, a changing
singular area query and unprojected defeat windows remain unsupported.
One continuation after an unprojected defeat window is not a read: a labelled
power's final `moveCard` to `ownerHand` of your one in-play upgrade by title, such as Hammer
Throw returning Mjolnir after Goblin Soldier's When Defeated damage, finds its
card on the live board once the window resolves (`rr:when-defeated-abilities.2.1`,
ruling `cef917d276a31694`). A defeat-triggered encounter deal is the same: Hammer
Throw defeating Hydra Soldier deals its engaged player a facedown card that is not
revealed until the villain phase (`rr:deal-deal-an-encounter-card`, ruling
`2c98d8b065c9e8b0`), then returns Mjolnir. A step-6 recovery window keeps its own
read proof, and any instruction after the return still raises. That proof accepts
Absorbing Man's `gainEnvironmentTraits` constant: the recovery's encounter discard
moves only out-of-play cards (`rr:in-play-and-out-of-play.9`), and copied traits set
no hit points.
A conditional `putIntoPlay` of a bound card whose test requires that same card to be
in play also resolves on the live board after any of this work, such as Get Over Here!
engaging its chosen minion. The test reads the board the window, recovery or deal
left; a card already in play only moves between play areas
(`rr:in-play-and-out-of-play.3`), and a card the work moved out of play fails the
test. An `else` branch, an unguarded `putIntoPlay`, or any later read still raises.

This prerequisite is synthetic coverage for Thor E3 (MARVEL-745), motivated by
printed `06006` and its vendored non-attack erratum. It does not admit Lightning
Strike or implement its energy payment.

Simultaneous direct damage follows vendored ruling `3eb442853617fe14`: drones
remain in play when Ultron III’s damage eligibility is fixed, even if the same
damage defeats every drone. The direct procedure creates no attack aftermath.

The replacement/prevention/placement barrier does not establish simultaneous
defeat-window eligibility for every recipient. Settlement currently completes
one recipient’s damage steps 6–8 before the next recipient begins step 6.
Vendored ruling `304a4798e0b453b4` says each damage step resolves simultaneously;
this remaining boundary requires independent review and a distinguishing control
where an earlier departure changes a later defeat interrupt. Lightning Strike
admission remains withheld pending that review and any required defeat-stage
barrier. Save/replay and frozen-route compatibility also require integration
evidence against the eventual admitted candidate.

### Choosing a discard card before the arrow

The bounded cost `{"and":[{"exhaust":"this"},{"chooseCard":{"from":{"select":{"in":"yourDiscardPile","trait":"PREPARATION"}}}}]}`
requires one explicit own-discard card in the activation's target request before
any exhaustion is paid. Its only admitted effect is `{"moveCard":{"card":"chosen","to":"yourHand"}}` in
an unlabelled Action. This models the cost-side choice printed on Safe House #29
(08005); it does not admit Black Widow as a playable product.

Lowering refuses other cost/effect compositions. The engine validates the exact
selection before paying, preserves the existing incarnation-aware chosen binding
across suspended payment, and never substitutes a different discard card. Recovery
follows completion of the exhaustion cost. If the captured card has left its
selected area or incarnation while payment settles, recovery has no remaining
card to move. This contract adds no wire, RNG, digest or save fields and changes
no already authored ability or existing replay prompt.

A `thwart` with no `target` represents only an independent villain-status sentence.
Its body must be a single `giveStatus` over `villain`; `automaticTarget` and other
bodies are rejected. This engine spelling preserves one saved thwart occurrence,
its performer, and no thwarted-scheme facts. RR 1.8 `target.3`,
`labeled-ability.4`, and ruling `0fc2a7cc9197e127` permit Covert Ops to resolve
confusion alone, including when Patrol prevents thwarting the main scheme.
A conditional guarded by `canThwart` over a selector may choose from that same
selector for removal plus status, or use an identical independent status sentence.
Both branches retain the same outer thwart label and its whole-ability cancellation.
Other power suspension and conditional admission shapes retain their existing gates.


### Entry resource excess

`{"measure": {"of": "overpaid"}}` reads resources generated beyond those paid
for the bound source card's completed entry cost (`rr:cost.4.1`).
`{"measure": {"of": "overpaid", "resource": "energy"}}` counts only overpaid
icons usable as that type: its printed icons plus overpaid wild icons, which the
engine counts as declared that type (`rr:wild-resource.1`); that count is ours.
The payer and physical card incarnation must match the entry receipt; an unpaid
entry, unrelated source or reentered copy reads zero. The expression composes
with numeric operators such as `min` for a printed cap.

### Player attack excess damage

`{"attackExcessDamage":"trigger.target"}` reads the settled excess on the
bound attack-end recipient. The spelling is an engine choice. The value uses
the same calculation as overkill (`rr:overkill.3`) and is zero without a
matching recipient or an actual defeat. It survives the recipient leaving play
and is independent of overkill damage subsequently prevented on its spill target.

`{ "result": "excessDamageDealt" }` reads the attack damage the most recent
damage node dealt beyond each target's remaining hit points (`rr:excess-damage`),
whether or not the target took it (ruling:dd353e3498f6b923). Direct damage is
not an attack and contributes nothing. The result name is an engine choice.

### Received enemy-attack damage

`{"receivedAttackDamage":"game"}` reads the positive damage actually taken by
this resolving player's exact identity from the matching enemy-attack damage
occurrence. It is independent of damage dealt, current health and later damage.
The engine retains attacker and recipient incarnations, controller at placement,
and each actual placement, including overkill. Tough, complete prevention, zero,
boost effects, and an ally's own damage supply no identity credit. The spelling
and occurrence-local receipt are engine choices implementing `rr:damage.3.2`.

Damage responses bind the captured actual recipient; an overkill identity need
not be the original defending ally. The same receipt survives a suspended ability
and its labeled counterattack. Ordinary attack legality, Guard, Stun and retaliate
continue to apply. Receipts are transient, omitted from diagnostic occurrence
serialization and reconstructed by accepted-decision replay. They add no digest,
card-state or protocol field. This capability neither authors Counterattack
(08030) nor admits Black Widow.
`cancelBoostAbility: "trigger"` cancels only the exact faceup boost card ability
receipt in its Response window. Numeric icons retain their separate receipt.
Target Acquired uses this operation after the flip and before the star resolves
(ruling a66ca21bca34a71f); invalid activation or card incarnation cannot cancel.
## Independent boost cancellation in an attack

The closed `attack` body `then(cancelBoostIcons(trigger),
dealDamage(chosen, cancelledBoostIcons))` with the automatic villain query
can resolve its cancellation sentence when the villain is not a valid attack
target. Current RR 1.8 `rr:target.3`, `.3.8`, `rr:guard.1`, and
`rr:labeled-ability.2` agree with ruling `0fc2a7cc9197e127` (October 2024).
The earlier pre-1.5 ruling `6919a92cb0376eac` does not govern this case.

The interpreter retains one labeled attack, its identity performer and its exact
live boost-icon receipt. A blocked villain is absent from the attack's targets,
damage and retaliation recipients. Its source-only attack boundary can support
an after-you-attack response, without an attacked-enemy response. The discard
cost and successful Preparation completion remain part of the original ability.
Stun cancels both sentences after costs; zero remaining icons cannot admit an
otherwise ineffective ability. Explicit player-selected targets and all other
attack body shapes keep their existing target validation. This adds no general
targetless attack syntax, public pack admission, protocol or save format change.

`damageFromAttack: "trigger"` tests the exact imminent damage assignment owned by
this occurrence. Attack step damage, indirect attack assignments, and overkill
qualify; boost ability damage, nested nonattack damage and damage costs do not
borrow an enclosing attack. The spelling and occurrence marker are engine choices.
Backflip combines this condition with its identity target and remaining damage.
A defense label alone does not impose it (`rr:defend-defense.4.8`).

`query: "invocationTop"` selects only the public physical top of the unique
initialized typed Invocation deck, independently of the resolving player.
Natural Talent and Wong say **the** Invocation deck; Wong's separate heal uses
**your identity** and follows his controller. Before public exposure or without
a top, the query selects no card. Multiple initialized typed decks on a
synthetic research board raise `RulesNotImplementedException` rather than
selecting a seat. This spelling and ambiguity policy are engine choices.
An explicit `discard` uses ordinary discard routing, separate Invocation
recycling and top disclosure. This primitive creates no Special execution path
or public pack admission.

### Independent enemy selection and self-discard

An independent `chooseCard(enemies)` sentence with a sequential body of
`giveStatus(chosen)` and positive constant ordinary `dealDamage(chosen)` can be
empty while another sentence still resolves. This bounded engine composition
uses the complete body to determine eligible enemies; it adds no fallback enemy
and does not create status or damage when none is eligible. Attack damage,
ignore-Tough damage, computed quantities, nested choices and dependent `then`
predecessors retain their existing admission gates. Whole-ability target and
partial-effect checks still apply, and costs do not supply a valid target.

Current RR 1.8 `rr:target.2`, `.3.4`, `.3.7` and `rr:ability.4` govern this
sentence boundary. Rulings `8883bc6b0af1c9b8` (May 2024) and
`8c9c9d30f4c01189` (November 2023) agree: the choose sentence limits itself,
and an Invocation's independent self-discard supplies a valid target. The older
pre-1.5 Vapors answer `5bafad5aafa9093b` is superseded on that question.
Test-local printed Crimson (09032) plus synthetic damage prohibition proves
Spell Mastery and Master of the Mystic Arts payment, discard, top disclosure,
recycling and exact physical return; this prerequisite authors no ability-book
row and admits no product.

### Bounded distinct status recipients

`chooseStatusRecipients` accepts `from`, a fixed `status` and positive `maximum`.
It uses the ordinary bounded distinct `TargetRequest` and ability continuation:
the resolving player confirms one complete subset of zero through the maximum
before any character receives a status card. Candidates are in-play characters
that can receive the status according to `Statuses.Count` and `Statuses.Limit`,
including enemies. No candidates skips this instruction; independent later
instructions still resolve. Zero selected supplies no successful effect.
The engine chooses this spelling and physical-id commit order. Candidate
consequences, resolving seat, source and optional count are engine-authored prompt
facts. Unsupported dependent/projection compositions retain explicit refusal.

This prerequisite tests actual printed Seven Rings of Raggadorr (09034) through
Spell Mastery and Master of the Mystic Arts with a test-local Special. It authors
no production row and admits no product. Before public delivery, View/Decisions/
Protocol must preserve the complete-subset prompt, source/cost context and
independent Invocation discard/return consequence; native grouped staging,
unstaging, explicit zero confirmation, multiplayer authority, stale answers and
visible result comprehension remain downstream acceptance obligations. Engine
tests do not certify those contracts or native interactions.

`revealedFromEncounterDeck: "trigger"` tests the triggering revelation's exact
source receipt. Direct encounter-deck reveals and first-dealt encounter cards
qualify; a direct reveal from a discard or separate area does not. The receipt
is captured before staging movement and belongs to that one revelation.

`{ "statusCardsOn": "chosen" }` selects physical status cards attached to the
exact bound character. A nested `chooseCard` can discard one of those cards,
including Tough; it does not select statuses on a different character. The
object form `{ "statusCardsOn": { "card": { "inForm": { "player": "you", "form": "hero" } }, "statuses": ["stunned",
"confused"] } }` keeps only the named distinct kinds.

`{ "reduceUpgradeCostOnThis": 1 }` is a direct unconditional Constant that
reduces an upgrade's play cost when its eligible attachment host is the exact
physical source. Its amount is a positive integer, the modified cost is floored
at zero, and the reduction does not consume a use. Ordinary active-constant
rules govern its in-play lifetime and printed-text activity.

### Scheme choice before the arrow

`cost: {"chooseCard":{"from":{"use":{"schemes":{}}}}}` commits one current in-play main or side
scheme before any printed resource payment or labelled effect cancellation.
The bounded shape is a standalone cost on an Action with only the `thwart`
label and an outer `thwart` power targeting `chosen`. Compound costs and other
envelopes fail during lowering. It uses the existing scheme relation rather
than a renderer interpretation of card text.

The action describes exactly one mandatory target and the choice as a cost.
Missing, duplicate and non-scheme answers fail before payment. The selected
physical area/incarnation becomes the existing `chosen` continuation binding;
subsequent instructions do not reopen a recipient choice. Confusion still pays
the choice and event price before replacing the thwart. This capability does
not itself add support for simultaneous effects within a power.

This cost admits constant removal from `chosen`, independent draws for `you`,
and sequences of those instructions. It also admits the complete Astral
Projection shape: a two-effect `and` pairing removal of 3 threat from `chosen`
with `inspectEncounterTop` of 1 card into `boostIconsLookedAt`, followed by
removal of that numeric result from `chosen`. Both authored pair orders are
recognized. Other body shapes fail during lowering. If payment suspends and the
chosen area/incarnation departs, both removals apply nothing while the private
inspection still completes. Independent drawing likewise survives departure
through the ordinary labelled thwart lifecycle. Confusion cancels the complete
effect after costs.

`increaseNextEventCost: <positive integer>` is a bounded obligation instruction.
Its source must be in the resolving player's obligations area. It increases that
player's next played event cost, with no phase expiration, and discards the
original obligation after that event resolves or its effects are canceled.
The source's in-play incarnation and the paid event are captured independently.
Invocation Special resolution pays an ability cost and never consumes it.
The instruction spelling and effect/receipt keys are engine choices.
The authored Physical Toll row uses this capability; Doctor Strange public setup
remains closed.

`readyUndamagedDefender: "you"` installs a delayed instruction during the
resolving player's live committed hero-defense occurrence. It captures that
physical hero's incarnation and the exact attack activation in `World.Effects`.
At that attack's end, before responses, it readies the same in-play hero only
if the attack placed no damage on that hero and readiness is permitted. Separate
boost or ability damage does not disqualify the ready. Other activations cannot
consume it; departure/reentry cannot transfer it to a new copy. Activation
completion retires an unused registration. This fixed spelling and effect key
are engine choices; it is not a general delayed-effect scripting interface.

`releaseBeneath: {invocationDeck: "true"}` returns the exact stored physical
Invocation cards to their bound Invocation draw pile and shuffles that pile once
with the seeded RNG, leaving its separate discard pile untouched. It conceals
the old public top and reveals the new top. The complete hosted set must belong
to the same bound deck before any movement; this destination cannot combine
with captive rescue or host removal. Open the Dark Dimension uses this during
When Defeated before the scheme departs. Ordinary nondefeat host departure
instead discards its stored card through the separate Invocation discard/recycle
lifecycle. The destination spelling and exact-set validation are engine choices.

### Adjusted printed-price resource restriction

An action ability may declare `"printedCostResource": "physical"`. This bounded
interpretation represents Crushing Blow's physical-only spending restriction:
every resource **spent toward the adjusted printed event price** must be physical.
Wild resources can be declared physical. Unused generated icons are overpayment,
and additional arrow costs retain their own requirements. Discounts, including a
reduction to zero, apply before the repeated physical requirement is constructed.
The spelling and current physical-only admission are repository choices. Pricing,
resource feasibility and committed allocation share the existing payment owners.
No Hulk production row or public admission is supplied by this prerequisite.

Resource abilities additionally admit `"resourceRestriction": "attackEvent"`.
This means an event with the **Attack trait**, matching Martial Prowess's printed
`[[Attack]]` restriction. It does not mean any event used during a basic attack:
Hulk Smash has the Superpower trait and cannot consume this restricted resource.

`dealDamage` optionally accepts a positive integer `maximum` for one complete
bounded group of distinct recipients from `cards`. This form requires positive
constant ordinary damage and rejects the `attack` marker. A single target request
accepts zero through the available maximum; choosing zero deals no damage.
Initiation still requires a valid target that can be affected (`rr:target.2`,
`rr:target.3.7`), after live event damage modifiers. Tough and prevention retain
validity (`rr:target.3.6`). The complete chosen group enters the existing
simultaneous direct-damage pipeline, retaining its prevention, placement and
defeat barriers. It creates no attack and does not invoke Guard, stun or
Retaliate. Labelled powers with this additional choice remain unsupported.

The motivating printed authority is `datasets/cards/cards.json`, `10005`:
“Choose up to 3 different enemies. Deal 3 damage to each of them.” The existing
`chooseCard` binds a single recipient; `chooseStatusRecipients` only gives
statuses; counted `attack` admits only its one damage instruction over its named targets. None
expresses a bounded chosen group for ordinary damage. `dealDamage` already
resolves plural selections through `SimultaneousDirectDamage`; `maximum` adds
the missing selection boundary without adding a second damage procedure.

Zero is admitted by the printed “up to” range as an effect choice, not a cost:
`rr:cost.9` imposes its minimum of one only on costs. This is the interpretation
of that printed range; `rr:choose-game-element.3.1` separately prohibits repeats,
and `rr:target.2` still requires at least one valid target at initiation.
A zero group has no successful damage, so dependent instructions use the ordinary
empty damage completion. No Thunderclap-specific timing ruling is present in the
vendored FAQ corpus; current RR 1.8 target and damage clauses govern this support.

Descriptions of `dealDamage.maximum` explain the later bounded selection and
damage to chosen recipients. A candidate is not promised damage or a committed
HP result before that selection, including within player choices and options.
Direct unbounded instructions retain their existing public damage previews.

### Enemy activation within a labeled attack

A labeled power body may contain the bounded sequence
`activate(enemy: chosen, kind: attack)` followed by fixed `dealDamage(cards: chosen)`.
The ordinary enemy activation procedure owns defense, boosts and timing windows;
the existing power continuation retains the original attack occurrence, performer,
modifier lifetime and exact chosen incarnation. Following damage is independent
of whether stun replaced the enemy attack. Stun on the performing identity still
cancels the whole labeled ability after costs (`rr:labeled-ability.6`).

This shape is an engine admission choice motivated by printed Toe to Toe (`10015`)
and its vendored FAQ. Current RR 1.8 `rr:stun-stunned.6` and `.7` still replace the
enemy attack, consistent with that FAQ; the printed text has no `then` prerequisite.
Other activation/recipient selectors and board-dependent followups retain their
existing unsupported gates. Synthetic tests do not admit a production Hulk row.

The classified resumed body passes its retained occurrence through
`AttackDamageRequest.Origin`, so the ordinary damage procedure records its own
defeats on that attack. The enemy activation retains the separate defeat of a
defending ally. `Origin` is an existing Rules execution field exposed to ability
callers for this causal ownership; a null value uses the current occurrence.
Its accessibility is an engine API choice and adds no persisted or wire field.
Actual authored Chase Them Down (`01052`) observes the lethal followup and removes
two threat, while the enemy activation's ally defeat does not satisfy it.


`captureKangStageOneDefeat: "this"` and `splitKangStageTwo: "this"` are
engine-chosen scenario instructions for Kang's 1–4-player split. Kang I
(11001/11034) captures his own When Defeated event, and stage 2A (11008a)
resolves the central reveal through the retained phase-owned controller.
Calling the reveal instruction without that controller raises. See
`content/kang-first-split-evidence.md` for the seeded assignment policy.

`createGameArea: {"player", "scheme"}` moves the player's play area into a new,
empty game area and places the scheme, which must be an out-of-play main scheme,
in front of it (`pack:mc11:areas`: "create your own game area and place this
scheme in it. To do this, place your stage 3A on the table directly in front of
your play area"). Game areas are flat. `putIntoPlay` with `where: "yourGameArea"`
puts an out-of-play villain into the villain area of the resolving player's
play area and applies its enters-play rules; any other kind raises. Each stage
3A (11009a–11012a) is these two and `dealEncounterCards` to `you`. It names its
Kang (II) by title from the set-aside area: setup sets aside only the copies of
the chosen mode, so the title names one card. The field and destination
spellings are ours.

`captureKangStageTwoDefeat: "this"` connects each Kang (II)'s own When Defeated
resolution to removal of its local 3B and a pending whole-group join at the next
actual phase-ending operation. This scenario instruction's name and binding are
engine choices.

`revealKangStageThree: "this"` (11013a) and `putKangNemesesIntoPlay: "this"`
(11013b) are engine-chosen scenario instructions for the central reunion. The
phase-owned 4A reveal waits for the final villain's entry and reveal before 4B
flips. The 4B instruction searches each associated physical nemesis in player
order, schedules non-reveal encounter entry, then shuffles the encounter deck.
Both suspend their enclosing ability until their child work finishes. Stored
Dominions under 4A use ordinary encounter reveal windows after III's complete
reveal and before 4B.

`captureKangLocalCompletion: "this"` is the engine-chosen instruction for each
stage 3B's (11009b–11012b) completion Forced Response. It stores one
scenario-owned set-aside 11023 facedown beneath 4A, which waits in the main
scheme deck (MARVEL-894 Q13), then retains the local stage and its Kang (II)
until their next actual phase ending, where the whole-group join continues. See
`content/kang-dominion-storage-evidence.md`.

The remaining printed stage text is engine-owned and so has no row: 1A's
contents and setup are scenario composition; 1B's "If this stage is completed,
the players lose the game" is an alternate loss condition
(`KangFirstSplit.LosesWhenCompleted`, `rr:winning-the-game.1`); 2B's acceleration
redirect follows from where the engine places tokens, and its join restriction
and advance to 4A are the reunion; each 3B's "If all the players at this stage
are defeated, this stage is completed" is the engine's elimination handling.
Kang is not admitted as a product.

`{"select": {"kind": "upgrade", "attachedTo": "this"}}` selects the in-play cards of
effective Upgrade kind attached to the source. It excludes encounter Attachment
cards and cards stored beneath the source; `rr:upgrade.3` and `rr:attach-to.1`
distinguish attached upgrades from the Attachment card type. Projected selection
follows projected host, entry and departure changes. The printed condition
requires existence, not attachment chronology, so the row reads no order.

### Shared limits, names in play and identity-set shuffles

Rows of one face that write the same `name` are one printed ability, and a
limit on them is one printed limit counted across them: the spelling for a
printed ability with several triggering conditions. Super Speed (14001a)
responds to a basic thwart, a basic attack and a basic defense as three rows
named "Super Speed" that count one "Limit once per phase" (`rr:limit`). If one
such row carries a limit, every one must carry the same limit and period, or the
book is refused at load. A row that writes no `name` shares with nothing, even
though it takes the card's name. Reading the shared name this way is an engine
choice.

`namedInPlay: "Wanda Maximoff"` tests whether a faceup in-play card has that
title or subtitle. Only an identity's faceup side is in play (`rr:identity.4`),
and a subtitle is an alias the character uses (`rr:subtitle`), so the Scarlet
Witch ally (14002) satisfies Pietro Maximoff's "if Wanda Maximoff is in play".
Reading the name as `rr:team-up.2` reads a named character is an engine choice;
the `titleInPlay` macro, `exists` over `select` by title, keeps the title-only
meaning.

`isKind` alone accepts `kind: "villain"`. Side Step (14015) uses it with
`minion` to find "that enemy" among the sources of damage.

`chooseDiscardToShuffle` accepts `set`, comparing each discard card's printed
set exactly, so Serval Industries (14007) shuffles only Quicksilver's
identity-specific cards (`rr:identity-specific-card`). A minimum larger than the
eligible cards chooses as many as there are (`rr:choose-game-element.3`).

`resourceRestriction` also accepts `defenseEvent` (Nerves of Steel) and
`thwartEvent` (Sense of Justice), which read the paid-for event's Defense or
Thwart trait as `attackEvent` reads Attack.

`grantUntil` with `until: "EndOfNextPlayerTurn"` also accepts the
`ready_prohibited` keyword on `you`, for Need for Speed's "you cannot ready your
identity until your next turn ends".

`stunUndamagedDefendersAttacker: "you"` is `readyUndamagedDefender`'s sibling
for Never Back Down (14014). It captures the same committed hero defense and
attack activation, and at that attack's end, before responses, stuns the
attacking enemy if it is still in play and the attack placed no damage on the
captured hero. The spelling and effect key are engine choices.

`seqEachTargeted: [...]` is a sequence admitted only as a listed `choose`
option. Its sentences resolve in order, but the option may be chosen only when
each sentence on its own has a valid target on the current board. Double Time
(14004) lists every two-choice combination of its options in each resolution
order this way: ruling `5a46f4ebeb92ff9d` chooses the options before either
resolves and requires a valid target for each. The spelling is an engine choice.

`WhenCardReadied` is the condition a ready adds to its own occurrence once a card
has readied (`rr:triggering-condition.2`). A response to it reads the cards that
instruction readied: `target` matches any of them, and `player: "you"` names the
controller of that readied card. Friction Resistance (14009) answers
`target: {"kind": "hero"}` with `player: "you"`: "after you ready Quicksilver". A ready is
scheduled as its own step only while such a response, or a would-ready
interrupt, waits for it. The spelling is an engine choice.

An ally using a basic power is the same `WhenBasicPowerInitiated`: the Scarlet
Witch ally (14002) answers it with `actor: "this"`.

Her grant's amount is `{"measure": {"of": "discarded", "total": "boostIcons"}}`,
counted once when the grant is made (ruling `6962a015e8597900`: boost icons "are
counted whenever a game step or card ability determines the exact number"), for
"+1 to that power for this use" per boost icon on the card the same resolution
discarded. A card with no boost icons adds nothing.

`chooseHealRecipients: { from, amount, maximum }` chooses up to `maximum`
different damaged characters and heals each `amount` (`rr:heal`,
`rr:choose-game-element.3.1`), as United We Stand (14031) does. Selecting none
heals nothing.

`chooseStatusRecipients` accepts `count` instead of `maximum`: a number read
when the choice is made, of which the player chooses exactly as many as are
available (`rr:choose-game-element.3`). Speed Cyclone (14006) stuns X enemies.

`spendX: "printed"` is the cost of a card whose printed cost is X: the player
defines a positive X and pays X resources of any type
(`rr:non-numerical-variable.1`), read back with `{"measure": {"of": "paid"}}` as
for a `spend` of `anyNumber`. A printed X reads as 0 everywhere else (`rr:non-numerical-variable`,
ruling `5636cf3904ac9370`). A cost reduction lowers the amount paid for X,
never below 0, and leaves X unchanged; the offered component reads `X-1` for a
reduction of 1. An event costing X whose ability lacks this cost, and any other
card kind costing X, raises.

## Counter prevention, incoming damage and basic-use views

`preventDamageWithCounters: { "card": <selector>, "counter": <type> }` resolves
in a damage interrupt. It removes as many counters of that type from the card
as damage remains after pending prevention, then prevents one damage per counter
removed (Groot's Flora Colossus, ruling `a1a372ea9b59ba4e`). With no counters
or no remaining damage it does nothing. The spelling is an engine choice.

`incomingDamage: "trigger"` is the damage the interrupted damage window's
recipient would take after pending prevention, uncapped by its remaining hit
points (ruling `dc116cb456de74af`). Outside a damage window it raises.
An identity's starting hit points are its printed hit points (`rr:hit-points.1`):
`{"measure": {"of": X, "total": "health", "printed": "true"}}`.

A basic thwart alone is `WhenCharacterThwarts` with `source: "basicPower"`, and
a basic attack alone `WhenAttackInitiated` with it; `actor` tells a hero's from
an ally's.

`reduceNextCardCost` for one player accepts `trait`, `kind` and
`until: "EndOfTurn"` ("this turn"). Without `until` a single player's reduction
lasts until the end of the player phase; a reduction for any player lasts the
phase and rejects `until`.

A printed prerequisite "Play only if your identity has the [guardian] trait"
names the trait by its icon token; the bracketed and plain spellings name the
same trait.

## Excess damage, counter moves and deck-top placement

`WhenExcessDamageDealt` is the condition an occurrence gains when a player's
identity deals damage to an enemy beyond its remaining hit points
(`rr:excess-damage`). Damage from that player's events, resources and upgrades
is the identity's (`rr:you-your.12`–`.14`); damage from allies and supports is
not. Excess is measured on damage dealt, so an enemy that takes less (Tough, a
reduction) is still dealt it (rulings `dd353e3498f6b923`, `70423690d446327f`).
Each enemy dealt excess damage is one trigger instance whose actor is the
dealing identity, so `"actor": "you"` matches the resolving player's identity
and `"target": {"kind": ["villain", "minion"]}` the enemy; overkill damage to the villain is a second
instance (ruling `3f57fe6e7dc99dd2`). The response window is the one after the
attack or ability that dealt the damage, so a multi-sentence ability answers
after its last sentence (ruling `80e8d8516006df27` answers after each). An
excess-damage ability is used by its card's controller. The condition name is
an engine choice.

`WhenAttackExcessDamageWouldBeDealt` joins the `rr:damage` step-one occurrence
when an attack by a player's identity would deal an enemy more damage than its
remaining hit points. It is the one step-one condition that admits optional
interrupts: forced replacements resolve first, then the player whose ability
waits is asked, and passing spends the opportunity. `{"increaseExcessDamage": N}`
raises the imminent damage by N while it still exceeds the target's remaining
hit points, so overkill and every ability counting that excess see the larger
amount (`rr:overkill.3`). `increaseExcessDamage` is refused in any other
trigger. Both spellings are engine choices.

`{"healEachTimeYouDamageAnEnemy": {"amount": N, "until": "EndOfTurn"}}` creates
a lasting effect on the resolving player's identity: each time that identity
deals any amount of damage to an enemy until the end of the turn, heal N damage
from it. It resolves at each damage instance, including overkill (ruling
`4648617b8449406e`). Only `EndOfTurn` is admitted.

`{"moveCounters": {"from": <card>, "to": <card>, "counter": <type>, "count": N}}`
moves up to N counters of a type from one card to another. A destination that
is the source is not a valid target (`rr:target.3`), and a source without the
counter leaves nothing to move.

Before `then` or `otherwise` (`rr:then`), `placeCounters` resolves in full when
its card is there and its count is positive, and not at all otherwise;
`removeCounters` and `moveCounters` resolve in full only from a card holding
the whole count, in part from one holding fewer, and not at all from one
holding none.

`{"defendedBy": <card>}` is true when the completed enemy attack of the current
attack-end occurrence was defended by that card (Groot's "after Groot defends").

Encounter `discardUntil` with `then: "reveal"` accepts `revealStatus` (`tough`,
`stunned` or `confused`): the same sentence gives the revealed card that status
once its keywords have initiated, before a quickstrike attack's steps resolve
(Planetary Invasion; ruling `ef63f3668700ef73`).

## First-player cards, single-attack damage and permanent hosts

`{"isFirstPlayer": "you"}` is true when the resolving player is the first
player. A printed "First Player Action" is an `Action` whose `when` is this
condition (Rogue Vessel, Cannonade). The spelling is an engine choice.

`controlledBy: "firstPlayer"` on a setup card puts it into the first player's
play area and keeps it there: when the first player token passes, at the end of
the round or when the first player is eliminated, the card moves to the new
first player's play area (ruling `027e5dbfef0d5861`). The card stays an
encounter card the scenario owns. Only a support with nothing attached is
modelled; any other card raises when it would move.

`WhenAttackDealtDamage` is the condition an attack's occurrence gains when the
attack deals damage. A player attack carries it on the attack's own occurrence,
answered after the ability or basic power; an enemy attack carries it on its
step-six completion. Each recipient is one trigger instance whose actor is the
attacker and whose target is the recipient, with the damage the attack dealt
that recipient in total, overkill included (rr:overkill.2) and
whether or not it was taken (ruling `ea69fd70a070ee2c`).
`{"attackDamageDealt": "trigger.target"}` reads that total, and `trigger.actor`
binds the attacker while it remains in play. The spellings are engine choices.

`attach` with a card already in play moves it onto the named host without
it leaving play (rr:attach-to.3.1). When the host of a permanent attachment
leaves play, the attachment resolves its printed `attachTo` again away from
that host, and is removed from the game when there is no target
(rr:permanent.5; ruling `8944f7176577c908`). An attachment hosted on another
attachment, one with cards attached, one without an authored `attachTo`, or
an `attachTo` with more than one remaining target, raises.

While a player resolves a peril card from their revealing area, every
occurrence nested in its resolution is closed to other players' optional
abilities, and a resource ability on another player's card cannot pay that
player's costs (rr:peril.1; ruling `1a4413236d2a28d8`).

## Encounter costs, removal from the game and ranked SCH

`maxBy` and `minBy` accept `by: "scheme"`, ranking each candidate by its
modified SCH, as The Beyonder's Blazer and Vandarian Power Stone attach to the
enemy with the highest or lowest SCH. Candidates tied at the extreme of a
revealed attachment's ranking are the first player's choice (rr:first-player.1).
SCH ranking is read on the live board only: a projected selector or an
in-ability tie-break prompt ranked by SCH is not implemented.

`{"placeThreat": {"scheme": "theMainScheme", "amount": N}}` before the arrow
places N threat on the main scheme in the source's game area. It is placed
without the interrupt window an effect's threat opens, since a cost cannot be
prevented (ruling `00217fa2dcbc0f88`); a scheme it completes resolves as for any
placement. Threat placed as a cost goes on the main scheme only, which is ours.

`moveCard` with `cards: {"atRandom": ...}` and `to: "removedFromGame"` removes
random cards from each named player's hand from the game; with
`card: {"topOf": "yourDeck"}` it removes the top card of your deck, and a deck it
empties resets at once (rr:player-deck.1). Both are the general take of
"Deck tops and random cards" with the removed-from-the-game destination. The removed cards may be looked at
(ruling `57fc672ad0921420`).

`grant` with `keyword: "attacks_deal_indirect_damage"` on an enemy makes each of
its attacks deal indirect damage from the moment the attack is prepared, as a
boost ability's `makeAttackIndirect` does for one attack (rr:indirect-damage.5).

The spellings in this section are engine choices.

## Villain play area, additional counters and attachments that cannot leave

`{"exists": {"select": {"title": "Power Stone", "playArea": "villain"}}}` asks
whether the Power Stone is attached to the villain: an attachment on a card in
the villain's play area is there (rr:villain-s-play-area.2). `"playArea": "you"`
asks whether it is attached to a card in the resolving player's play area.

Fanaticism's "Uses (1 fury counter, plus 1 per hero additional fury counters)" is
the card fact `"1+1*,fury"`: one counter placed whatever the number of players,
and one more for each.

`grant` with `keyword: "cannot_be_unattached"` keeps an attachment on its
current host. `attach` does not move such an attachment to another host
(rr:cannot). The grant is read on the attachment while it applies, so Superior
Tactics grants it only to a Power Stone in the villain's play area.

An `inPlayerArea` selection of the `identity` area resolves to that player's
single identity where an effect names one card, such as the `to` of `attach`.

The spellings in this section are engine choices.

## Round marks, the revealed card, plural discards and attack damage maxima

`{"markThisRound": "<name>"}` records a named fact until the end of the round, and
`{"markedThisRound": "<name>"}` is true while it is recorded. The record has no
source card, so it outlives the card that made it, including a villain stage
change. Nebula's "the first Technique attachment revealed each round gains surge"
is a forced interrupt to a card being revealed that, for a Technique attachment
while no mark is recorded, marks the round and grants the card `surge` until the
end of the phase. Canceling the card's effects cancels that surge, a When Revealed
ability (`rr:surge.1`), and leaves the round marked. `markThisRound` is always
admitted; only its readers decide anything. Each name is its own fact.

A When Revealed ability takes no `when`: every When Revealed ability on a revealed
card resolves (`rr:when-revealed-abilities`), so lowering refuses one and its
condition is an `if` inside its effect.

The `revealed` card binding names the card the current ability invocation
revealed last, once its reveal has resolved, so Combat Ready "reveal[s] that card,
then resolve[s] its Special ability" as a `discardUntil` with `then: "reveal"`
followed by `{"resolveSpecials": {"cards": "revealed"}}`. An ability may name
it only in an effect that reveals a card, and never in a cost or a `when`; the
same holds where a relation of a search or a `select` names it.

The `attachedThis` card binding names this physical card once the same effect has
attached it with `attach` of `this`: attaching makes the card a new object
that `this` no longer names. Cutthroat Ambition's boost "attach[es] this card to
Nebula and resolve[s] its Special ability" as `attach` of `this` followed by
`{"resolveSpecials": {"cards": "attachedThis"}}`. Lowering admits it only in an
effect that attaches `this`, never in a cost or a `when`.

`{"discard": {"cards": <selector>}}` discards every selected card in play, in
the selection's order (`rr:discard.3`); any other `discard` names one card and
raises when its selection finds several. A `delayUntil` discards one card and
refuses `cards`.

`resolveSpecials` may be followed by later sentences. They are admitted against
the live board, as after any sentence that may change it, and resolve once the
whole ordered Special sequence has finished.

A removal of `{"topOf": "yourDeck"}` has a valid target only while your deck holds a
card, as a random discard needs a card in hand: an encounter option that removes
the top card is offered only while it can (ruling 304a4798e0b453b4,
`rr:choose-option.1`). Listed in a `seqEachTargeted` option, it gates the
sentences after it.

`grant` with `keyword: "attack_damage_maximum"` bounds the total damage a
character takes from one attack, after every reduction and prevention and across
every damage instance of that attack (`rr:cannot`). Several maxima on one
character apply the smallest. Damage from outside an attack is not bounded.

The spellings in this section are engine choices.
