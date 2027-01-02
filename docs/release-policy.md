# Release identity, signing and compatibility

Session save schema 8 and campaign save schema 2 replace the three dataset hashes in a save's `compatibility` with `content`, the ordered list of content sources the game was dealt from, each with a SHA-256 of every dataset file it has. Every game is dealt from the `shipped` source, so every save names it, with the same three hashes as before. Schema 7 sessions and schema 1 campaigns are refused like any other schema. It changes no protocol version, replay identity, RNG or state digest; the release manifest's dataset identity is still the three hashes of the shipped datasets.

Protocol 51 adds `refused_content` to the setup answer: the folders of added content the host did not load, each with its folder name and the host's reason, in ordinal order of name. The list holds at most 64 entries, a name at most 64 characters and a reason at most 240, each one line; it never carries the content root's path, and a folder the system could not read is reported in fixed words. A client refuses a setup answer outside those bounds. A host with no content root, or whose every folder loaded, sends an empty list. Protocol 50 peers are rejected before gameplay. It changes no replay identity, session schema, digest or RNG contract.

Protocol 50 adds the declared places a game brings: `declared_areas` on the world, one entry per declared id with its printed name, article, kind (`deck`, `pile`, `discardPile`), owning seat, runtime area id once the area exists, and the id it is paired with; and `declared_id` on an area. A response whose declared areas and areas do not name each other is refused before publication. No admitted product declares an area, so every response of an existing game carries an empty list and a null id. Protocol 49 peers are rejected before gameplay. It changes no replay identity, session schema, digest or RNG contract.

Protocol 49 adds `withdraw`, which lets a table's owner withdraw the pending invitation to one seat without closing the table. The request carries the owner's capability and the `seat` it names; it carries no `expected_revision`, because a seat change leaves the journal a revision versions unchanged. A non-owner is refused with `not_table_owner`, and a seat with no pending invitation, whether redeemed, already withdrawn or never issued, with `invitation_not_pending`. The withdrawal is durable before it is acknowledged, and a withdrawn invitation then attaches nowhere. Every accepted table response to the owner carries `pending_invitations`, the seats whose invitation is still pending, and the owner-only `invitations` operation reads that list alone without a table view; no other seat receives it, and it never names an invitation's secret. Protocol 48 peers are rejected before gameplay. It changes no replay identity, save schema, digest or RNG: a withdrawn invitation simply leaves the stored authorities, as an owner's close already removes every invitation.

Protocol 48 makes `close` carry `expected_revision`, the table revision it was composed for, like every other change to a table: a close without one is `invalid_request`, and one composed for an earlier revision is `stale_close` and leaves the table and the leaving authority as they were. Protocol 47 peers, which send a close without the revision, are rejected before gameplay. A save that may have reached disk is reported as `session_recovery_required` under the existing commit-uncertain disposition, and later requests to that table receive the same answer until a restart reads the save the manifest names; a client therefore keeps its capability and entry claim. It changes no replay identity, save schema, digest or RNG.

Protocol 47 lets Kang's `encounter_deck` and `encounter_discard` be absent: a projection names a shared encounter pile only once the world has made it, and the shared discard pile is made by the first discard. A projection no longer makes that pile itself. Protocol 46 peers, which expect both members, are rejected before gameplay. It changes no replay identity, save schema, digest or RNG: prompts and the session journal are unchanged.

Protocol 46 carries the split table as typed facts: it drops each game area's label, Kang's progress sentence and the departure, acting and note sentences, and adds each seat's out-of-reach reason, the number of Kang (II) the split dealt, a prompt's and a window choice's printed `effect` (damage, threat removal, draw, stun, confuse, tough, heal, ready, exhaust, threat placement or threat movement), and an attack prompt's `boost_icons` and `boost_facedown` while a boost card is faceup; a draw choice drops its description. Protocol 45 peers are rejected before gameplay. It changes no replay identity, save schema, digest or RNG: prompts and the session journal are unchanged.

Protocol 45 adds game-area summaries, each seat's out-of-reach cards and Kang's progress and departure facts. Protocol 44 peers are rejected before gameplay. It changes no replay identity, save schema, digest or RNG: the Kang prompts name players only in display copy, which the session journal does not record.

Protocol 44 adds each seat's and addressable card's game area id. Protocol 43 peers are rejected before gameplay. It changes no replay identity, save schema, digest or RNG.

Protocol 43 adds conditional resource bonus facts to cost offers. Protocol 42 peers are rejected before gameplay. Replay compatibility of the integrated candidate remains a separate MARVEL-870 decision; this protocol change alone does not bump the replay identity.

