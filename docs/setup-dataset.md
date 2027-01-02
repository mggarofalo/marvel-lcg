# The setup dataset

`datasets/setup/setup.json` declares scenario, hero and encounter-set recipes,
and the products that offer them.

`ProductAdmission.Admit` reads the `products` section ([below](#declared-products))
and decides what a host offers: the setup rows some product brings and the faces
some product holds. No product is named in C#. Adding an authored ability or setup
row offers nothing until a product brings or holds it. A declaration that does not
hold together fails the load; it never yields a quietly smaller offer. The same
face set controls discovery, research cards' runtime-support flags, deck
assessment and game creation.

The dataset is authored. Scenario composition and starter-deck contents are
printed in rules inserts, Learn to Play material and product lists rather than
on individual cards. There is no upstream dataset that can generate the same
answer. [`datasets/setup/UPSTREAM.md`](../datasets/setup/UPSTREAM.md) records the
sources, and `SetupDatasetTests` is the dataset gate.

## Supported records

The file has 3 groups of rows, and a `products` section ([below](#declared-products)) saying which of them are offered:

| Group | Offered rows | Declared rows |
|---|---:|---:|
| `campaigns` | 39 scenario and mode rows; the Kang, Brotherhood of Badoon, Nebula and Ronan the Accuser rows, two modes each, are brought by no product | 47 |
| `heroes` | 19 starter decks | 19 |
| `encounter_sets` | 21 fixed and modular sets; Ship Command, Temporal, Anachronauts and Master of Time are brought by no product | 25 |

Ms. Marvel is admitted as a complete integration candidate. Her 40-card starter,
obligation and nemesis set follow the pinned FFG divider in
`datasets/rules-packs/mc05/UPSTREAM.md`. Public setup covers one through four
seats in Core and Rise of Red Skull scenarios, legal custom decks, and a pending
Morphogenetics response across session restart. These checks do not establish
whole-game or native acceptance.

Four Green Goblin modular sets are also declared, and brought by the `gob` product: A Mess of Things contains 02037, 02038, 02039
and two copies of 02040; Goblin Gimmicks contains two copies each of
02033–02036; Power Drain contains one copy each of 02041–02045. Running Interference contains 02046, 02047, 02048 and two copies of 02049.
All four sets require exact physical quantities and modular roles for admission.

Risky Business declares Standard and Expert recipes: eighteen scenario
encounter cards, the selected Norman I/II or II/III stage pair, two physical main
schemes, and Criminal Enterprise/State of Madness set aside as one physical card.
The normal recipe recommends one Goblin Gimmicks modular set (02033–02036, two
copies each). Goblin Gimmicks has authored abilities and composition data.
`RiskyBusinessSetupTests` exercises the production dealer and authored setup
with one chosen Core modular set at one through four players in both modes.
Public factory tests additionally cover both scenarios and modes at one through
four players, legal custom decks and modular replacement in Core, Rise of Red
Skull and both Goblin scenarios. These setup checks do not prove whole-game,
restart or native acceptance.

The scenario rows are Rhino, Klaw and Ultron in Standard and Expert modes. The
hero rows are Spider-Man, Captain Marvel, She-Hulk, Iron Man and Black Panther.
Rise of Red Skull adds Crossbones, Absorbing Man, Taskmaster, Zola and Red Skull
in both modes, plus Hawkeye and Spider-Woman. The encounter rows include Standard,
Expert, five Core modular sets and three Rise of Red Skull modular sets.
Crossbones keeps Legions of Hydra fixed; Taskmaster keeps Hydra Patrol fixed,
as required by their scenario instructions.

Captain America adds an admitted starter deck. Wrecking Crew adds nineteen
scenario recipes: Standard, Expert, Extreme and sixteen Custom A/B combinations.

Names are keys inside their own group. A campaign, hero and encounter set are
different namespaces even when a future product gives them the same display
name.

The complete generated card catalog remains available for printed facts. A card
appearing there does not make its hero, scenario or product a valid setup key.

The server exposes these authored records through protocol setup discovery.
Clients submit the returned keys rather than reading this file or deriving
support from the broader card catalog. Standard and Expert remain separate
campaign records even when a client presents their shared scenario name as one
control.

An optional `setup_mode` explicitly labels a recipe `standard`, `expert`,
`custom`, or `extreme`. Without it, the existing `expert` flag supplies the
ordinary mode. Independent encounter-group recipes may label each group with
`variant`, such as `A`, `B`, or `A → B`. Discovery carries that ordered label
beside the printed villain name and advertises that modular sets are unavailable.
The client selects a complete returned recipe key; it does not construct stages
or infer setup rules from those labels. Metadata alone does not admit a product.

## Dataset shape

A campaign names its main schemes, villain stages, fixed encounter sets,
recommended modular sets, set-aside cards and mode:

```json
{
  "main_scheme": ["01097a,01097b"],
  "villain": ["01094,01095,01096"],
  "encounter_sets": ["standard", "rhino"],
  "modular_sets": ["bomb_scare"],
  "set_aside": [],
  "expert": false
}
```

A hero names its physical identity and faces, obligation, nemesis set, 15 signature cards
and the 25-card customization block from one printed starter deck. An optional
ordered `PlayerDeckRecipe` per seat supplies a complete validated Core deck.
Omitting recipes selects the authored starter defaults. Identities, obligations
and nemesis sets always come from the selected hero record. Each hero declares
`nemesis_set_icon` explicitly; the engine checks that association without
constructing a set name from the identity’s name.

An optional `aspect_rule: "equal_two_aspects"` records Jessica Drew's printed
Double Agent construction instruction (04031b). The engine requires equal totals
for the two chosen aspects, including their signature cards, while allowing the
required signature cards from other aspects. Omission retains ordinary one-aspect
construction. Both explicit recipes and starter substitutions use this rule.

An encounter-set row names its cards in printed composition order and declares
its `role`: `modular`, `standard`, `expert`, `scenario` or `nemesis`. Roles are
authored composition metadata; no card-id or set-name spelling determines them.
The `expert` campaign flag must be a JSON boolean. Recommended
modular sets remain separate from fixed sets so the caller can make the setup
choice the scenario permits.

## Card abilities during setup

### Independent encounter groups

A scenario may declare `encounter_groups`, containing `active_group` (a zero-based
index) and ordered `groups`. Each group contains `stages`, one `scheme` and an
ordered `encounters` array. The scenario's `villain` list must equal the flattened
stage lists. These relationships are explicit authored composition, not inferred
from card names. Missing, duplicate and unknown group fields are rejected.

`ScenarioDealer.Prepare` returns blueprints and an optional `EncounterSetupPlan`.
The rules-owned plan validation requires Wrecking Crew's four groups, fifteen
encounter cards per group, legal component kinds, and either one stage per group
or two for every group. Other encounter sets and caller-selected modular sets
are forbidden. Hero obligations and nemesis sets are excluded before allocation,
as required by `pack:mc03:additional-setup.prepare-encounter-decks`.

The engine chooses this allocation spelling: ordinary player cards, main schemes
and scenario set-aside cards precede complete group blocks in authored order.
Each block contains its stages, paired scheme and encounter cards. Blueprint
binding happens after linked player cards are inserted, so group IDs account for
those insertions without guessing from face names. Each villain deck shuffles in
group order after the player decks, on the one seeded stream. Recipes without
groups retain their ordinary allocation and encounter-card composition.

The group recipe contract does not itself admit a product. Whole-pack card,
setup, client and compatibility acceptance still controls public discovery.

The setup dataset says which cards a product supplies. It does not duplicate
instructions printed on those cards.

Main-scheme and identity setup text is authored as typed `Setup` abilities in
`datasets/abilities/abilities.json`. The dealer creates the declared cards, and
the rules engine resolves those abilities at the applicable Rules Reference
setup step.

This separation keeps product composition in the setup dataset and card behavior
in the ability dataset. A change to printed card text has one executable source.

## Deterministic deal order

`Marvel.Content.Setup.Dealer` creates cards in this order:

1. rules pseudo-cards;
2. each player’s identity, with the alter-ego face first;
3. that identity’s obligation;
4. that identity’s nemesis set;
5. that identity’s signature cards;
6. that player’s selected published customization block;
7. the main-scheme deck;
8. villain stages in printed order;
9. fixed scenario encounter cards; and
10. chosen modular encounter cards.

Player groups are created in seat order. Every player group finishes before the
scenario group begins. Explicit decks replace steps 5 and 6 with the supplied
full recipe order. The engine orients identity faces by their card kind, placing
Alter-Ego first regardless of id spelling.

Creation order is a wire-format choice made by this engine. It allocates card
object ids, so changing it changes `World.Digest()` and every seeded game.

The Rules Reference decides where cards go after creation. The deal moves cards
to those areas, shuffles the player decks and encounter deck with the game’s one
seeded RNG stream, resolves scenario setup abilities, then draws opening hands.
Scenario setup decisions suspend at `GamePhase.ScenarioSetup` and resume through
the same `Game.Resolve` prompt boundary as later decisions; opening hands and
mulligans wait until those effects finish.

## Deck-construction checks

`Marvel.Rules.Setup.DeckConstruction` and `PlayerDeckAdmission` validate engine
deck rules using the supplied structured card facts:

- exactly one identity per player;
- identity-specific cards share the identity set icon;
- obligations and nemesis cards match the selected identity;
- customization cards have an allowed player classification;
- team-up requirements match the identity where applicable;
- full recipes contain exactly their identity’s signature-card quantities;
- full recipes contain 40–50 cards, one aspect plus Basic, and obey copy limits;
- deck size excludes Permanent cards where the rules require it; and
- matching unique cards are rejected at deck and identity selection boundaries.

These checks use structured facts from `datasets/cards/`. They do not parse
printed prose at runtime.

`DatasetGameFactory` admits the complete setup catalog against the executable
ability pool before publishing it and compiles that immutable program once.
Every game receives its own execution state. Research-only card faces cannot
enter a recipe. Recipes are immutable snapshots and are persisted in session
setup so replay reconstructs their exact allocation order. The engine supports
one through four seats. There is no deck editor yet.

## Ownership and placement

A card dealt for a player is not necessarily owned by that player. An obligation
and nemesis set are associated with an identity but remain encounter cards owned
by the scenario.

The state model therefore keeps these concepts separate:

- `Owner` says who owns a card or area;
- `Controller` says who currently controls a card;
- `RelatedPlayer` says which seat a player-shaped area belongs to; and
- `CreationSource` says why setup created the card.

The setup and state tests hold each distinction independently.

## Declared areas

An out-of-play place that a rules insert defines is declared once, in an optional
top-level `areas` object. A scenario row, an encounter set or a hero lists the
ids it brings in an optional `areas` array. The engine side is described in
[places.md](places.md#declared-areas). The shipped file declares the two decks
Rise of Red Skull adds: `experimental_weapons_deck`
(`pack:mc10:experimental-weapons-deck`), which the Crossbones rows bring, and
`side_scheme_deck` with its discard pile (`pack:mc10:side-scheme-deck`), which
the Red Skull rows bring.

```json
"areas": {
  "side_scheme_deck": {
    "name": "side-scheme deck", "article": "the",
    "rule": "pack:mc10:side-scheme-deck",
    "kind": "deck", "scope": "shared",
    "discard_pile": {
      "id": "side_scheme_discard_pile", "name": "side-scheme discard pile", "article": "the",
      "receives": { "type": ["SideScheme"], "owner": "scenario" }
    }
  }
},
"campaigns": { "red_skull": { "areas": ["side_scheme_deck"] } }
```

The schema is the engine's choice. Every key and value is from a closed set, and
this block is parsed strictly: an unknown key or value is an error when the
dataset loads.

| Fact | Required | Values | Means |
|---|---|---|---|
| id (the map key; `discard_pile.id`) | yes | `[a-z][a-z0-9_]*`, unique across all areas and piles | what a card ability writes and the state digest spells |
| `name` | yes | text | the printed name, without a leading lowercase article |
| `article` | no | `"the"` | written before `name` in a sentence; absent when the name carries its own |
| `rule` | yes | an `rr:` or `pack:` id (the parser checks the prefix; `SetupDatasetTests` checks the entry exists) | the vendored entry that defines the place |
| `kind` | yes | `deck`, `pile` | `deck`: ordered, concealed, facedown on entry. `pile`: open, faceup on entry |
| `scope` | yes | `shared`, `identity` | `shared`: one area in the villain's play area. `identity`: one area in the bringing seat's play area |
| `discard_pile` | no, `deck` only | object | a paired pile; an empty deck refills from it without penalty |
| `discard_pile.receives` | yes | at least one of `type` (card types as `datasets/cards/` prints them), `set` (a card set code), `owner: "scenario"` | a discarded card meeting every stated criterion goes to this pile |

An `identity` deck's pile takes only its player's cards, so it cannot state
`owner: "scenario"`. A card type is listed once.

A scenario row or an encounter set may bring only `shared` areas; a hero only
`identity` areas. A declaration nothing brings, and a list naming an id that is
not declared, are errors. Two participants bringing one shared id give one area;
two seats bringing one identity id raise at game creation (`rr:unique-icon.3`
makes that unreachable in a legal game).

`face_up` and `contents` are known keys that are refused as not implemented.
Anything else a place might need — being in play, per-seat visibility, campaign
persistence, a penalty on refill — has no key and is refused as unknown.

A game brings the areas of its scenario row, then of each encounter set in deal
order, then of each seat's hero in seat order.

The ability book is bound to these declarations when the datasets load
(`DatasetGameFactory.Load`): a card row that writes `{"area": id}` for an id this
file does not declare, or in a slot that does not fit the declared kind, refuses
the book. Creating a game then raises if a card dealt into it names an area that
game does not bring. [card-dsl.md](card-dsl.md#declared-areas) describes the word.

## Declared products

What the repository offers is stated once, in a top-level `products` object. A
product says which faces it holds and which setup rows it brings. Nothing is
derived: a face is held because a product lists it or names its pack code, and a
row is brought because a product lists its key.

```json
"products": {
  "cap":         { "name": "Captain America", "packs": ["cap"], "heroes": ["captain_america"] },
  "power_stone": { "name": "Power Stone", "faces": ["16149"], "encounter_sets": ["power_stone"] }
}
```

The schema and its rules are the engine's choice; no rulebook clause says what a
product is. The block is parsed strictly: an unknown key is an error when the
dataset loads. A product has no status, version, dependency or condition.

| Fact | Required | Means |
|---|---|---|
| id (the map key) | yes | `[a-z][a-z0-9_]*`, unique |
| `name` | yes | the printed product name |
| `packs` | no | the product holds every face `datasets/cards/` prints with this pack code |
| `faces` | no | the product holds exactly these faces |
| `heroes`, `campaigns`, `encounter_sets` | no | the keys of the setup rows the product brings |

A product states at least one of `packs` and `faces`. A list that is stated is
not empty and repeats nothing.

`ProductAdmission.Admit` resolves the section against the card catalogue and the
authored ability rows. It returns the rows some product brings, in file order,
and the faces some product holds, and it refuses a declaration that does not
hold together:

- a pack code that prints no card;
- a held face with no card row or no ability row;
- a face held by two products, or a key brought by two;
- a brought key the dataset does not define;
- a brought scenario naming an encounter set no product brings; and
- a brought row naming a face no product holds, or failing the recipe checks and
  trial deals of `SetupCatalogAdmission.Validate`.

A row no product brings is never offered, and a face no product holds is never
playable. That is the whole of how a row is withheld: the Kang, Brotherhood of
Badoon, Ronan the Accuser and Nebula rows and the Ship Command, Temporal,
Anachronauts and Master of Time sets are defined here, every face they name has
an ability row, and no product brings them. There is no "withheld" flag.

The compiled Rise of Red Skull campaign is offered when the products bring every
scenario key its definition names and hold every face it names.

The shipped section declares 23 products. It states what is offered; it is not
evidence that a product is accepted. [scope.md](scope.md) says which products
have complete, verified runtime content and what that evidence is.

`DatasetGameFactory` deals from what `ProductAdmission.Admit` returns.
`SetupProductTests` holds the parser's refusals and each rule above to
declarations written into a copy of the shipped file.

## Content sources

Content can be added beside the shipped datasets without a build. A content
source is one folder in a content root; the shipped datasets are the source
`shipped`. Everything in this section is the engine's choice.

```text
<content root>/
  my_scenario/        the folder's name is the source id
    cards.json        optional: cards, the printed rows of cards the shipped catalogue does not have
    setup.json        optional: any of areas, campaigns, heroes, encounter_sets, products
    abilities.json    optional: cards, and optionally macros, in the shipped row form
```

A source id is a lower-case letter followed by lower-case letters, digits or
`_`, at most 64 characters, and not `shipped`. A source has at least one of the
three files. There is no manifest, version, dependency list or load order. The
standalone server reads a content root named with `--content-root`; it reads
none by default. The desktop's embedded game reads the user's local
application-data `MarvelLCG/Content` folder, or the folder
`MARVEL_CONTENT_DIRECTORY` names ([godot-client.md](godot-client.md)). A content
root is read once, when the host starts.

A source's `setup.json` is a fragment: it has any of the five sections and no
other key. Its rows, areas and products have the shipped shapes and are read as
strictly. Every setup row is strict, in a fragment and in the shipped file: a
scenario, hero or encounter set row with a key the engine does not read is
refused. The one exception is a scenario row's `campaign_log`, which every
shipped row carries as an empty object and nothing reads: it is accepted only
when empty, and stays because each row's reviewed fingerprint in the behavioral
catalog covers it.

**Sources only add.** The shipped datasets and a source share one namespace in
each section, and one namespace of cards, of ability rows and of macros. A
source that defines a card, row, area, product, ability row or macro the shipped
datasets define is refused, as is one whose product holds a face or brings a key a shipped
product does. A source may name shipped content: its rows may name shipped
faces and sets, and its product may bring a shipped setup row no shipped product
brings and hold a shipped face no shipped product holds.

**What a source must hold to.** Each source is checked in the view of the
shipped datasets and itself, holding nothing else:

1. its files parse strictly, and its card rows pass
   [the rules for a source's card rows](#a-sources-card-rows);
2. the merged ability book lowers, and every `{"area": id}` binds to a
   declaration in the merged setup;
3. the merged `products` section passes `ProductAdmission.Admit`: every rule of
   [Declared products](#declared-products), with each brought scenario dealt
   against each hero of the view and each brought hero against each scenario.

Two sources that define, bring or hold the same thing are both refused, whichever
was read first. A source that fails any of this is refused whole and alone, with
its reason; every other source loads and the shipped content is unaffected. A
shipped dataset that fails is still fatal.

The host tells its clients which sources it refused: the setup answer carries
`refused_content`, each folder's name and reason. The answer is bounded (64
folders, 64 characters of name, 240 of reason, one line each) and never carries
the content root's path; a folder or a root the system could not read is
reported as "the folder could not be read", not with the system's message.

Loading proves that faces exist, rows lower, setup validates and areas bind. It
cannot prove that a row means what its card prints, or that play stays inside
the rules the engine has: a row may leave out an ability, and the card then does
less than it says. A rule the engine lacks still raises in play
(`rules_not_implemented`), for any content.

### A source's card rows

A source may print cards the shipped catalogue does not have: a homebrew hero,
or a printing newer than the vendored snapshot. Its `cards.json` is an object
with a `cards` array and no other key. The rows are read from the source's own
folder and are never written under `datasets/`. A row has the shape of a
[shipped card record](card-dataset.md#what-a-record-holds), and
`SourceCardRows` reads it strictly, because it is written by hand and no
generator or `check` gate stands behind it.

| Key | Required | Holds |
|---|---|---|
| `card_id` | yes | The face id: lower-case letters, digits or `_`, starting with a letter or digit, at most 64 characters. It holds no comma, because a card spec joins two faces with one. |
| `name` | yes | The printed title; not empty. |
| `type` | yes | One of the card types the shipped catalogue uses, such as `Hero`, `AlterEgo`, `Ally`, `Event`, `Minion`, `SideScheme`. |
| `pack` | yes | A pack code: a lower-case letter followed by lower-case letters, digits or `_`. A product that names it in `packs` holds every card printed with it. |
| `subname`, `set` | no | The printed subtitle, and the encounter or hero set. Empty when absent. |
| `traits` | no | The printed traits, in capitals as printed: an ability row names a trait by that spelling. |
| `attributes` | no | The printed stats and keywords, as strings, under the attribute names the shipped catalogue uses (`Cost`, `HP`, `ATK`, `Uses`, `Toughness`, `Nemesis`, ...). A name the shipped catalogue never prints is refused, since the engine would never read it. |
| `text_plain`, `text` | no | The text box without and with markup. `text` alone is refused: the engine reads the plain text. |
| `linked_to` | no | The face that brings this linked card. It must be another card of the same source. |
| `stat_annotations` | no | For a stat named in the attribute vocabulary, any of `value` (a non-empty string), `special_star` and `per_player` (booleans). |

Any other key is refused, as is a value of the wrong JSON type.

The engine derives everything else it reads of a card from those fields, as it
does for a shipped row: the keyword list, printed stat presentation, counter
types and maximums, the form keyword and the printed play restrictions, the
nemesis minion of a set, and whether the text box prints a Boost, When Defeated
or When Completed ability. No extractor runs over a source: a keyword the card
prints must be written as its attribute (`"Toughness": "1"`), since the engine
does not read keywords out of a source's text box. Attribute values are not
checked beyond being strings; a value the engine cannot evaluate reads as it
would in a shipped row.

A source's card rows only add, in three ways:

- a `card_id` the shipped catalogue or another source has is refused;
- a `pack` the shipped catalogue or another source prints is refused, so a
  shipped product that holds a pack cannot grow and a printed set cannot gain a
  card (the nemesis minion of a set is read from every card with its pack and
  set);
- `linked_to` may not name a card the source did not bring, so a source cannot
  have its card dealt wherever a shipped card is.

A printed row admits nothing by itself. As for a shipped face, a card is
playable only when a product holds it and it has an ability row, and a product
that holds a face with no ability row refuses the source.

A game that uses a source is dealt from a catalogue of the shipped rows and that
source's; a game that does not is dealt from the shipped catalogue itself. The
deck builder's card pool and card browser show the shipped faces first, then
the faces sources print. A source's card has no entry in the search metadata
(`datasets/cards/search.json`), so a search by pack, faction or release finds
only shipped cards.

**A game sees only its own sources.** A game is dealt from the view of the
shipped datasets and the sources that game uses: the sources whose products
bring its scenario, its heroes or its modular sets, or hold a card of an explicit
deck. A game that uses no source is dealt from the shipped view, which is built
before any source is read, so a source no game uses cannot change a shipped
game. A game may use several sources. They were each loaded beside the shipped
datasets and not beside each other, so a set of sources that does not hold
together is refused when a game first asks for it.

A save names the sources its game used and a fingerprint of each
([session-ledger.md](session-ledger.md#compatibility)), so a source that changes
or goes away refuses only saves of games that used it.

`ContentSourceTests` and `ContentSourceCardTests` hold each rule here to fixture
sources under `tests/Marvel.Server.Tests/Fixtures/Mods/`.

## Dataset gates

`SetupDatasetTests` checks that:

- declared recipes resolve and discovery offers only what the products bring;
- every referenced card face resolves in the generated card catalog;
- ordinary scenarios contain the required Standard or Expert set, while independent encounter groups use their own decks;
- modular recommendations resolve and remain replaceable;
- starter decks satisfy construction rules;
- no group contains duplicate or ambiguous keys;
- the declared products hold together, and the rows no product brings are exactly the twelve withheld ones (`SetupProductTests`);
- every declared area cites a vendored rules entry, its in-sentence name is printed on a card or in that entry, and the set its discard pile receives is one a card prints (`SetupAreaTests` holds the parser's refusals and the gate itself to synthetic declarations); and
- the committed source metadata matches the authored file.

The test suite reads the committed dataset and writes nothing. Unlike a generated
dataset, setup has no regeneration command that can serve as its oracle.

## Unsupported setup

The runtime does not currently accept:

- Heroic, Skirmish or combined modes;
- deck construction outside the admitted executable pool;
- later heroes, scenarios or encounter sets;
- player-side-scheme deck construction;
- challenge or evidence setup; or
- foldable 3-sided identities.

A request that needs one of these surfaces fails at setup or card registration.
It must not produce a partial board.

The Once and Future Kang declares its three modular sets and two scenario
recipes, `kang` and `kang_expert`. Temporal has 11030×3, 11031×2, 11032 and
11033; Anachronauts has 11040–11044, 11045×2 and 11046×2; Master of Time (key
`mot`, the printed set code) has 11047, 11048×2, 11049×2, 11050 and 11051×2.
The pinned MarvelSDB `pack/toafk_encounter.json` supplies the quantities, and
`pack:mc11:adjustable-difficulty` makes each set usable in other scenarios.
No product brings the scenario or the three sets, so they are not offered though
every face is authored. `KangModularSetupTests` and `KangRecipeAdmissionTests`
gate composition and that exclusion.

The recipes follow printed 11007a. Its contents are "Kang (I), each Kang (II),
and Kang (III). Kang and Standard encounter sets. One modular encounter set
(Temporal)." Its setup sets every Kang (II), Kang (III) and Kang's Dominion
aside, so Kang (I) is the only villain in the villain deck (`pack:mc11:setup`),
and removes each player's obligation cards from the game. A recipe records:

- `villain`: Kang (I) alone, 11001 (Expert 11034);
- `schemes`: stages 1, 2 and 4 as the main scheme deck in that order, so 4A
  waits in the deck to hold the Dominions stage 3B places under it (MARVEL-894
  Q13);
- `set_aside`: the four Kang (II) (11002–11005, Expert 11035–11038), Kang (III)
  (11006, Expert 11039), the four double-sided stage-3 schemes and the four
  Kang's Dominion copies. The stage-3 schemes are the pool 2A draws from; neither
  the cards nor the insert place them, and the set-aside area is our reading;
- `encounters`: the other 26 Kang-set cards at their pinned quantities;
- `encounter_sets`: Standard, plus Expert in `kang_expert`; and
- `remove_hero_obligations: true`, so each identity's obligation is dealt into
  the removed-from-game area while every nemesis set is still set aside for
  stage 4B.

`pack:mc11:adjustable-difficulty` defines Expert as replacing "all six villains
in the Kang encounter set with the six villains from the Expert Kang set" and
adding the Expert set; that is the whole difference between the two rows. The
insert recommends Temporal and permits Master of Time or Anachronauts in its
place. Those three modular choices, both modes and one to four players are the
24 recommended combinations; `KangRecipeSetupTests` deals each through the
production dealer.

`remove_hero_obligations` is optional and false when absent; a non-boolean
value is rejected. A removed card still exists in the removed-from-game area,
and cards read it there: 27135 Loose Ends searches that area for your obligation
(ruling 78ee6578c6efb661), and `pack:mc11:adjustable-difficulty` lets modular
sets move between scenarios. The dealer therefore creates each obligation
directly in that area, in its usual allocation position. Creating it there
rather than in the encounter deck and moving it out before the step-10 shuffle
is our choice; the board is the same.

Mutagen Formula declares Standard and Expert recipes with 26 encounter cards,
the selected I/II or II/III villain pair, and two physical double-sided main
schemes. Goblin Gimmicks is the one-module recommendation. Authored setup and
stage-II reveal run through the production dealer at one through four players
in `MutagenFormulaSetupTests`. The complete Green Goblin candidate supplies all
57 printed faces and admits both scenarios and all four modular sets through
the public setup contract. Whole-game, restart and native acceptance remain
separate from these admission and setup checks.

Thor is a complete integration candidate, with all 35 printed faces and an exact
40-card starter: 15 signature, 17 Aggression and 8 Basic. The pinned divider in
`datasets/rules-packs/mc06/UPSTREAM.md` supplies the starter; numbered nemesis
components resolve its quantity discrepancy as two Frost Giants and one Trickster.
`ThorSetupTests` and `PublishedStarterTests` pin composition.
Extra customization cards 06031–06034 are admitted but absent from the starter.
This candidate remains on hold for independent Loki and Hammer Throw preflight
review; setup evidence does not establish whole-game or native acceptance.

Black Widow is admitted as a complete integration candidate. The pinned
authority is `datasets/rules-packs/mc07/UPSTREAM.md`; extra customization cards
08030–08033 are admitted separately from the starter. Public tests cover one
through four seats in Core and Rise of Red Skull, custom-deck ownership, all
four extra cards, and Natasha's pending Preparation-play response across strict
JSON save and a fresh host. Admission and these focused journeys do not
establish complete-game, native or platform acceptance.

Doctor Strange has candidate public admission for all 40 printed faces (09001a/b
and 09002-09039). The pinned mc08 divider in
`datasets/rules-packs/mc08/UPSTREAM.md` supplies 15 signature, 17 Protection and
8 Basic cards, a separate obligation, five nemesis cards and five Invocations.
The typed Invocation recipe has one each of 09032-09036, outside the ordinary
40-card deck. Extra cards 09037-09039 remain outside the starter and enter legal
custom decks at printed copy limits. Discovery now has fourteen heroes, 39
scenario/mode recipes and fifteen encounter sets. Public setup and focused
action evidence are recorded in
`docs/content/doctor-strange-public-admission.md`; complete-game, fresh-host
replay and final combined acceptance belong to the separate MARVEL-838 packet.

Hulk has candidate public admission for all 33 printed faces (10001a/b and
10002–10032). The pinned FFG divider in `datasets/rules-packs/mc09/UPSTREAM.md`
supplies the exact 40-card starter: 15 signature, 17 Aggression and 8 Basic.
Identity, Inner Demons (10025 ×1) and the five-card nemesis set (10026 ×1, 10027
×1, 10028 ×3) are separate. Extras 10029–10032 stay outside the starter and
enter legal custom decks at printed copy limits. Public discovery has fourteen
heroes, 39 scenario/mode recipes and fifteen encounter sets. Focused
setup/admission evidence is recorded in `docs/content/hulk-public-admission.md`;
this candidate does not establish complete-game, native or final combined
acceptance.

Kree Fanatic has candidate public admission as a modular encounter set only. The
pinned seven-page FFG PDF recorded in
`docs/content/research/remaining/ronan-source-pin.md` supplies one copy each of
90001–90003 and two copies each of 90004–90005. Standard and Expert scenario
slots accept its normal modular selection with starter or legal custom player
decks. Recommended defaults remain scenario-owned. Discovery has nineteen
heroes, 39 scenario/mode recipes and twenty encounter sets, eighteen of them
modular. The separate Galaxy’s Most Wanted Ronan scenario remains unsupported.
Focused evidence is in `docs/content/ronan-public-admission.md`; this gate does
not establish complete-game, fresh-host or native acceptance.

The Galaxy’s Most Wanted's Band of Badoon is admitted as a modular set of ten
physical cards: two Badoon Assassin, three Badoon Grunt, one Badoon Lieutenant,
two Badoon Sentry and two Badoon Warlord (16117–16121), the quantities of the
vendored MarvelSDB snapshot. The Brotherhood of Badoon scenario declares
Standard and Expert recipes: Drang (I)/(II) or (II)/(III), Terrestrial Invasion
and Protect the Planet, the Standard (and Expert) and Ship Command sets, the
seven Brotherhood of Badoon encounter cards and the Badoon Ship set aside for
its main scheme's setup. The scenario's faces are not admitted, since the
scenario waits for the withheld Ship Command set, so both recipes name closed
faces and stay outside discovery. Evidence is in
`docs/content/brotherhood-of-badoon.md`.

The Ronan the Accuser scenario declares Standard and Expert recipes: Ronan the
Accuser (I)/(II) or (II)/(III), Interception Imminent and "Take What Is Mine",
the Standard (and Expert), Power Stone and Ship Command sets, the thirteen
remaining Ronan the Accuser encounter cards (two Fanaticism, Cut the Power, two
Pincer Maneuver, Superior Tactics, two Single-Minded Fury, two Kree Physiology and
three "You Stand Accused!", the MarvelSDB quantities) and Kree Militants as the
modular set. The Kree Command Ship and the Universal Weapon are set aside for the
first main scheme's setup. The scenario's faces are not admitted, since it waits
for the withheld Ship Command set, so both recipes name closed faces and stay
outside discovery. Evidence is in `docs/content/ronan-the-accuser.md`.

The Nebula scenario declares Standard and Expert recipes: Nebula (I)/(II) or
(II)/(III), The Art of Evasion and Warp Drive Initiated, the Standard (and
Expert), Power Stone and Ship Command sets, the sixteen remaining Nebula
encounter cards (two Cutthroat Ambition, Evasive Maneuvering, Unyielding
Persistence, two Weapon Mastery, two Wide Stance, two Lethal Intent, two Barrel
Roll, two Combat Ready and two Ruthless, the MarvelSDB quantities) and Space Pirates as the modular
set. Nebula's Ship is set aside for the first main scheme's setup. The scenario's
faces are not admitted, since it waits for the withheld Ship Command set, so both
recipes name closed faces and stay outside discovery. Evidence is in
`docs/content/nebula.md`.

The Galaxy's Most Wanted declares its Ship Command, Power Stone, Galactic
Artifacts, Kree Militants, Menagerie Medley and Space Pirates modular sets
(ruling 408decdf6cd8c4b5) with the MarvelSDB snapshot's physical quantities:
Galactic Artifacts one copy each of 16122–16130; Kree Militants one 16131, three
16132, two 16133 and three 16134; Menagerie Medley four 16135, three 16136 and two
16137; Space Pirates one 16138, four 16139, one 16140 and two 16141. Each set is a product
of its own; `PublishedModularSetTests` holds each recipe to these quantities, in
order, with the modular role.
