# Server test fixtures

`published-v28-rejection-870.zip` (SHA-256 `1a27eb1c902eacc982f8e6da5cae4602061269d7143b6712271b7efcbd64003d`) contains the unchanged durable files, excluding empty writer locks, from the genuine published `0dbd58241a2ae538b13ebb93f0968d9796b6b881` seed 73 Rhino/Spider-Man and seed 0 She-Hulk/Taskmaster captures. Both include retained prior generations. Synthetic local authority bytes are preserved verbatim. Their full comparison archive is externally retained with SHA-256 `945e23150acbbef5583c0e03855555e4730fe8139209962e384b32dba7169be8`; see `docs/content/ant-man-replay-v29.md` for scope and diagnostic limitations. `PublishedV28SaveRefusalTests` restores it under the current runtime: the holder of each saved capability receives `save_incompatible` and no stored byte changes.

`Mods/` holds three content sources the content-source tests load from a content root. They are loading fixtures, not content anyone plays:

- `museum/` defines two scenario rows and a modular set over eleven printed faces the shipped ability dataset has no row for, and gives each face an ability row with no abilities. The rows exist so the faces are authored; they say nothing of what the cards print.
- `nebula/` is one product that brings shipped setup rows no shipped product brings, and holds the faces those rows name.
- `tide/` prints fourteen cards of its own in a `cards.json`: an invented hero, her fifteen-card deck, obligation and nemesis set. Its product holds the pack and brings the hero, whose starter deck takes its other twenty-five cards from the shipped Core Set. Three of its ability rows do something, one through a macro the source defines; the rest have no abilities. The cards are invented for the tests and are not printed anywhere.