Protocol 42 adds typed public Invocation deck/discard area relationships.
Protocol 41 peers are rejected before interpreting these response fields. This
metadata change retains replay v27, session schema 7, RNG and state digest.
Complete Doctor Strange content admission and native acceptance remain separate.

Protocol 41 adds the Preparation-card resource restriction (numeric enum value 4).
Protocol 40 peers do not know this cost meaning and are rejected before gameplay
or client interpretation. This wire change alone leaves replay v26, session
schema 7, RNG and state digest unchanged. Black Widow content admission has its
own complete-product and dataset compatibility gates.

Protocol 40 adds per-offer `ContextCardIds`, identifying causal cards independently
of source anchors and effect targets. View filters and copies the identities and
names readable physical copies in their location. Protocol 39 peers are rejected.
This presentation repair is included in the unpublished replay v26 boundary;
session schema 7, RNG, state digest and runtime datasets are unchanged.

Protocol 39 adds the persistent-effect operation `BlankPrintedText`. Its source
target and phase duration describe blanking without exposing an internal numeric
modifier. Protocol 38 endpoints cannot understand this operation and are rejected
by the strict version boundary. This presentation change leaves session schema,
engine replay, RNG, state digest and runtime dataset identities unchanged.

Protocol 37 adds explicit scenario mode, ordered component-version choices and
modular-set availability to setup discovery. Game requests still identify an
authored recipe key; save formats and replay semantics are unchanged by these
presentation fields. Older protocol endpoints remain rejected.

This document is the release contract for the desktop client and persistent
multiplayer server. It defines the identities a build carries, which versions
may communicate with or restore one another, and where signing authority lives.
Artifact production and installation implement this policy; they do not get to
invent a second compatibility policy.

These are product choices. The tabletop rules say nothing about application
versions, protocols, save schemas, release channels, signatures or upgrades.

## Release identities

One release of this repository has one product version shared by its macOS
desktop artifact, Windows desktop artifact and Linux server artifact. Product
versions use SemVer 2.0.0:

```text
MAJOR.MINOR.PATCH[-PRERELEASE][+BUILD]
```

- A stable release is tagged `vMAJOR.MINOR.PATCH` and displays
  `MAJOR.MINOR.PATCH`.
- A preview is tagged `vMAJOR.MINOR.PATCH-preview.N` and displays the same
  version without the leading `v`.
- An untagged build is a developer build. It displays
  `MAJOR.MINOR.PATCH-dev.N+COMMIT`, is unsigned, and is never described as a
  release artifact.
- `N` is a monotonically increasing build number in its channel. `COMMIT` is
  the complete lowercase Git commit id in artifact metadata; a UI may show an
  unambiguous abbreviation.

The first delivery line is `0.1.0`. Before its first protected tag, developer
builds use `0.1.0-dev.N+COMMIT`. A major increment may remove an operator or
player workflow that the prior major version supported. A minor increment adds
a backward-compatible feature. A patch increment fixes existing behavior. The
independent protocol and save checks below still decide interoperability.

Build metadata identifies an input but does not change SemVer precedence. A
release is immutable: rebuilding changed source or datasets requires a new
product version, even when the intended behavior is equivalent.

Product version answers “which shipped build is this?” It does not by itself
decide whether two builds can communicate or replay a save. The following
independent identities do:

| Identity | Current value | Changes when |
|---|---:|---|
| Engine protocol | `50` | A request, response, affordance, event or descriptor change is not understood by the prior endpoint. |
| Session schema | `7` | The strict persisted JSON shape changes. |
| Engine replay contract | `engine-replay-v62` | The same setup and decision trace may resolve differently. |
| RNG contract | `mt19937-iso-cxx` | The seeded random stream changes. |
| State digest | `state-digest-v5` | The canonical hidden-state serialization changes. |
| Runtime datasets | Three SHA-256 values | Any byte in `cards.json`, `setup.json` or `abilities.json` changes. |

