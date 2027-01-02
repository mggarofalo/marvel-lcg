# State digest v5

`World.Digest()` serializes the complete internal card state of one game.
`Marvel.Core.Digest.StateDigest` writes and fingerprints the canonical document.

The digest is a deterministic truth format for tests, replay diagnostics and
state comparison. It is not a client API. It includes hidden information and
must never cross the presentation or server boundary.

## Wire status

The digest is a wire format. These choices are fixed:

- version number and top-level shape;
- card allocation order and object ids;
- record key names and key order;
- zone names and suffixes;
- field names and field ordering;
- JSON escaping and whitespace; and
- SHA-256 spelling.

Changing one can invalidate every recorded state and every seeded game that
depends on card allocation. Update this document and the pinned tests before
changing the implementation.

## Document shape

The canonical document is:

```json
{"v":5,"cards":[]}
```

`cards` contains one record for every card object, sorted by ascending `id`.
Nothing is omitted because it is face down, out of play, a rules pseudo-card or
object id zero.

An empty world uses the complete empty document above. It is not the empty
string.

## Card record

Every record has 9 keys, all present and always written in this order:

| Key | Type | Meaning |
|---|---|---|
| `id` | integer | Card object id |
| `card` | string | Printed id of the current face |
| `zone` | string | `DeckType` name, a declared id where the area has one, and an optional suffix |
| `owner` | integer | Current owner/controller field, or `-1` for the scenario |
| `index` | integer | Position in the area’s ordered list |
| `host` | integer | Host card id, or `-1` |
| `face_up` | boolean | Physical face-up state |
| `profile` | object or null | Assigned temporary identity, independent of printed face and zone |
| `fields` | object | Named gameplay state |

Example:

```json
{"id":12,"card":"01001b","zone":"HeroArea","owner":0,"index":0,"host":-1,"face_up":true,"profile":null,"fields":{"ally_limit":3,"is_exhaust":0}}
```

## Temporary identity and compatibility

`profile` is always present. It is null for a printed card identity. An assigned
identity writes keys `id`, `title`, `kind`, `traits`, `base_values` in that order.
The kind is the engine enum spelling, traits retain authored order, and base
values are ordinally sorted integer entries. The printed `card` remains the
physical face under the assignment; `fields` uses the effective identity.
Departure clears the assignment together with damage, exhaustion and counters.
An in-play move preserves it. Profile presence is never inferred from a zone.

Tests pin canonical profile text and compare affected gameplay against the
base under an explicit version/assignment/departure-state policy.

## Version 5

Version 5 has the same document shape, record keys and fields as version 4. It
spells three places differently. Each is a place a Rise of Red Skull insert
defines, which setup data declares, so it writes a declared kind and its id
where version 4 wrote a zone name of its own:

| Place | Version 4 zone | Version 5 zone |
|---|---|---|
| the Experimental Weapons deck (`pack:mc10:experimental-weapons-deck`) | `ExperimentalWeaponsDeck` | `DeclaredDeck:experimental_weapons_deck` |
| the side-scheme deck (`pack:mc10:side-scheme-deck`) | `SideSchemeDeck` | `DeclaredDeck:side_scheme_deck` |
| the side-scheme discard pile | `SideSchemeDiscardPile` | `DeclaredDiscardPile:side_scheme_discard_pile` |

No other byte of a record differs: the same nine keys in the same order, and the
same `id`, `card`, `owner`, `index`, `host`, `face_up`, `profile` and `fields`.
A board that holds no card in one of the three places differs from its version 4
document in the version number alone. The version number changes because the
same board of a Crossbones or Red Skull game would otherwise write two different
documents under one version; that a respelt zone name is a new version is the
engine's choice.

The parser accepts version 5 only. The server advertises `state-digest-v5` in
save compatibility, so a save written under an earlier version is refused as
incompatible before any game is dealt. RNG, physical object ids and ordered
physical card movement keep their contracts.

## Version 4

Version 4 has the same document shape and record keys as version 3. It records
two quantities that version 3 left out:

- an ally's `health`, as remaining hit points, the same quantity an identity,
  minion and villain record; and
- every token or counter key the card holds, beside the keys its kind
  registers.

Under version 3 an ally wrote `health` as zero whether damaged or not, and a
counter of a kind no card registers (`c_` keys, `k_acceleration` on a main
scheme, `k_threat` on a support or ally) changed no byte of the digest. Two
different boards could share a digest.

## Object ids

Each world allocates card ids from zero in deterministic creation order. One
multi-face card has one object id. Ids are never reused within a world.

