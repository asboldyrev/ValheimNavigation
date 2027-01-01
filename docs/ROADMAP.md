# Navigation roadmap

- 0.1.0: compass and existing saved pins, independent local tracking.
- 0.2.0: native large-map UI, coordinates of player and cursor, standard categories and pin editor; retain vanilla map and shared-pin data.
- 0.3.0: search, coordinates navigation, distance measuring and temporary targets. Permanent pin priority deferred.
- 0.4.0: optional local map layers from observed objects. Default off, explored-territory filtering by actual map exploration, not loaded chunks.
- 1.0.0: first public release package after author gameplay testing of 0.4.5; settings organization and documentation only. Seed prediction remains deferred.

Keep vanilla pin format and cartography compatible. Additional styling/metadata remains local. No new custom pin IDs in vanilla save format. Preserve FarmChunkClient's existing temporary pins on vanilla map; optional sector overlay implemented in 0.4.5, no hard dependency or changes to FarmChunkClient. Core remains unchanged.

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

- **Seed-based world prediction / generated-location import:** deferred by the author after successful 0.4.5 runtime tests. Investigate only if needed later. Generation accuracy for existing worlds across game updates and performance impact remain unresolved; the current X/Z coordinate navigation and ordinary online world maps are sufficiently convenient. Any future implementation must keep predicted/imported data separate from observed data, remain opt-in, avoid world mutations or mandatory server changes, and demonstrate bounded CPU/memory usage before release. No implementation or assigned release version for now.

0.4.0 first pass implements opt-in observed copper/root/skull layers, local persistence, explored-only filtering and basic display grouping. Next: broaden resource catalog, object details, verified depletion handling, and FarmChunk integration. Permanent pin priority remains deferred.

0.4.1 is a corrective iteration: skull discovery, marker motion and grouping, enhanced pin creation. Broader resource catalog remains next after in-game verification.

0.4.2 expands the observed catalog and introduces category controls and native icons. Next: object cards, target navigation and verified depletion; runtime coverage of location roots is subject to testing.

0.4.3 adds object cards and navigation to actual group members. Next: confirmed availability/depletion handling, then FarmChunk integration. 0.4.2 author runtime checks were generally successful; not every catalog type has been individually verified.

0.4.3 author confirmed runtime checks successful. Ordinary map-pin filter persistence across sessions is deferred pending vanilla comparison and demonstrated need; no implementation change.

0.4.4 adds conservative resource availability, manual exhausted/restore, and last-check metadata. Runtime validation remains necessary for destruction events and all catalog types. Next: FarmChunk layer integration, then seed data research. Ordinary pin filter persistence remains deferred.

0.4.4 author runtime checks were generally successful (regrowth not individually confirmed). 0.4.5 adds an optional passive FarmChunk sector overlay using the existing client statistics snapshot. Seed-based location prediction is now deferred. Deferred priorities and ordinary filter persistence remain unimplemented.

0.4.5 author confirmed runtime checks successful. No further feature is mandatory in the original roadmap. Author approved first public release preparation without a separate optimization phase. Cross-PC performance feedback and compatibility reports will guide follow-up work. All three deferred ideas remain unimplemented.

1.0.0 preserves all tested runtime features and configuration keys; settings labels/order, public documentation and packaging updated. Thunderstore upload is a separate manual step. No deferred features implemented.

1.1.4 incorporates the author-tested 1.1 development series: 61 active observed types, biome/type filters and shared storage, optional minimap clusters and color legend, and direct edit/track actions for saved pins and search results. The release package retains client-only behavior, existing dependency versions, local persistence and default opt-in collection. Thunderstore upload remains a separate manual step; previously deferred ideas remain deferred.

1.1.5 fixes saving edited names of existing owned native pins and refreshing their map labels. The author confirmed the fix in-game. No new features, dependencies, storage migrations or deferred roadmap changes. Thunderstore upload remains a separate manual step.

## 1.2.5 — current status

Live fish and marine monster layers use the same fixed 200 m range. Fishing-zone surveys and overlays have been removed. No earlier deferred ideas have been implemented.

## Additional deferred ideas

Recorded at the author's request for later discussion. These are candidates, not an approved implementation plan; no version or deadline is assigned.

- **Marine monster detection notifications:** optional notification on first detection of a live Serpent or Bonemaw within the existing live-layer range, without extending simulation or spawn visibility. Avoid repeated notifications for the same creature.
- **Nearest-resource navigation:** find the nearest available observed resource of a chosen type and optionally set it as a temporary destination. Respect existing resource visibility and availability rules.
- **Map-layer presets:** save and switch named combinations of existing layer filters for activities such as fishing, mining, gathering and exploration.
- **Travel history:** optionally record a bounded local trail of the player's own travel, useful for sea voyages and exploration.
- **Multi-waypoint routes:** create an ordered list of waypoints to visit, with progress and next-destination navigation.
- **Independent layer-marker scales:** allow separate sizing of observed-layer markers on the world map and minimap.

## Public release preparation — 1.2.5

The author approved public release preparation using the existing experimental 1.2.5 runtime. Consolidate public documentation and packaging; no new gameplay features. The six additional ideas remain deferred. Global discovery of all portals, boats, ships and carts was considered and explicitly declined by the author because a complete dedicated-server view would require a server-side component. Keep Navigation client-only; do not implement a server mod for this feature. Thunderstore upload remains a separate manual step.