A save loads only when its replay contract, RNG contract, state digest and
three runtime dataset hashes equal the running server's. There is no upgrade,
adapter or migration route from any earlier identity: a release that changes
any of them makes every earlier save unloadable. This is a product choice, not
a rule of the game; the owner decided that legacy saves need no handling
(MARVEL-896). Replay v35 makes a turn-action event, such as Tackle (05015)
against a stalwart enemy, offer the resource declaration its effect requires,
and names the boost-icon count and a hero clearing a scheme among the
conditions a window label lists; see
[session-ledger.md](session-ledger.md#replay-identity). Replay v34 names excess damage an identity deals among its
occurrence's conditions and lets a fully prevented attack still deal its
damage (rr:prevent.1.3), so Into the Fray (13013, 16042) counts that excess.
Replay v33 withholds a "would take" damage interrupt, such as
Backflip (01003), or a "would take" replacement such as Crossbones' Armor
(04065), from a character whose tough status card prevents that damage first
(rr:damage); see
[session-ledger.md](session-ledger.md#replay-identity). Replay v32 withholds a required discard-pile shuffle, such as
Ancestral Knowledge (01042), when no discarded card can be chosen
(rr:initiating-abilities.step.2); see
[session-ledger.md](session-ledger.md#replay-identity). Replay v31 keeps a tough status card against a piercing attack on a
character that cannot take damage (rr:piercing.2); see
[session-ledger.md](session-ledger.md#replay-identity). Replay v30 announces an enemy a player attack reaches after its
initiation with its own attack-initiated occurrence (`LateAttackRecipient`), so
"when attacked" interrupts answer later and declared recipients; see
[session-ledger.md](session-ledger.md#replay-identity). Replay v29 covered the
Ant-Man delivery's changes to persisted prompt facts and existing-card
resolution order; see [the comparison evidence](content/ant-man-replay-v29.md).

The product version belongs in desktop and server metadata. The protocol
version belongs on every request and response. Save schema and replay identities
belong in the save compatibility record. They must not enter gameplay state,
the RNG stream or the state digest merely to support display or diagnostics.

### Artifact names and embedded versions

Release filenames use the product version without the leading tag `v`:

```text
MarvelChampions-MAJOR.MINOR.PATCH[-PRERELEASE]-macos-adhoc.zip
MarvelChampions-MAJOR.MINOR.PATCH[-PRERELEASE]-windows-x64-community.msix
MarvelChampions-MAJOR.MINOR.PATCH[-PRERELEASE]-windows-x64-community.cer
MarvelChampions-MAJOR.MINOR.PATCH[-PRERELEASE]-windows-x64-portable-unsigned.zip
marvel-server:MAJOR.MINOR.PATCH[-PRERELEASE]
```

The server name is an OCI image tag. The release record also pins its immutable
image digest, since a mutable tag is not an installation identity.

Every .NET assembly uses `MAJOR.MINOR.PATCH.0` for `AssemblyVersion` and
`FileVersion`. Its `InformationalVersion` contains the complete product version
and commit. Godot, the desktop file properties, the server `--version` output
and OCI image labels expose that same informational version. The release
pipeline rejects an artifact when any embedded value disagrees with the tag or
manifest.

Windows preview and stable packages share one MSIX package-family name and
publisher identity so a preview can update to its stable release. MSIX requires
a four-part numeric version that increases for an update. The package manifest
maps SemVer to `MAJOR+1.MINOR.PATCH.REVISION`:

- preview `N` uses revision `N`, from `1` through `65534`;
- stable uses revision `65535`; and
- developer builds do not use the release MSIX package identity.

For example, `0.1.0-preview.7` maps to `1.1.0.7`, and `0.1.0` maps to
`1.1.0.65535`. A later `0.1.1-preview.1` maps to `1.1.1.1` and is still newer.
The release input rejects a SemVer component outside the MSIX numeric range or
a product major above `65534`. The signed package displays the SemVer product
version; its numeric identity exists only for Windows update ordering.

Saves record the complete SemVer product version of the runtime that last
committed them in `compatibility.application`. Every successful gameplay,
history or lifecycle commit stamps the current version in the same
atomic generation. Loading without a commit does not rewrite it. This makes the
field a durable downgrade floor instead of the version that first created the
table. SemVer comparison ignores build metadata.

Saves from the earlier developer-only runtime contain a four-part assembly
version instead. They are not supported release inputs and are refused.

## Release channels

There are three channels:

| Channel | Intended use | Desktop trust | Upgrade promise |
|---|---|---|---|
| Developer | Local work and pull-request artifacts | Unsigned | None; use disposable data. |
| Preview | Release-candidate testing | Ad-hoc macOS and unsigned portable Windows; self-signed Windows MSIX | Forward upgrades within the same preview line only when the compatibility checks below pass. |
| Stable | Community installation | Ad-hoc macOS and unsigned portable Windows; self-signed Windows MSIX | Forward upgrades within the same major version when the compatibility checks below pass. |

Preview and stable artifacts are produced only from their exact protected Git
tag after the ordinary build, test, dataset, native-client and package gates
pass. A preview never silently becomes stable; promotion creates a stable tag
and a new release record from an explicitly identified commit.

Installing a lower SemVer product version is a downgrade, regardless of
channel. Downgrades are unsupported against an existing save volume. An
operator may install an older artifact only with an independently preserved
backup known to have been written by that artifact and only after removing the
newer runtime from service.

## Client and server compatibility

The client and server accept exactly one engine protocol version. There is no
range negotiation and no best-effort parsing:

1. Every request carries its protocol version.
2. A server rejects any value other than its own before gameplay code runs,
   using the bounded `unsupported_version` error.
3. A client rejects a response with any value other than its own as
   `unsupported_version` and does not interpret its prompt, events or snapshot.
4. A rejected mutation is not retried. If transmission made its result
   uncertain, the client follows the existing synchronization rule rather than
   guessing from a version error.

Adding a new error code under an existing failure disposition, such as
`save_incompatible` under session-unavailable, does not change the protocol
integer. A peer that does not recognize the code still acts on the disposition
it already understands and shows the server's bounded message. This is the
engine's choice, not a rulebook requirement; a new disposition or field is a
wire change and bumps the protocol.

A request whose operation does not define one of its fields is refused with
`invalid_request`, the code a malformed request already receives; an operation
never ignores a field it does not take. No shipped client sends such a field.
The fields each operation requires or permits are the one table in
`EngineOperations`.

Consequently, mixed product versions are allowed only when both artifacts
declare the same protocol integer. Patch or minor releases may retain that
integer when the wire is unchanged. A new optional-looking union variant still
requires a protocol decision: an older peer cannot be assumed to understand it.

The setup/version discovery response exposes the server product version,
source commit, protocol version, replay identities, save schema and runtime
dataset identity before a game is opened. The desktop About/diagnostic surface
exposes the same identities for its own build. This policy defines their values
and comparison.

## Save and dataset compatibility

A save is server-owned. A desktop client never uploads, rewrites or migrates
one. The server evaluates compatibility before dealing or publishing a restored
game.

The application version in a save is a last-writer provenance and downgrade
gate, not an equality gate. A newer product version may read an older save when
every other compatibility identity still matches. A runtime restores a save only
when all of the following hold:

- its product version is not lower than the saved application version;
- the save schema is the current schema;
- the engine replay, RNG and state-digest identities equal the runtime's;
- the card, setup and ability dataset SHA-256 values of the shipped source equal
  the runtime's, and every other content source the save names is loaded with
  the fingerprints the save records; and
- complete deterministic replay verifies every recorded prompt, event, RNG
  count and state fingerprint.

There is no upgrade path. No adapter, migration or content admission makes a
save written under another identity loadable, and none may be added without an
owner decision reversing MARVEL-896.

Schema 8 is the only readable and writable session schema. It records ordered
explicit player deck recipes, campaign setup, and the content sources the game
was dealt from. Campaign schema 2 is the only readable and writable campaign
schema.

A session or campaign whose replay, RNG, digest or dataset identity differs, or
whose last writer was newer, is refused. The server leaves its files unchanged,
does not publish it, and records the bounded mismatch category in the operator
log. A request presenting that save's own capability, invitation or entry claim
receives the typed error `save_incompatible` with session-unavailable
disposition; the client shows "Saved game cannot be loaded." The same code
answers an imported campaign file written under another identity. A session
saved under another schema is refused the same way when its authority file still
reads: a lower schema is `save_schema_mismatch`, a higher one is treated as a
newer writer. Any other request learns nothing more than `session_not_found`. A
corrupt save, or a replay divergence under the current identity, is not an
incompatibility: it is logged as a restore failure and is not served. Every
campaign commit stamps the current application version on the campaign record
itself, so the newer-writer refusal applies to the aggregate as well as its
attempts. The owner may still permanently delete a refused campaign; no other
command reaches it. The desktop marks a refused campaign "delete only" and never
reopens it automatically. A storage failure leaves the
last committed generation authoritative.

Before upgrading a server, the operator stops new work and makes a backup of
the complete save and protected-authentication volume. A release that keeps
every identity restores each saved session after complete replay. A release
that changes any identity refuses every earlier save; the only way back to them
is the prior artifact together with its matching pre-upgrade backup. New-format
saves are never handed to an older runtime as a downgrade strategy.

## Dataset identity

The runtime dataset identity is the ordered tuple of lowercase SHA-256 digests
recorded for the shipped source by `SessionCompatibility`:

1. `datasets/cards/cards.json`;
2. `datasets/setup/setup.json`; and
3. `datasets/abilities/abilities.json`.

The release record publishes all three hashes. Desktop and server packages for
one product version must contain byte-identical runtime datasets. Broader
vendored research corpora are not runtime identity merely because they are in
the repository.

Changing a runtime dataset requires a new product version. Existing saves do
not become compatible because the new dataset looks equivalent; they are
refused.

### Content outside the release

A content root holds content added beside the shipped datasets
([setup-dataset.md](setup-dataset.md#content-sources)). It is never a release
input and never changes an artifact's identity: the dataset identity above is
the shipped datasets' alone. A game that uses a content source is outside
release support. Its save names that source and a fingerprint of its files, and
is refused when the source changes or is not loaded; saves of other games are
unaffected.

## Community desktop artifacts

The project publishes desktop builds without paid trust services. Each build
starts from a clean protected tag and pinned tools. The build embeds the release
manifest, normalizes reproducible inputs, and publishes a SHA-256 file beside
each artifact.

The macOS ZIP has a timestamp-free ad-hoc signature. The build replaces Godot's
inherited template signature and seals the complete app without claiming a
publisher identity. The app is not notarized, Developer ID signed, or accepted
by Gatekeeper without a user decision. The release page and installation guide
must say this before asking anyone to download or open it.

Windows publishes 3 related outputs:

- The unsigned MSIX is the reproducible package input and is useful for audit.
- The portable ZIP is unsigned and runs without adding a certificate trust.
- The community MSIX is signed by a release-specific self-signed certificate. The
  matching public `.cer` file is published beside it.

The Windows package family uses publisher `CN=Marvel Champions Community`.
Release automation creates a release-specific, non-exportable private key in
the temporary runner certificate store. It removes that key and its temporary
trust entry even when the job fails. The private key is never uploaded, cached,
logged, committed, or retained as a release credential.

The community MSIX has no trusted timestamp. Each release therefore gets a new
certificate, and Windows does not trust it by default. A user must verify the
artifact hashes, inspect the certificate subject and fingerprint, then choose
whether to add that exact public certificate to Trusted People. Removing the
package does not remove the certificate; the user must remove both.

The workflow verifies the package signature, publisher, lack of timestamp,
embedded payload hashes, and SemVer-to-MSIX mapping before publication. This
proves integrity after the user trusts the attached certificate. It does not
claim public identity or reputation.

SignTool must reject the release certificate as publicly untrusted. Automation
requires that exact chain verdict and rejects any other signature failure. It
separately verifies the package publisher, signature presence and payload
hashes. The runner removes its temporary Trusted People entry, then deletes the
private certificate with its backing key. It verifies that both entries are
gone.

No Apple membership, commercial certificate, paid timestamp, or paid signing
service is part of the supported release path. Adding commercial platform trust
would be separate work with separate authorization.

No private key, password, API key, provisioning credential, or signing token
belongs in the repository, build cache, artifact, save, log, or telemetry
record. The active `refs/tags/v*` ruleset prevents tag updates and deletion.
The workflow also checks `GITHUB_REF_PROTECTED` before it builds a release.

### Linux server image

The Linux release job signs the immutable, single-platform OCI image
digest. Build timestamps are rewritten from the tagged commit's source epoch;
invocation-specific attestations are not embedded in that image index, and the
compatibility provenance is a separate release record. It therefore does not
change the reproducible installation identity. The job uses keyless
Sigstore signing through its short-lived OpenID Connect identity.
GitHub grants the job a short-lived identity for the protected tag. The
repository stores no long-lived image-signing key.

The signature binds the digest to this repository, the release workflow and
the protected tag. The release record retains the verification bundle and its
transparency-log evidence beside the image digest. Installation verifies the
signature against the pinned issuer and workflow identity before it pulls or
runs the image. Verifying only the mutable image tag or an unauthenticated
checksum file is not sufficient.

Signing adds a separate OCI signature and does not change the unsigned image
digest. This preserves the link from the signed release record to the
reproducible unsigned server input.

## Responsibility and verification

Ordinary CI, on every pull request and supported runner, owns deterministic
compilation, managed tests, dependency walls, dataset checks, native Godot
smoke tests, unsigned package construction and ephemeral Windows self-signing.
It has no retained signing credential or public-trust authority.

Release automation owns tag validation, clean-source verification, version
stamping, artifact hashing, provenance and publication. macOS verifies the
ad-hoc application structure and reproducibility. Windows verifies the
self-signed package and deletes its temporary private key. The Linux job uses
GitHub's short-lived identity for keyless server signing.

A local maintainer may reproduce and inspect unsigned inputs. A community
preview or stable artifact is valid only when automation publishes its manifest
and all of these checks pass:

- the tag and embedded product version agree;
- the source commit and runtime dataset hashes agree across artifacts;
- desktop and server protocol versions agree;
- server save/replay identities match the manifest;
- the declared desktop trust model matches the artifact; and
- the Windows self-signature, publisher and absent timestamp verify; and
- installation tests exercise the produced artifact rather than rebuilding it.

The release also publishes
`MarvelChampions-VERSION-acceptance.json`. This schema-1 record is generated
only after every platform installation succeeds. It binds the exact desktop
artifact hashes, public Windows certificate, server image digest, server
provenance and Sigstore bundle to one source commit and one set of runtime
identities. Its result names the deliberately limited community trust model;
`passed` does not mean Apple notarization, a publicly trusted Windows publisher
or a trusted timestamp.

The same release retains the server journey record and its read-only incident
manifest. The journey keeps two independently authorized clients alive through
a graceful restart and then a monotonic image upgrade, synchronizes both after
each interruption, and completes the saved game. The incident export contains
only the bounded operational schema and hashes of saved generations. It does
not publish save bodies, capabilities, invitations, concealed cards or private
certificate material.

MARVEL-347 owns clean-install, upgrade, interruption and downgrade verification.
MARVEL-349 owns the final two-client release-candidate journey. A failure in
either is a failed release, not permission to publish with a warning.
The concrete supported combinations and their artifact-level gates are recorded
in [release-test-matrix.md](release-test-matrix.md).

The desktop implementation and exact local commands are documented in
[godot-client.md](godot-client.md#desktop-artifacts). The tag-only protected
workflow is `.github/workflows/release-desktop.yml`; it requires no paid
credentials and refuses to replace an existing release.

## Required failure messages

Failure is safe only when a user or operator can distinguish what to do next.
Public errors remain bounded and never include paths, save bodies, secrets or
concealed card data.

| Condition | Required outcome |
|---|---|
| Client/server protocol mismatch | Reject as `unsupported_version`; display both product versions and protocol integers from non-secret metadata, then require matching artifacts. |
| Unknown or newer save schema | Refuse the session with `save_incompatible` when its authority still reads, otherwise withhold it as unreadable; preserve its files and direct the operator to a compatible/newer server or backup restore. |
| Replay/RNG/digest identity mismatch | Refuse before replay with `save_incompatible`; log the identity category, not hidden state. |
| Runtime dataset mismatch | Refuse before dealing with `save_incompatible`; log which dataset category differs. |
| A content source the save names has changed or is not loaded | Refuse before dealing with `save_incompatible`; log `content_changed` or `content_missing`. Saves that do not name that source are unaffected. |
| Replay divergence | Refuse without mutation; report the bounded divergence stage and record position. |
| Unsupported downgrade | Refuse sessions written by the newer product with `save_incompatible`, asking for that version; the operator reinstalls it or restores the matching pre-upgrade backup. |
| Signature or trust failure | Do not install or publish; identify the artifact and failed trust stage without exposing local certificate-store details. |

No compatibility failure offers “continue anyway.” A recovery action changes
the installed artifact or restores a matching backup; it never weakens parsing,
replay, authentication or signature verification.

Replay v12 adds an optional recipient to narrowly admitted support activation
prompts. This changes the persisted prompt shape and deliberately rejects v11
and earlier saves before replay; existing save files remain preserved. Protocol
27 exposes that commitment to clients. Save schema 5, RNG and state digest are
unchanged. New traces support both explicit recipients and the separate-choice
empty-target route, including strict save/reload verification.

The v3 engine exposes the current encounter card before its When Revealed interrupt window. This changes intermediate state, information and event boundaries; older replay contracts are incompatible. Protocol 19 carries engine-authored commitment labels and deferred targeting facts. RNG, state digest and save schema formats remain unchanged.

Replay v13 adds explicit draw/discard/ready operation receipts and round/phase
boundaries, and permits an engine-authorized early recipient for single public
event choices. Protocol 28 carries the new event variants and batch/round facts.
Replay v12 and earlier saves are rejected without overwriting their files;
there is no migration for their changed event and prompt traces. Save schema 5,
RNG, state digest and runtime datasets remain unchanged.