Setup creation order is specified in [setup-dataset.md](setup-dataset.md). A
change there changes this wire format even when every card ends in the same
area.

## Current face

`card` is the current printed face id, not the original face and not a title.
Changing identity form or advancing a multi-face scheme therefore changes this
field while preserving the object id.

## Zones and indices

`zone` is the ordinal `DeckType` name. The digest does not serialize area object
ids.

```text
zone := DeckTypeName [ ":" id ] [ "/removed" | "/absent" ]
id   := [a-z][a-z0-9_]*
```

An area that setup data declares writes its declared id after its kind, for
example `DeclaredPile:the_collection`. The three kinds are `DeclaredDeck`,
`DeclaredDiscardPile` and `DeclaredPile`, and the id is what tells two declared
areas of one kind apart: without it two boards that differ only in which of two
declared piles holds a card would share a digest. Every other area writes its
kind alone. The grammar and the id's spelling are the engine's choice;
`AreaDeclarations` refuses an id outside it, so an id cannot contain the `:` or
`/` the grammar uses. See [places.md](places.md).

Two suffixes are reserved:

- `/removed` means the card is in that area’s removed list; and
- `/absent` means the card exists in the world but appears in no area list.

`/absent` is an invariant failure made visible. Digest construction emits it
with index `-1` instead of throwing and hiding the board that needs diagnosis.

`index` is zero-based within the selected ordinary or removed list. Recording
every index makes full deck and discard order observable.

The digest does not serialize play-area membership in game areas. That topology
is covered by direct rule tests and semantic events. Adding it would require a
new digest version, not another field silently appended to v5.

## Ownership and hosts

`owner` preserves the engine’s card ownership/control field. Scenario-owned
cards use `-1`.

Ownership, controller, related player and physical area are separate concepts in
the state model. Do not derive this value from a zone name.

`host` is the object id of the card that owns the current hosted area. It is
`-1` when the area has no host. Attachments and status cards therefore remain
associated with their host even when they carry no other changing field.

## Hidden state

`face_up` labels physical visibility. It does not suppress `card` or `fields`.

This is deliberate. A comparison format that omits hidden truth finds a
divergence only when the hidden card later becomes visible. The digest records
the divergence at the step it occurs.

`Marvel.View` produces a separate visibility-safe descriptor. The server never
serializes this digest.

## Fields

`fields` contains the named state returned by `StateFields.For` for every card in
every zone. An empty object means the card registers no fields. It never means
the digest skipped the card.

Keys use these namespaces:

| Prefix or key | Meaning |
|---|---|
| `is_exhaust` | Ready or exhausted state |
| `t_` | Printed or granted trait |
| `k_` | Token pool |
| `c_` | Counter pool |
| `f_` | Registered form marker |
| unprefixed names | Printed and live rule fields |

Zero-valued registered fields are emitted. Their presence makes the registered
key set part of the contract, so forgetting a field cannot pass because its
current value happened to be zero.

A token or counter key the card holds that its kind does not register is
emitted beside the registered keys with its current count. Once a key has been
placed on a physical card it stays at zero after the count is removed or the
card leaves play, as a registered pool does, so its presence records that the
card has held it. Which keys a kind registers is unchanged; registration still
decides which keys are present before anything is placed.

Damage is not a field of its own. Each character records `health`, its printed
hit points less the damage on it, and never below zero. Damage equal to or past
a character's hit points therefore writes `health` as zero whatever the excess.
That limit is our choice. `rr:damage` reads "If a character has zero or fewer
remaining hit points, it is defeated", so a character in that state is being
defeated, and two boards that differ only in how far past zero it went share a
digest.

Printed constants remain in the digest. Named fields cannot collide by arithmetic
and the constants verify that both state construction and card facts agree.

Field keys are sorted with `StringComparer.Ordinal`. Culture-sensitive sorting
is forbidden.

`StateFields` refuses overlapping providers instead of choosing a winner. Two
sources claiming one field would otherwise make merge order silently decide the
wire value.

## Canonical JSON

`StateDigest.Canonical()` uses `Utf8JsonWriter` with:

```csharp
new JsonWriterOptions
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Indented = false,
}
```

The canonical spelling is the UTF-8 JSON emitted by that writer:

- no whitespace;
- top-level keys `v`, then `cards`;
- card keys in the 9-key table order;
- cards sorted by ascending id;
- fields sorted ordinally;
- decimal integers and lowercase JSON booleans; and
- platform-writer escaping under the relaxed encoder.

