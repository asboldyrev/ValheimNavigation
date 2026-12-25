# Navigation roadmap

- 0.1.0: compass and existing saved pins, independent local tracking.
- 0.2.0: native large-map UI, coordinates of player and cursor, standard categories and pin editor; retain vanilla map and shared-pin data.
- 0.3.0: search, coordinates navigation, distance measuring and temporary targets. Permanent pin priority deferred.
- 0.4.0: optional local map layers from observed objects. Default off, explored-territory filtering by actual map exploration, not loaded chunks.
- 0.5.0: investigate local seed-based location prediction. Distinguish predicted and observed data; whole-world mode opt-in. No required server plugin, external seed upload or world mutations. Seed may not be available on multiplayer clients; allow manual input if feasible.

Keep vanilla pin format and cartography compatible. Additional styling/metadata remains local. No new custom pin IDs in vanilla save format. Preserve FarmChunkClient's existing temporary pins on vanilla map; future optional layer integration, no hard dependency or changes to FarmChunkClient now. Core remains unchanged.

SeneaL UI is UX inspiration only; no copying its assets or code. NavCompass and MapCoordinatesDisplay are functional references. No third-party mod DLL dependencies.

0.2.0 first pass implements native-map overlay, coordinates, standard category filters, editor and tracking. Remaining map styling, independent map icon/name scale, local pin colors, search and coordinate jump are follow-up iterations; keep native controls until game runtime checks succeed.

0.2.6 implements independent native large-map icon/name scaling. Next: search, coordinate navigation, local pin styling and temporary targets. Full runtime compatibility is subject to testing.

0.3.0 first pass: name search and coordinate centering. Next: local pin colors, distance measurement and temporary/prioritized goals.

0.3.1 adds local colors for own standard pins. Next: distance measurement, temporary and prioritized goals.

0.3.2 adds straight-line distance measurement on the large map. Next: temporary and prioritized compass targets.

0.3.3 adds a single temporary destination. Next: optional observed map layers (0.4.0).

## Deferred ideas (not implemented)

- **Priority for permanent pins:** optionally mark saved pins as high priority so the compass prefers them over nearer ordinary pins when markers overlap. Multiple permanent pins could have priority; the temporary destination would still take precedence. User decided to defer this idea until practical usefulness is established. No implementation or release planned for now; revisit if real gameplay demonstrates a need.

- **Remember ordinary map-pin category filters across game sessions:** author observed that ordinary pin categories reset to enabled on re-entry. First verify vanilla behavior on the current game version. If vanilla also resets filters, consider an optional setting with vanilla behavior as the default and persistent local per-world/character category visibility as the alternative. If the reset is a regression relative to vanilla, investigate it separately as a bug. Do not change runtime behavior or add settings now; revisit only if practical gameplay demonstrates a need. This is separate from the already persistent observed-layer filters.

0.4.0 first pass implements opt-in observed copper/root/skull layers, local persistence, explored-only filtering and basic display grouping. Next: broaden resource catalog, object details, verified depletion handling, and FarmChunk integration. Permanent pin priority remains deferred.

0.4.1 is a corrective iteration: skull discovery, marker motion and grouping, enhanced pin creation. Broader resource catalog remains next after in-game verification.

0.4.2 expands the observed catalog and introduces category controls and native icons. Next: object cards, target navigation and verified depletion; runtime coverage of location roots is subject to testing.

0.4.3 adds object cards and navigation to actual group members. Next: confirmed availability/depletion handling, then FarmChunk integration. 0.4.2 author runtime checks were generally successful; not every catalog type has been individually verified.

0.4.3 author confirmed runtime checks successful. Ordinary map-pin filter persistence across sessions is deferred pending vanilla comparison and demonstrated need; no implementation change.

0.4.4 adds conservative resource availability, manual exhausted/restore, and last-check metadata. Runtime validation remains necessary for destruction events and all catalog types. Next: FarmChunk layer integration, then seed data research. Ordinary pin filter persistence remains deferred.

0.4.4 author runtime checks were generally successful (regrowth not individually confirmed). 0.4.5 adds an optional passive FarmChunk sector overlay using the existing client statistics snapshot. Next: investigate local seed-based location prediction in 0.5.0. Deferred priorities and ordinary filter persistence remain unimplemented.
