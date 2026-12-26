# Captain America implementation and evidence ledger

Work item: MARVEL-560. Product code: `cap`. The candidate admits all 35 playable
faces and the verified printed starter. Owner acceptance remains pending.
See [the integrated delivery record](wave-delivery.md) for current evidence;
the implementation checkpoints below retain their original revision scope.

## Authorities and component reconciliation

Printed behavior comes from `datasets/cards/cards.json` (35 faces, 03001a/b and
03002–03034). Acquisition-only composition comes from
`datasets/marvelsdb/pack/cap.json`. The latter has 30 records with quantity sum54,
including both sides of the one physical identity, and omits obligation/nemesis
records supplied by the joined dataset. Therefore 54 is **not** the physical pack
count. The 35-face count does not establish physical completeness.

The pinned official rulesheet (SHA-256
`a8e3bffc7953b7ca0a6182cdcaaaa80f3d79710efc3b0e289c9ff46c0110a87a`)
refers to the reverse of the physical divider for the deck list. Its second
page is artwork, not a component list. The extracted insert remains at
`datasets/rules-packs/mc04/leadership.md`.

The [printed divider photograph](https://hallofheroeslcg.com/wp-content/uploads/2020/06/capamericadeck-1.jpg)
was inspected on 2026-10-25 and independently checked against the starter recipe.
The photograph is 128,889 bytes, SHA-256
`d4db6702c25c7d537d8700518aec5903aef7bd2ee9afa8e480f9c521384b9b6c`.
It confirms these quantities:

| Group | Printed card ids and quantities |
|---|---|
| Signature (15) | 03002 x1; 03003 x2; 03004 x3; 03005 x2; 03006 x2; 03007 x1; 03008 x1; 03009 x1; 03010 x2 |
| Leadership (17) | 03011–03014 x1 each; 03015 x3; 03016 x2; 03017 x3; 03018 x2; 03019 x3 |
| Basic (8) | 03020–03024 x1 each; 03025 x3 |
| Obligation | 03026 x1 |
| Nemesis (5) | 03027 x1; 03028 x1; 03029 x2; 03030 x1 |

The [printed packaging photograph](https://hallofheroeslcg.com/wp-content/uploads/2020/01/backofcap.jpg)
states 60 cards and a 40-card starter. It is 462,512 bytes, SHA-256
`28b68f0c51922d32c24bb3d2c899f0002beb885e19c2f6f045efe083b7803e41`.
The starter recipe agrees with the divider; no correction is demonstrated.
These photographs are research evidence, not new runtime or build inputs.

MARVEL-629 is satisfied under the owner's 2026-10-25 scope decision: complete
playable content and the verified printed starter are required. Independent
reconstruction of physical extra-copy quantities and whether the packaging count
includes the divider is outside this delivery. All 35 printed faces are accounted
for; this component prerequisite does not certify runtime or owner acceptance.

FAQ entries under `datasets/marvelcdb-faq/faq.json` for 03001a, 03006, 03024,
03025, 03032 and 03033 are material. In particular: Shield setup cannot retrieve
an Ultron Drone; Living Legend cannot discount a later ally after a hero-form
ally play; Shield Toss is simultaneous; Honorary Avenger needs the current form's
trait; Followed is an Interrupt, before the defeated scheme leaves play; Expert
Defense follows actual basic defense declaration before boost reveal. Reconcile
rules-graph relationships before claiming these as resolved authorities. The
Hall of Heroes Shield Toss control clarification also requires the Shield to be
controlled by the paying player.

## Per-face obligations

Every entry below is an implementation obligation. Unless named in the evidence
section, its checks are planned, not executed or satisfied by similar Core cards.
Reprints need pack-face admission and representative execution, not empty rows.

| Face | Required distinguishing observations |
|---|---|
| 03001a Captain America | Discard exactly one held card before ready; no ready effect if already ready/no legal change; no hand, wrong hand and duplicate payment reject; once per round including change-form loops; round reset. |
| 03001b Steve Rogers | Search deck and discard for Shield after scenario setup/mulligan; shuffle deck; already-held/Drone/unavailable Shield not retrieved; Living Legend affects first ally played globally each round, only while active; prior hero-form ally consumes first position; put-into-play does not. |
| 03002 Agent13 | Optional enters-play response removes2 threat from legal chosen scheme; decline; empty scheme; crisis and cross-player timing. |
| 03003 Fearless Determination | Hero-only +1THW through phase then expires; draw1 even where modifier has no immediate use; cumulative copies; deck exhaustion. |
| 03004 Heroic Strike | Attack6; physical or wild-as-physical payment stuns same surviving enemy; no physical no stun; tough/stunned/guard/steady/stalwart and defeated target boundaries. |
| 03005 Shield Block | Exhaust controlled Shield before prevent-all imminent damage; exhausted/missing/other-controller Shield rejects; nonattack damage versus defense label; no effect beyond this occurrence. |
| 03006 Shield Toss | DiscardX and return controlled Shield; distinctX enemies; simultaneous4 damage; Guard forbids villain even when guard dies; target/count/payment rejection atomic; X and stun boundaries. |
| 03007 Steve's Apartment | Alter-ego-only exhaust, draw1 and heal1; undamaged still draws; exhausted rejects; owner binding and deck exhaustion. |
| 03008 Helmet | Optional imminent Captain America defeat replaced withHP1; discard Helmet; no substitution for other character/form; defeat from damage and changed maximumHP; nested interruption and replay. |
| 03009 Shield | Restricted; +1DEF and retaliate1 on Captain America; changes with active form/control/blanking/departure; stacked retaliate and exhausted Shield. |
| 03010 Serum | Exhaust for physical; available as resource while resolving eligible payments; no double-use; leaves play/cancel/replay boundaries. |
| 03011 Falcon | Private look at top3 encounter cards preserves order;0..3 treacheries each permits1 threat removal; deck-shortage/empty, multiple schemes and crisis; no hidden data leak or unauthorized reorder. |
| 03012 Hawkeye | Reprint of Core ally: four non-Uses counters; minion entry response; zero counters stays; global uniqueness with Hawkeye identity. |
| 03013 Squirrel Girl | Optional entry response1 damage to every enemy; each affected enemy, tough, defeat/retaliate distinctions and simultaneous timing. |
| 03014 Wonder Man | Additional hand discard before each basic attack; not before thwart; no-hand/stale/duplicate reject; consequential attack damage once. |
| 03015 Avengers Assemble! | Ready controlled Avengers only; phase buff affects all Avengers in play across seats; newly-entering/exiting trait cases per duration rules; title max1/round including other player copy. |
| 03016 Make the Call | Reprint: printed-cost payment, any player's discard, controller versus owner, uniqueness/ally-limit; no play-cost discount consumed. |
| 03017 Strength In Numbers | Select any number of own ready allies; exhaust exact selected set and draw that count; no opponent/exhausted/duplicate selection; zero/no-change initiation and deck exhaustion. |
| 03018 Power of Leadership | Reprint: doubles only paying Leadership card; other aspect/basic and ability costs controls; deck max2 across reprint faces. |
| 03019 Quinjet | Optional own-turn-start counter; Avenger ally in own hand within printed-cost threshold enters play; discard Quinjet afterward; count0/exact/above; no discount, no ally-play accounting. |
| 03020 Mockingbird | Reprint entry stun; optional/decline, legal enemies, steady/stalwart; uniqueness across faces. |
| 03021 Energy | Two energy resources; title max1 across reprints, legal resource payment. |
| 03022 Genius | Two mental resources; title max1 across reprints, legal resource payment. |
| 03023 Strength | Two physical resources; title max1 across reprints, legal resource payment. |
| 03024 Avengers Tower | Conditional ally limit when every ally Avenger, including empty set; entering non-Avenger enforces changed limit before response; exhaust next Avenger ally discount this phase; another player may consume per printed wording/authority; expiry and matching kind/trait. |
| 03025 Honorary Avenger | Current identity Avenger prerequisite; friendly character attachment max1; +1HP and trait while attached; trait removal/form change/health defeat and cross-player owner/control. |
| 03026 Man Out of Time | Optional flip; legal exhaust-and-remove alternative; discard half hand rounded down otherwise then discard obligation; odd/even/zero hand, exhausted identity and eliminated owner. |
| 03027 Hit Squad |3 threat/player and acceleration; player-order encounter-top discard and boost-icon damage; boost-star treatment, deck exhaustion and per-player interruption windows. |
| 03028 Baron Zemo | Quickstrike hero only; engaged player's identity cannot thwart including event thwart, but allies remain allowed; re-engagement, defeat and blanking remove prohibition. |
| 03029 Hydra Soldier | Guard; defeat deals encounter card to engaged player before departure; defeat by another player; boost has no invented ability. |
| 03030 Hail Hydra! | Every Hydra minion engaged with a hero attacks that hero; each player not attacked searches deck/discard for Hydra minion; only searched deck shuffles; alter-ego, none/many, defeated/eliminated and attack-cancellation accounting. |
| 03031 Enraged | Ally attachment max1; +2ATK and +1 attack consequential damage; thwart unchanged; damage-prevention/defeat and control changes. |
| 03032 Followed | Side-scheme max1; optional interrupt before scheme defeat;4 to legal enemy while scheme still in play; Madame Hydra immunity negative control; attached card discarded afterward. |
| 03033 Expert Defense | Current RR1.8 hero-defends timing, including defense-labeled abilities under rr:defend-defense.4.2; basic declaration before boost reveal; +3DEF for that attack only; ally/foreign/nonattack and multiplayer controls. MARVEL-649 owns the committed-defense occurrence and authority reconciliation; the pre-1.5 basic-only ruling does not override current RR. |
| 03034 Enhanced Awareness | Uses3 mental, Hero Resource exhaust+counter cost; removes final counter and discards; no alter-ego or exhausted use; generator remains committed through final departure. |

## Confirmed mechanic blockers

- Named controlled-card return cost: child742c9041-2c41-4f8a-b283-e060f16c88de.
- First-ally accounting: child932952c5-1cdd-4ec5-b816-a4933808655d.
- Shield Toss variable simultaneous composition: childd673eba4-e4a8-4b37-8715-811cc21d9dc9.
- Falcon private multi-card look and Wonder Man mandatory attack cost:
  child30e1d631-8063-4a66-8025-9df30695213e.
- Committed hero-defense timing for Expert Defense under RR1.8:
  MARVEL-649, child5229cb6c-b82c-421d-a79b-eda7ab649b3e.

All are in Content Expansion, linked as blockers of MARVEL-560. Additional
implementation findings must become actionable dependencies, not exemptions from
this ledger. Helmet replacement and Hail Hydra bookkeeping still need a complete
mechanic audit before deciding whether existing primitives suffice.

- Official component/starter reconciliation: child8bc2b9ea-544e-496a-b4d9-ed2f4a26fb6f.
- Additive content save/campaign compatibility: shared MARVEL-630.
- Event source/hand-discard and resource-payment atomicity: MARVEL-633,
  child `a6a7f37b-e591-4bdb-8f40-51fd4cc2862a`, blocks MARVEL-627 and this pack.
  The reproductions use synthetic event interpretations; admitted Core/RoRS
  discard-hand costs belong to in-play Alpha Flight Station and Hawkeye.

## Evidence presently available

`NamedReturnCostTests` covers a synthetic Core-card rendering of the required
named return cost: ready/exhausted payment, missing/uncontrolled/out-of-play/
ambiguous rejection, stale departure, returning a borrowed card to its owner and
attachment discard. `AbilityCostLoweringTests` covers typed title retention and
empty-title rejection. These tests **do not** prove Shield Toss or pack gameplay.
The compiled controller-to-owner substitution mutant is killed by the
other-controller case. Existing named-exhaust/source-return tests protect sibling
cost classes. Exact-revision execution results belong on the Plane child.

`FirstAllyCostTests` exercises the history-dependent discount using a synthetic
Core identity, including cross-seat play, active/inactive forms, reset, rejected
payment, actual DSL put-into-play, no-marker Core/RoRS controls and paired query
purity including subsequent events/digest/RNG/pending work. The compiled mutation
that tracks only the active face is killed by the hero-form prior-play case.
These are prerequisite observations, not a complete Captain America game or a
saved-session upgrade proof. Exact revision and counts are recorded in Plane.

`SimultaneousAttackDamageTests` exercises an engine damage-batch prerequisite
with synthetic targets. All selected shares are placed before the first defeat
interrupt; replacement and defeat suspension retain the batch, stale target
incarnations are excluded, and recipient results include tough, retaliation,
ranged and overkill outcomes. The compiled sequential-placement mutation is
killed by observing the second recipient at the first defeat interrupt; removing
incarnation validation is killed by the departure-and-return case. This is not
yet a Shield Toss transcript: its cost-to-target count binding, Guard admission,
stun boundary and separate per-target attack response opportunities still need
implementation and acceptance under MARVEL-627.

`EventDiscardCostTests` distinguishes event-source exclusion, source-only hand
payability, resource/discard overlap rejection before mutation, a real
`Game.Resolve` payment with distinct cards, and repeated-query/subsequent-play
controls. The source-inclusion and payment-overlap mutations each fail the
corresponding observation. This does not establish the entire event-cost space:
intervening resource-ability effects and actual Shield Toss cost/target
composition remain separate acceptance work. Joint offer admission now searches
for a hand-discard selection that leaves sufficient distinct resources, including
typed and multi-icon payments; removing receipt subtraction is killed by the
insufficient joint-payment cases. `EventDiscardPaymentContinuationTests` proves
a resource ability's lethal damage cost may suspend for an interrupt and resume
before paying the event's remaining hand discard. An adversarial synthetic
interrupt that removes that reserved discard remains unsupported; MARVEL-633
records the reproduction and unresolved nested-payment abort authority.

The numeric expression `{"measure":{"of":"discarded"}}` reads the physical discard
receipt, separately from resource payment and printed resource icon counts.
Synthetic cost cases cover one, two and three double-resource cards; a compiled
icon-count substitution fails all three. This binding does not itself provide
Shield Toss's target selection or per-enemy attack response instances.

`AttackTriggerBindingTests` and `MultiTargetAttackOccurrenceTests` exercise a
synthetic multi-recipient occurrence contract. Targeted responses receive one
incarnation-bound fact per matching enemy; untargeted attack responses retain one
instance. Attack/defeat and attack/damage clauses correlate the same recipient.
A second-enemy-first response can suspend for a choice without losing its target,
and repeated read-only queries preserve subsequent results. Four compiled
negative controls cover lost continuation keys, stale incarnations, cross-target
defeat correlation and repeating whole-attack responses. Eight existing Core/RoRS
journals replay 214 decisions without divergence; those simulator journals do
not record RNG counts, so that replay is not an RNG audit. This contract is not
yet published by the actual multi-target power/batch path, nor is it full Shield
Toss acceptance. `OccurrenceResolutions` owns ability/card status transitions;
`Occurrence` retains its read-only serialized resolution array and ignores the
new lifecycle owner during serialization. This decomposition removes its former
large-class baseline exception. Exact revisions and suite counts are in Plane.

MARVEL-635 retains a labelled attack's aftermath while retaliation damage resolves
an interrupt choice. Eight synthetic real-game cases compare queried and unqueried
continuations, including two recipients, repeated damage to one enemy, ranged,
prevention and accepted damage. State, events, pending work and RNG remain paired;
attack modifiers are consumed once and the containing effect runs only after the
last retaliation. Compiled skip-wait and duplicate-recipient mutants fail. Removing
only the caller's early return survives because the suspended cast independently
prevents outer advancement and the scheduled capture already retains its power
state; that mutation is equivalent for this completion boundary. Eight old journals
still replay 214 decisions without divergence (not an RNG audit). This is a shared
synthetic capability checkpoint, not Shield Toss publication or pack acceptance.
The separate stale-recipient, response-window, save-continuation and integrated
multi-villain acceptance work remains open in the linked prerequisites.

The explicit `simultaneous: 1` attack-damage marker connects the interpreter to
the shared damage barrier. Real-game synthetic tests prove all recipient damage
is visible in the first When Defeated choice, one response per attacked enemy,
one whole-attack response, and damage-only responses excluding a Tough recipient.
The actual scheduled power occurrence is retained separately from the containing
ability origin. Compiled sequential-route and Tough-as-damaged mutants fail.
The default ordinary damage path is preserved; multi-target choice, Guard,
discard-receipt cardinality and Shield Toss cost composition remain unfinished.

Count-only hand-discard admission binds candidate receipt sizes for Any, UpTo and
Exact costs and correlates the same count with independent event resources. It
uses the existing memoized payment search rather than enumerating physical hand
subsets. Explicit selections bind their actual cards; exact-one receipt queries
retain printed icon/trait semantics. Variable multi-card receipt queries that
read physical traits/icons or recover physical discarded cards raise explicitly.
Eleven focused cases include bounds, an unchanged-state rejected real-game choice
followed by a valid play, and unsupported physical-receipt refusal. Dropping the
receipt-count/payment correlation is killed by Any and UpTo negative controls.
This does not settle MARVEL-633's intervening resource-ability discard authority.

An explicit aggregate card-attack invocation validates all distinct recipients
against the same pre-attack board before scheduling its interpreter continuation.
Eight focused rules cases cover Guard in either target order, duplicate targets,
non-enemy secondary targets, aggregate contract errors and one scheduled attack.
Compiled duplicate and secondary-eligibility mutants fail; all 991 Rules tests
pass. The default single-target invocation is unchanged. This contract does not
yet connect an authored multi-target choice or establish Shield Toss acceptance.

The target-count design follows rr:choose-game-element.3: choose as many legal
targets as available, up to the specified number. An X larger than the available
enemy count does not itself make initiation illegal. Guard still excludes the
villain from the simultaneous selection, and targets must be distinct.

Counted attack selection now connects the physical discard receipt to one
engine-owned target prompt and the simultaneous damage body. Fourteen focused
cases cover distinct targets, fewer available enemies than X, Guard, separate
event resources, stun after costs, unsupported DSL shapes, query purity and a
legal synthetic discard/reentry interrupt. Checkpoint 4732eb97 refused the
absent-recipient completion case before damage; the subsequent completion evidence
below replaces that refusal. Counted
bodies are restricted to one simultaneous constant-damage instruction over
powerTargets, with a constant or physical receipt count. Arbitrary dynamic counts
and compound bodies raise during lowering.

Compiled uncapped-cardinality and omitted-incarnation-validation mutants fail
three and one cases respectively. All 2,687 Content tests pass and eight old
journals replay 214 decisions without divergence (not an RNG audit). No authored
Captain cards or setup are added by this interpreter checkpoint. MARVEL-633's
adverse cost continuation and MARVEL-635's forced aftermath ordering remain open.

Counted selection captures each original public recipient before attack interrupts.
Completion retains those facts when a recipient leaves play, assigns zero Taken
to absent recipients, and correlates remaining damage results by physical card.
A reentered copy cannot take the old attack's damage, receive its target-bound
status response, or retaliate for it. Six real Game.Resolve cases place Whiplash
first/last, remove every recipient, and interrupt either the attack or damage.
They verify per-recipient versus whole-attack responses, damaged-only eligibility,
and no retaliation from the new copy. A seventh case advances Zola I to II,
resolves the authored Test Subjects search, and verifies the surviving villain's
retaliation after its stage continuation.

Compiled lost-binding, stale-retaliation and cross-recipient-result mutants fail
three, three and four cases respectively. A proposed special villain exception
survived its stage control because departure retains incarnation until reentry;
the unnecessary exception was removed. The shared stage-retaliation procedure
already supplies the required behavior. All 2,693 Content tests pass; eight old
journals replay 214 decisions without divergence (not an RNG audit). No accepted
pack or replay schema change follows from this interpreter checkpoint.

No pack starter, complete game, native journey, upgrade fixture, cross-platform
certification or independent acceptance has passed. Product admission remains
closed while this work proceeds.


### MARVEL-628 private inspection foundation

The typed `inspectEncounterTop` instruction opens one private acknowledgement
for ordered encounter tops, retains the looked-at treachery count in the existing
resolution result map, and leaves the deck unchanged. The View grants those
context faces only for an explicitly exposed CardLook prompt and only to its
acting seat. The native gallery uses the ordered context cards and one Done
commitment rather than treating every inspected card as a separate choice.
Eight focused View cases cover empty/short/full decks, zero/multiple treacheries,
ordered identities, other-seat privacy, acknowledgement revocation and both
exposure guards. The View suite passed 325 cases before two additional guard
controls; Content passed 2,857. Four compiled mutations (reverse order omitted,
wrong counted type, missing private faces, broadened exposure kind) were killed.
Four Godot candidate tests passed; native usability and replay acceptance remain.

Combined-pack inspection selects `EncounterRouting.Deck(world)`. Four Wrecking
cases cover both seats and active Wrecker/Bulldozer groups, with an unrelated
ordinary deck as a negative control. They prove private ordered faces, no foreign
deck leakage, acknowledgement revocation, retained count and no offer when only
the active deck is empty. Twelve inspection controls, all 336 View cases and all
3,210 Content cases pass in the topology integration branch. No Falcon authored
row or product admission is included in this foundation.

## Authored pack work in progress

The follow-on draft interprets nine faces: Captain America, Steve Rogers, Agent
13, Fearless Determination, Heroic Strike, Shield Block, Steve's Apartment,
Captain America's Shield and Super-Soldier Serum. These rows are research
implementations, not a complete playable pack.

Prepared card-execution scenes exercise the actual authored interpreter and
Game decisions for readying costs and round limits, first-ally accounting across
form changes, setup searches and unconditional shuffling, optional Agent 13
responses, temporary THW bonuses, resource generation, healing and draw.
Heroic Strike's declared payment controls distinguish physical, mental and wild
allocation, and prove that Tough prevention does not suppress its separate stun.
Shield Block's real enemy-attack path prevents damage, exhausts the named Shield,
leaves the identity ready and permits the Shield's retaliation after zero damage.
Its nonattack tests explicitly supply the imminent-damage occurrence; they prove
window eligibility and prevention in either form, not a complete encounter
transcript. Cost controls reject missing, exhausted, foreign and wrongly named
upgrades.

MARVEL-645 adds an explicit runtime product policy independent of authored
interpretations. Partial and unknown products remain unavailable to executable
discovery, deck assessment, quantities and game creation, while their printed
research cards remain browseable with runtime support false. Product-owned
research recipes are excluded; references from retained Core recipes still fail
validation. The authored-book gate names only these nine additional research
faces. This boundary does not establish Captain America's completeness or
acceptance.

Verification for the nine-face checkpoint: 35 focused Captain cases and the full
2,782-case Content suite pass. Fourteen compiled authored-data mutations are
caught: ready cost, round limit, first-ally amount, missing setup shuffle, Shield
DEF, Serum resource type, THW expiry, apartment healing, Agent 13 forced timing,
Heroic Strike damage and payment type, and Shield Block form, cost and prevention.
This covers the named observations above, not every per-face obligation.

The separate admission checkpoint `4ac8d021` passes 397 Server tests, including
full prior-history upgrade controls. Four compiled admission bypasses are caught:
all authored faces playable, unknown products accepted, incomplete RoRS accepted,
and retained-recipe validation omitted. The solution builds without warnings;
eight immutable predecessor Core/RoRS journals replay 214 decisions without
divergence (not an RNG audit). Independent review found no admission-boundary
blocker. These additive research rows introduce no new replay contract beyond the
separately reviewed v21 attack-completion baseline.

## Helmet defeat replacement (MARVEL-646)

The tenth research face, 03008, uses a typed positive hit-point assignment.
Excess lethal damage does not change the result: damage 11 or 20 against a
maximum of 11 becomes damage 10, leaving one hit point. The optional interrupt
names Captain America; it does not rescue Steve Rogers or another hero. The
Helmet discards only after the assignment changes the dial in full.

Focused evidence covers modified maxima, loss of a maximum modifier causing
defeat, declining the interrupt, and a real enemy-attack continuation through
Helmet discard and Shield retaliation. Repeated offer queries preserve digest,
RNG and pending work; their completed event stream matches an unprobed control.
A synthetic labelled attack verifies that setting a villain to one hit point
changes subsequent lethal-stage prediction: an unprojected successor-health
read is refused before exhaustion. The ordinary admission and structure-entry
boundaries share explicit shape validation. Absolute assignments inside repeated
frames remain unsupported instead of being treated as additive damage transfers.

This is card/mechanic evidence, not complete pack, starter-deck or native-client
acceptance. MARVEL-629 and MARVEL-633 remain required blockers.

The checkpoint passes 21 focused Content cases, seven Rules arithmetic cases,
all 2,803 Content tests, all 1,010 Rules tests and 129 architecture tests. The
solution builds with zero warnings/errors, and eight immutable predecessor
Core/RoRS journals replay 214 decisions exactly (not an independent RNG audit).
Eleven compiled mutants are caught: heal-one substitution, wrong maximum, lost
completion, ignored repeated-frame refusal, omitted power/area assignment,
unchanged assignment counted as full, missing maximum validation, forced timing,
wrong character and premature discard. Independent source review found no
blocking finding within this bounded mechanic scope. Evidence-producing entry
methods now have their own owner; the prior admission class shrinks from 425 to
398 lines without relaxing its debt gate.

## Reprinted faces

Nine further research interpretations cover Hawkeye (03012), Make the Call
(03016), The Power of Leadership (03018), Mockingbird (03020), Energy/Genius/
Strength (03021–03023), Avengers Tower (03024) and Hydra Soldier (03029).
Each face's canonical printed text matches its existing Core or RoRS printing;
the Captain version of Hydra Soldier retains its distinct nemesis metadata.

Existing lifecycle, payment and Tower controls run against both printings.
They distinguish four arrows from Uses, arrow payment and damage, foreign ally
ownership versus control, resource doubling for the chosen ally, conditional
ally limits, cross-player discounts and phase expiry. The Hydra Soldier control
supplies its defeat occurrence and proves encounter-card recipient attribution;
it is not a complete nemesis reveal/defeat journey. Additional game-decision
tests play Mockingbird, decline or choose a villain/another player's minion,
and verify that only the chosen enemy is stunned. The three double resources
pay for a support, and Leadership's doubled output is excluded for Basic cards.

These additions remain behind the closed product gate. Complete deck limits,
nemesis setup, starter composition and client journeys are still pack acceptance
obligations, not conclusions from these bounded card tests.

Verification: 49 focused cases and all 2,820 Content tests pass. Eight executable
authored mutations are caught: arrow count, arrow damage, Uses, resource aspect,
forced Mockingbird timing, encounter-card recipient, Tower reduction amount and
Tower exhaustion target. Independent review verified the canonical text matches,
the interpreted rows, the counter pool and the tests without finding a blocker.

## Enhanced Awareness

03034 uses the existing resource-ability and Uses contracts: three mental
counters on entry, hero-only exhaustion plus one counter for one mental resource.
Actual game decisions play the upgrade and pay for a support with it. The last
counter discards the upgrade while its committed resource still pays for the
support. Alter-ego, exhausted and foreign-controlled copies are excluded; these
availability checks preserve digest and RNG, without claiming the stronger
paired pending-work/event-stream purity evidence used for Helmet above.

Six focused cases distinguish those outcomes. Six executable authored mutations
are caught: two starting counters, missing Uses, unrestricted form, wrong
exhaustion target, physical output and a two-counter cost. Independent source
review found no blocker. The full Content suite passes 2,826 cases. This
twentieth research face does not open the pack.

## Squirrel Girl and Enraged

03013's optional entry response damages every enemy, including minions engaged
with other players. Actual play decisions distinguish declining the response,
Tough prevention, nonattack damage despite Stunned and Retaliate, and lethal
damage followed by each defeated Hydra Soldier dealing its engaged player an
encounter card. 03031 attaches to an ally across player areas, rejects a second
copy on the same ally, and grants +2 ATK and one additional attack consequential
damage. Thwart and its consequential damage remain unchanged; discarding the
attachment removes both modifiers. The existing registered attack consequential
damage field is admitted as a continuous modifier; no state field is added.

Seven focused cases and all 2,834 Content cases pass. Six executable authored
mutants are caught: Squirrel Girl's damage, recipient set and optional timing;
Enraged's attack bonus, consequential bonus and cross-player attachment scope.
These two research interpretations keep the runtime product admission gate
closed. They do not establish complete pack setup or native-client acceptance.

Independent source review of cce68429 found no blocking issue in the two card
interpretations, modifier admission or their bounded tests.

## Selected exhaustion receipts (MARVEL-656)

The Strength in Numbers prerequisite exposes the retained `exhaustChosen`
receipt as a numeric binding. Admission considers legal physical selections
without exhausting their members, and the resolved count survives later card
departure. Five synthetic contract cases distinguish one/two/three paid cards,
preexisting and foreign exhaustion, positive-effect admission and departure.
Four compiled mutants are caught: zero count, omitted admission receipt, lost
payment receipt and incorrectly unstable count. The admission mutant initially
survived the draw-only cases; a positive-damage admission control now kills it.
The restored full Content suite passes 2,839 cases. Actual 03017 authored
integration, interrupted/replayed execution and native cost-selection evidence
remain required before MARVEL-656 or the pack can be accepted.

Independent source review of 4f8acd51 found no blocking issue within that
receipt-count contract and its bounded evidence.

## Current identity trait prerequisites (MARVEL-658)

A regression first reproduced Honorary Avenger being offered while Carol
Danvers lacked the required Avenger trait. The content facts now expose an
explicit printed identity-trait prerequisite, and ordinary play legality checks
the acting identity's current effective traits. Four local-book game cases cover
hero, alter-ego, granted and lost traits, with cross-player attachment when
legal. Three compiled mutants are caught: unrestricted play, checking both
identity faces, and ignoring granted/lost traits. The restored full Content
suite passes 2,843 cases. This does not yet add the authored product row or
complete the remaining card, restart and native-client evidence for MARVEL-658.

Independent review found no blocker in that bounded prerequisite. Form-only
printed restriction parsing now shares its cohesive reader, keeping CardCatalog
below the source-layout debt threshold; all 23 focused form/trait cases pass.

## Strength in Numbers, Honorary Avenger, Hit Squad and Followed

03017 and 03025 now use the authored book. Actual Strength in Numbers decisions
in both forms exhaust one/two/three selected allies before drawing; no ready
ally offers no event. Empty, duplicate, foreign and self selections reject
without changing card state. Honorary Avenger attaches to another player's
alter-ego, grants health and trait, excludes a second copy and removes both
modifiers when discarded.

03032's optional interruption occurs while the defeated side scheme and its
attachment are still in play. Declining deals no damage; choosing a villain
deals four damage before both cards leave play. 03027's reveal checks both
possible first players, each player's distinct discarded boost icons, Tough,
and a boost star that neither counts nor resolves its ability.

Hit Squad required MARVEL-660: an explicit `eachPlayer` player-order mode.
Generic each-player effects retain their first-player ordering choice; printed
player order uses the existing continuation frames directly. An audit of
currently authored canonical text found no other explicit player-order clause.

Eighteen focused cases and all 2,857 Content cases pass. Eight executable
authored mutants are caught (Strength count/form, Honorary health/trait,
Followed damage/timing, Hit Squad order/icons), plus a compiled mutant omitting
ordered scheduling. These are 26 research faces; the nine remaining faces,
whole-pack setup/games, restart evidence and native acceptance still block
runtime admission.


### MARVEL-628 private inspection foundation

The typed `inspectEncounterTop` instruction opens one private acknowledgement
for ordered encounter tops, retains the looked-at treachery count in the existing
resolution result map, and leaves the deck unchanged. The View grants those
context faces only for an explicitly exposed CardLook prompt and only to its
acting seat. The native gallery uses the ordered context cards and one Done
commitment rather than treating every inspected card as a separate choice.
Eight focused View cases cover empty/short/full decks, zero/multiple treacheries,
ordered identities, other-seat privacy, acknowledgement revocation and both
exposure guards. The View suite passed 325 cases before two additional guard
controls; Content passed 2,857. Four compiled mutations (reverse order omitted,
wrong counted type, missing private faces, broadened exposure kind) were killed.
Four Godot candidate tests passed; native usability and replay acceptance remain.

The integrated inspection owner uses `EncounterRouting.Deck(world)`.
Wrecking encounter inspection controls verify the active group and private-face
revocation; ordinary-deck tests alone do not establish that compatibility.
No Falcon authored row or product admission is included in this foundation.


### MARVEL-628 additional basic attack cost foundation

`BasicAttackCosts` owns a positive, derived `attack_hand_discard_cost` modifier,
hand-card affordability and a suspended exact-card choice. Discard and ordinary
exhaustion commit together before Stun cancellation; a granted no-exhaust attack
still pays the discard. The new cost operation carries physical source identity,
incarnation, controller, target and fixed count through the pending decision.
The basic offer describes the additional cost and omits unaffordable attacks.
This is a constant modifier interpreted by the ordinary grant DSL, not a printed
card-name branch, a new registered state field or a separate persistence format.

Eight focused cases passed, including both identity forms, Stun, zero-target
Stun, no-exhaust permission, empty hand, unaffected thwart and invalid-choice
atomicity. Four compiled mutants were killed: omitted cost, omitted hand discard,
omitted exhaustion and free Stunned attacks. Two EngineHost tests saved/restarted
the actual pending cost, compared exact prompts and digests, continued against an
uninterrupted control and verified other-seat hand redaction. Their deterministic
fixture grants a synthetic cost to a Core ally; they do not claim pack setup.
The full Content suite passed 2,865 after correcting a regression uncovered by
its existing scenario-owned-character control: a zero additional cost needs no
player controller lookup. The source review found no bounded cost-path blocker.
Actual Wonder Man row, native interaction and full-pack acceptance remain open.


### MARVEL-628 Shield Toss, Falcon and Wonder Man

The actual 03006, 03011 and 03014 rows bring the research book to 29 of 35
faces. Shield Toss pays selected hand discards and returns the controlled Shield
before its counted attack; tests cover one through four discards, too few enemy
targets, Stun, alter-ego, missing Shield and a Shield controlled by another seat.
Falcon privately inspects the ordered top three and retains its treachery count;
three bounded conditional choices allow each removal to choose a different
scheme without admitting a hidden-result-dependent loop. Zero through three
treacheries and declining the response are exercised. MARVEL-662 records this
admission boundary and its bounded authored resolution. Wonder Man's actual row
now drives all eight additional-basic-attack-cost cases.

The full Content suite passes 2,878 cases. Seven executable authored mutants
were killed: Shield damage/count/returned title, Falcon inspection size/removal
amount/third threshold, and Wonder Man's additional-cost amount. Independent
bounded source review found no blocker and prompted the foreign Shield control.
Wrecking's integration commit 0482297f supplies active-deck inspection routing
and four topology/privacy controls; it must survive combined integration.
Avengers Assemble, Quinjet, Man Out of Time, Baron Zemo, Hail Hydra and Expert
Defense remain unauthored. Full-pack games, native use, pack-specific restart
and quantity authority still block admission.


### MARVEL-663 Avengers Assemble live recipients

03015 is the thirtieth research face. Its controlled Avenger readying is separate
from a data-backed, all-player live Avenger character bonus. The ATK/THW set
uses current effective traits, includes later entrants, drops departed cards,
and expires at phase end. Only positive constant combat modifiers are admitted;
duplicate fields and unsupported fields raise. Trait evaluation filters trait
loss effects before consulting their affected sets, avoiding recursion through
an unrelated combat bonus. No new registered state field is added.

Eight focused cases and 2,886 Content cases pass. Tests cover actual payment,
hero form, ready and exhausted recipients, foreign bonus without foreign readying,
max across copies, later entry, effective trait gain/loss, departure, non-character
exclusion and expiry. Eight authored/compiled mutants are killed. The initial
max-two mutant survived because the all-ready board also rejected the second
play. A new all-ready initial-board test reproduced that real admission gap;
the live bonus now supplies a current valid recipient, and the max mutant fails.
Independent bounded review found no scope blocker and prompted duplicate-field
rejection. The controlled-character scope was cohesively extracted to keep
complexity within the existing limit. Native and saved whole-pack journeys are
still required; the product gate remains closed.


### MARVEL-665 Quinjet and player-turn beginnings

03019 is the thirty-first research face. An observed player-turn-beginning
occurrence now runs before first-turn, subsequent-seat and next-round actions.
Observation is declarative from current in-play authored faces, not optional
ability eligibility. Unobserved empty occurrences are omitted to preserve
existing Core/Rise replay identity. The new phase-transition enum member is
appended; no game-state or session-save field is added.

Quinjet's optional response places one time counter only on its controller's
turn. Its action selects an Avenger ally by printed cost, puts it into play,
resolves ally-limit and entry-response windows, then discards Quinjet. The
synchronous physical entry retains Full completion through suspension; an
unavailable entry retains None. Card choices now reject a conditional chain
with no reachable branch. This preserves existing target classification and
does not predict arbitrary effect completion. A synthetic preview test for an
unavailable no-op choice now asserts rejection; all five reachable preview
cases remain. Both shallow and nested missing-branch controls pass.

Fourteen actual-card cases cover both seats/forms, optional accept/decline,
round transition, exact/below cost, reduction independence, uniqueness,
non-Avenger/foreign hand exclusion, ally limit and entry responses. Two
EngineHost tests save and reopen the actual pending beginning response, compare
exact prompts/save bytes/digests and accept or decline against an uninterrupted
control. Six authored/compiled mutants are killed (observer, conditional filter,
entry completion, next-round scheduling, counter amount, printed-cost bound).
Content passed 2,900 cases before the additional nested control; final focused
card/conditional/group-thwart controls pass 18. Whole-pack native acceptance,
remaining four faces and pack-level replay are still open.

### MARVEL-670 selected hand discard

Man Out of Time's remaining implementation uses one exact dynamic hand selection,
with half the current hand rounded down. An off-book actual-face draft exercises
both printed options while the shared ability book is owned by Wrecking Crew.
Ten cases cover hand sizes zero through five across both seats, non-leading
chosen cards, foreign/empty/duplicate rejection without state mutation, optional
form change and ready Steve Rogers removal. Resource-icon discards share the
validated physical commit command while retaining their own selection policy.
Full Content passes 2,911 cases. Three mutations are killed: zero discard count
(four failures), foreign-seat candidates (four), and wrong rounding divisor
(five). Canonical row, restart/privacy and full-pack acceptance remain required.

### Man Out of Time and Hail Hydra canonical rows

03026 and 03030 bring the authored research set to 33 of 35 faces. Man Out of
Time now uses the canonical book in its ten execution controls. Hail Hydra has
identical printed text to 04057/04147; its own face passes six additional cases
for normal and canceled attacks, both heroes and alter-egos, empty search pool,
and another player's defense changing the attacked-player receipt. Two authored
mutants are killed: absent attacking trait (three failures) and wrong attack
receipt threshold (four). Full Content passes 2,917 cases.

The prepared Man Out of Time EngineHost test saves at the exact two-card hand
selection, verifies foreign-view privacy, reopens with identical prompt and save
bytes, and resolves against an uninterrupted digest control. Its sequence-owned
initial decision reproduced MARVEL-655's save_failed bug. The independently
reviewed initial-history fix is a required dependency; its integration retains
replay contract 22 and protocol contract 37. This is prepared-scene acceptance, not a claim of
native whole-pack readiness. Baron Zemo, Expert Defense and pack-level acceptance
remain open; the product gate stays closed.


### Baron Zemo identity thwart prohibition

03028 brings the research book to 34 of 35 faces. Its live engaged-identity
modifier prevents basic and labeled event thwarts before costs or Confused
cancellation. Allies and nonthwart threat removal remain legal. Re-engagement,
departure and a blank minion profile immediately change the prohibition. The
engine owns the derived `thwart_prohibited` modifier; no registered state field
or product admission is added. Printed Quickstrike uses the existing keyword
path. Four actual reveal transcripts cover both players in hero and alter-ego
form: only the engaged hero is offered defense and takes the printed three
damage when defense is declined. The engaged identity restriction is active
after entry in either form. Disabling Quickstrike kills both hero cases; the
restored nine Zemo cases pass.

Five focused cases pass. Two executable authored mutants (zero prohibition and
allies instead of the identity) each fail four of those five cases. Expert Defense
03033 remains unauthored: MARVEL-649 requires an actual committed-defense
occurrence for both basic and defense-labeled hero defenses under current RR1.8.
The existing preselection declaration window cannot satisfy that timing. Pack
setup, restart and native acceptance remain separate obligations.


### Integrated starter recipe and restart evidence

The research setup recipe now preserves the divider's exact 15 signature and
25 customization cards, the obligation and all five nemesis cards. It is
fingerprinted and adjudicated outside the Core behavioral corpus. Tests check
each printed quantity, deck legality, and continued exclusion from runtime
admission even with every face supplied as authored. Removing a Heroic Strike
copy kills the quantity control.

Man Out of Time's restart control also compares the final journal's exact event
sequence and RNG consumption against uninterrupted resolution. The combined
Content suite passes 2,924 cases and Rules passes 1,010 cases. Expert Defense
and whole-pack native/replay acceptance remain required before admission.

Full Server regression passes 408 cases, including the Man Out of Time restart
control. The integrated commit passes all 66 architecture policy tests plus
complexity and file-size pre-commit gates.


### Current encounter integration

The canonical 03026, 03028 and 03030 rows and printed starter recipe are integrated
with all nineteen Wrecking Crew recipes and the current ability book retained.
The temporary Man Out of Time draft is removed. The StateFieldCatalog retains
the independent villain restriction, basic-attack discard cost and identity
thwart prohibition modifiers. Offline catalog generation adds only the new
Captain America setup authority; existing fingerprints remain unchanged.

On Windows, 170 focused Content card/setup/ability-gate cases pass. The prepared
Man Out of Time restart control initially reproduced `save_failed` before the
discard prompt and requires the separately reviewed initial-history dependency.
This scope does not admit the pack or implement Expert Defense.

With that dependency present, seven focused Server restart/initial-history cases
and 25 authority-catalog cases pass. The behavior generator `check` passes.
The source packet retains its earlier mutant evidence; these integration runs
do not claim a new mutation campaign, Linux verification or native acceptance.
### MARVEL-649 committed defense candidate

Expert Defense 03033 is authored, bringing research coverage to all 35 faces.
The distinct hero-defense occurrence covers basic commitment, envelope and
nested defense labels, and card-declared defense. The original basic and
labeled-body reproductions failed before implementation. Extending the latter
to declaration exposed a missing explicit procedure-scheduled result; that path
now pauses before the next effect too.

Actual-card controls distinguish +3 DEF, stacked copies, event discard and
attack-end expiry. Multiplayer controls distinguish foreign identity ownership
and ally defense from the defending hero. Context controls distinguish physical
incarnations, activation identity, unique repeated occurrences and read-only
context queries. Server tests reopen the committed-defense prompt, accept or
decline it with exact event/RNG/digest equality, reject history edits while its
parent unit remains open, and reopen again at the resulting prompt. These are
prepared-scene controls, not whole-pack native acceptance.

The operation and continuation are internal replay state, reconstructed by the
existing save format. No registered card field or RNG format changes. Unobserved
Core/Rise games do not schedule the new operation. Release build and unit checks
passed before the additional declaration, multiplayer and context controls;
final combined regression and whole-pack acceptance are still required.

The final Content regression passes 2,948 cases. Actual Expert Defense also
resolves during both synthetic defense-label encodings without granting basic
DEF reduction, and a second attack cannot inherit its bonus. A repeated inner
body test establishes the DSL convention that one triggered ability initiates
its defense label once. A bounded independent static review found no confirmed
blocker and raised that repeated-body question; the added control passes.

The queued-occurrence shortcut initially dropped the new operation's captured
roles. The visible defense prompt exposed that defect; hero-defense work now
requires its context-aware occurrence, with a direct regression. Six executable
mutants were rerun from the corrected passing baseline: wrong amount (one
failure), round expiry (two), basic-only timing (two), stale hero incarnation
(one), repeated occurrence id (one), and skipped suspended body (two). Initial
mutation results from the failing baseline are superseded by these reruns.

Pack-level setup-to-ending integration and native acceptance remain in progress;
no whole-pack admission is claimed by these focused results.

### Whole-game integration and MARVEL-672

Eight starter-deck games cover Rhino, Klaw and Ultron in Standard/Expert,
plus two-player Rhino and Crossbones. Each decision is replayed in a second
fresh game with exact prompt, event, information, digest and RNG-word equality.
Every case reaches an ending and exercises paid cards and player attacks.

The original Rhino seed 560 failed during Heroic Strike after stage advancement.
The suspension classifier unnecessarily required a projected stage-entry board
for its bound, immediate follow-up status. That instruction can wait for real
stage settlement without selecting a new recipient or predicting health.
Four actual Heroic Strike controls verify Rhino/Klaw stage entry and physical
versus nonphysical payment; unsafe subsequent damage projections still reject.
Restoring the refusal kills all four new controls. Full Content passes 2,952;
the defense candidate's full Server regression passes 410. These eight games
are integration evidence, not a substitute for native pack acceptance.
### Current committed-defense integration

The committed-defense and bound-status stage-settlement candidates are integrated
on the encounter integration baseline. The scheduler retains both captured
completed-card-effect occurrences and context-dependent hero-defense occurrences.
Required-own-ally admission, attributed ally/support defense and exhausted own-ally
card declaration remain intact. Protocol 37 and engine replay 22 are unchanged.

On Windows, 59 focused Content cases pass for Expert Defense, committed-defense
timing, Heroic Strike stage entry and selected Wrecking Crew controls. Another
12 required-ally/card-declared-defense cases and nine focused Server restart and
initial-history cases pass. All eight starter setup-to-ending games pass with
exact per-decision replay comparison. These are integration results, distinct
from the source packet's full-suite and mutation results above. Independent
review, Linux verification and native pack acceptance remain outstanding; this
change does not admit the pack.


### Complete authored candidate — 2026-10-25

All 35 faces are integrated at `53c9488d`, including Expert Defense and Heroic
Strike's stage-settlement continuation. Independent reviews retain Wrecking Crew
required-ally defense, attributed performers, captured occurrences and exact
receipts. Eight Captain starter games reach an ending with per-decision replay.
Current main is merged at `79362300`; the driver and Markdown-only CI policy are
part of this candidate. Final combined and native checks, complete-product
admission review and owner acceptance remain outstanding.