Non-ASCII characters remain literal UTF-8 where the writer permits them. JSON
control characters and required quoting use the writer’s exact escapes. No
normalization pass rewrites the output.

`StateDigestTests` pin apostrophes, non-ASCII text, control characters, quotes,
backslashes and Unicode edge cases. A round trip must reproduce the same bytes.

## Parsing and versions

`StateDigest.Parse` accepts version 5 and reconstructs card records. A different
version raises `NotSupportedException`.

Parsing exists for diagnostics and round-trip tests. It does not make alternate
key orders or escape spellings canonical; calling `Canonical()` writes the one
format above.

## Fingerprint

`Fingerprint()` is SHA-256 over the UTF-8 bytes of `Canonical()`, written as
lowercase hexadecimal.

The fingerprint is a compact identifier for the complete state. It does not
replace the canonical document when a mismatch needs a card-by-card explanation.

## Comparison

Canonical strings compare by byte equality. On mismatch, parse both documents
and report:

- missing or extra card ids;
- current face, zone, owner, index, host or face-up differences; and
- missing, extra or changed named fields.

Never ignore a mismatch by default. Any accepted difference must be an explicit,
named comparison policy outside the digest format.

## Validation

Doctor Strange's nonpublic Invocation lifecycle uses the existing
`AdditionalDeck` and `AdditionalDiscardPile` zone spellings. Each belongs to
the identity's player, and each physical Invocation retains that player as its
`owner`. The draw pile is facedown through every mulligan; during play only its
top is faceup. The discard is faceup. These choices use the existing record
fields and add no zones, fields, allocation changes or areas to ordinary Core
games. The typed binding is reconstructed by setup, rather than serialized as
a new digest field. Complete public setup, replay/save admission and
visibility-safe Invocation projections remain outside this foundation.

A game whose setup data declares an area uses the three declared kinds with the
`Kind:id` grammar of "Zones and indices". They add no key: a game that brings no
declared area creates none of these areas. A declared deck is concealed; a
declared discard pile and a declared pile are face up. Rise of Red Skull's
separate piles are declared areas: `DeclaredDeck:experimental_weapons_deck` for
Crossbones, and `DeclaredDeck:side_scheme_deck` with
`DeclaredDiscardPile:side_scheme_discard_pile` for Red Skull. The ids are setup
data (`datasets/setup/setup.json`); the engine holds none of them.

Campaign-tracked cards additionally register `campaign_role` (TECH=1,
Condition=2, rescued ally=3, obligation=4), `campaign_seat`,
`campaign_removed`, `campaign_rescued`, and `campaign_assigned`. The last three
are numeric booleans. These engine-chosen fields remain present at zero and
outside play. Saved campaign setup and the pinned content composition determine
the mapping from physical object ids to persistent campaign keys. Ordinary
cards register none of these fields; a generic token dictionary is not a
substitute for registered campaign state.

Campaign Experimental Weapons additionally register `campaign_entered_play`
(0 or 1). It records actual entry, remains set after departure, and is not set
by revealing or boosting alone. This is the cumulative fact required by
Crossbones' campaign victory instruction; emptying the Experimental Weapons deck does not
establish that an attachment entered play.

The digest tests hold:

- exact empty and populated canonical strings;
- fixed record and field ordering;
- one record for every world card;
- complete zone order, including removed lists;
- face, owner and host changes;
- out-of-play and zero-valued fields;
- strict version handling;
- canonical round trips; and
- SHA-256 fingerprints.

Gameplay tests add board-level invariants. Running the test suite must not create
or update a digest fixture in the repository.

Stored cards use `BeneathCardsArea` when faceup and `BeneathCardsPile` when
facedown. Both are out of play. Their existing `host` field identifies the
in-play card above them; physical `owner` is preserved independently of that
host. These zone spellings and face states are part of the digest contract.

Multi-villain encounter topology registers `encounter_villain` on each physical
encounter card: the object id of its group's initial villain stage, retained in every zone.
Each participating villain registers `active_villain` at both zero and one.
These are engine-chosen field names for the separate encounter decks and single
active counter in `pack:mc03:new-rules`. Membership is reconstructed from pinned
setup rather than inferred from the current zone or current active villain.
An Extreme-mode group has an ordered A/B stage list. The ownership id stays
fixed when A is removed; only its in-play stage can have `active_villain=1`.
Ordinary Core and Rise of Red Skull cards register neither field. Wrecking Crew
public admission additionally requires setup integration, deterministic replay,
save compatibility and visibility-safe projections; these fields alone do not
establish that acceptance.
