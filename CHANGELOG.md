# Changelog

## 1.1.4 — experimental

- Add a compact, separately hideable six-color legend below the native minimap, using the same marker colors. It follows the minimap screen bounds and never intercepts input.
- Shift+left click on a visible saved map pin opens the existing editor (information for read-only pins); normal clicks retain native behavior. Shift prioritizes pins over resource markers; Alt+left click always selects the resource. Modified drags and invalidated targets do not edit or cross out pins.

## 1.1.3 — experimental

- Add a single opt-in minimap resource overlay using the same selected layer types, exploration and depleted filters as the large map. Six compact category colors, automatic zoom-dependent clustering and mixed-color sectors; no labels or extra vanilla pins.
- Draw a passive batched overlay over the native minimap, below its existing markers, with indexed local resource queries and throttled regrouping. No new resource scans or network changes.

## 1.1.2 — experimental

- Add a single cross-biome Storage group to both layer browsers, including the existing mountain seed chests and northern seed barrels without changing their IDs or config keys.
- Add four independently selectable world-loot layers: other chests, other barrels, crates and ancient pots. Player storage, moving cargo and buried treasure are excluded; openable contents are never inspected. Confirmed destruction of crates and pots can mark them depleted.
- Preserve the local/explored observation scope, existing coordinate/state format and opt-in visibility of new layers.

## 1.1.1 — experimental

- Add wild beehives (not player-built hives), mountain loot chests as possible onion seed sources, and cultivated Poteitr plants.
- The existing northern granary barrel layer now identifies both oat and Poteitr seeds. Its original settings key and observed ID are preserved; loot contents are not inspected or guaranteed.
- Retire the two tree layers; their IDs remain reserved and previous tree observations are ignored. Other existing observations are unaffected.

## 1.1.0 — experimental

- Search results use the same track and edit/info actions as the map pin list. Return to the current search after saving or cancelling edits.
- 29 additional observed types, prioritizing plants and resources in the Ashlands and Deep North, with additional earlier-biome plants and selected locations.
- Browse layers by biome (default) or traditional resource type; resources common to several biomes retain a shared toggle.
- Expand the layer visibility mask to 64 bits, preserving IDs 0–26, configuration names and the existing observed coordinate/state file format. New types are off by default. Dense tree observations are opt-in, collected only while the tree layer is enabled.
- Resource detection still uses only locally instantiated objects; granaries are source locations, not confirmed loot contents.

## 1.0.0 — first public release

- Includes the author-tested 0.4.5 feature set: compass, enhanced map, pin tools, ruler, temporary goals, observed resource layers and optional FarmChunk integration.
- Reorganize Core settings into clear compass appearance, compass targets, map, layers and hotkeys sections; preserve all configuration keys, values and defaults.
- Replace development-only README with public installation, usage and limitations documentation.
- No new gameplay features, server changes or storage migrations. Cross-PC performance and all mod combinations are not yet benchmarked.

## 0.1.0 (experimental)

Native compass, local saved-pin tracking, vanilla-map picker, Core settings and optional hotkeys, math and storage tests. Not a public release.

## 0.1.1 (experimental)

- Fix distance line clipping; separate vertical layout, data font and no ellipsis on numbers.
- Increase marker icons and text, with independent 75–150% scale.
- Optional FarmChunkClient 0.7.3 integration: list and compass include farm pins, retaining last observed positions after map close. No new server requests or mandatory dependency. Other transient pins remain excluded.

## 0.2.0 (experimental)

First enhanced large map pass: coordinates inside the map, copy, native type filter counts, zoom/center, categorized target list and standard pin editor. Local tracking survives edits. Optional fallback to vanilla map. No world data reveal or server changes.

## 0.2.1 (experimental)

- Replace vanilla map chrome reversibly; restore it when enhanced UI is inactive.
- Four compact map information rows and icon copy controls; Ctrl+C at map cursor.
- Individual compact category buttons with dimmed hidden state.
- Native pin selector, public position and cartography toggle, scale bar and keyboard/mouse hints.

## 0.2.2 (experimental)

- Opaque map chrome and common information panel; flat inner rows.
- Equal vertical padding and explicit button/row heights; adaptive pin list pagination.
- Compact bottom hints aligned with scale, dark switch tracks, larger selected pin controls.
- Opaque decorative frame around map; no texture or projection changes.

## 0.2.3 (experimental)

- Promote native large-map subtree above farm statistics, keeping map tools above it; release sorting and input on close or fallback.
- Migrate map chrome and editor to shared Core 0.2.1 components. Keep compass/HUD geometry unchanged.
- Require ValheimModCore 0.2.1. No FarmChunk or server changes.

## 0.2.4 (experimental)

- Preserve explicit category visibility across map close/reopen and native selection changes within a session, including all categories hidden.
- Suppress world aiming HUD and object hover text while enhanced map is open; restore original alpha on close/fallback.
- Keep existing hotkeys, compass, chunk HUD, farm panel and server behavior unchanged.

## 0.2.5 (experimental)

- Automatically enable a new pin's final category only after successful creation in the enhanced map editor.
- Selecting a type, opening the editor, cancellation or failed creation leaves filters unchanged. Existing-pin editing is unchanged.
- Retain 0.2.4 category persistence and world reticle suppression.

## 0.2.6 (experimental)

- Independent large-map pin icon and name size sliders (50–200%), using Core controls. Persist settings and expose them in World map settings.
- Preserve native pin data, filters, minimap and compass; restore native presentation when leaving the enhanced map.
- Adjust selector placement for taller bottom-right controls; add scale baseline tests.

## 0.2.7 (experimental)

- Fix shared failure latch that could disable both map scale sliders until restart.
- Guard destroyed Unity text references; isolate scaling and restoration failures per pin and channel, with bounded diagnostic logging.
- Retry failed targets after changing the respective scale or reopening the map. Retain settings and unrelated map behavior.

## 0.3.0 (experimental)

- Search saved and available farm pins by name across categories; paginated results, explicit show-and-center action.
- Jump to X/Z coordinates from a pasted or typed pair; native map movement only.
- Add search and coordinate parser tests; preserve previously tested scaling and filter behavior.

## 0.3.1 (experimental)

- Seven local pin colors plus native default, selected in the pin editor and committed only on save.
- Tint native large-map icons and labels and Navigation compass markers; preserve alpha and restore map presentation on close.
- Separate world/character-scoped color storage; migrate on enhanced editor rename/type change. No server, cartography or coordinate changes.

## 0.3.2 (experimental)

- Temporary map ruler with two points, live preview, fixed result and repeat measurement.
- Native coordinate projection and clipped passive line; suppress native pin clicks only during ruler mode.
- Add state/projection/clipping tests. No changes to saves, compass or server.

## 0.3.3 (experimental)

- One session-only destination, selected on map or entered via X/Z; map marker, center and clear controls.
- Prioritize temporary goal on compass, including offscreen direction and distance without ordinary range cutoff.
- Keep native map saves, filters, server and previous ruler behavior unchanged. Add goal lifecycle and edge tests.

## 0.4.0 (experimental)

- Optional observed resource layers: copper deposits, ancient roots and giant skulls.
- Local world/character-scoped storage, spatial index, bounded scanning and grouped map overlay; default off and explored-only.
- Explicit all-observed mode, independent layer toggles; no changes to native pins, fog or server. Last-known points are retained until future confirmed removal support.

## 0.4.1 (experimental)

- Improve skull detection with brain evidence, canonical prefab names and nearby collider hierarchy; bounded diagnostics.
- Smooth per-frame resource marker placement with separately refreshed groups; 48-unit distance-based grouping across cell boundaries.
- Restore enhanced pin creation at native name-entry method; keep normal native interactions and fallback.
- Preserve observed data format and previously tested features.

## 0.4.2 (experimental)

- Expand observed catalog to 27 types and seven categories, preserve original persistent IDs.
- Read loaded location roots; keep exploration checks and collection radius. Exclude sky dungeon interior observations.
- Paged category browser, expand/collapse, category toggles, persistent filters, native item/map icons.
- Independent marker scale and grouping radius; new layers hidden by default.

## 0.4.3 (experimental)

- Inspect observed objects with Shift+LMB or Alt+LMB without changing ordinary map clicks.
- Snapshot actual members of grouped and overlapping markers, nearest first, with paged selection.
- Display coordinates and live horizontal distance; copy, center, set temporary goal or open normal pin editor with a prefilled name and standard icon.
- Keep existing observation data, exploration policy and local-only behavior; no depletion tracking yet.

## 0.4.4 (experimental)

- Last-known availability for supported pickables, ore and spawners, confirmed tracked ZDO destruction only; never infer depletion from absence.
- Reversible manual exhausted flags, restore action, last check time and status on object cards.
- Show depleted filter in layer browser; dim inactive groups. Separate backward-compatible state sidecar.
- Keep unknown states for skull/root/locations without reliable quantity evidence.

## 0.4.5 (experimental)

- Optional FarmChunkClient 0.7.4 sector layer, passive green loaded / amber pending boundaries and fill; no extra map pins or RPCs.
- Freshness, connection and exploration checks; missing/disabled/stale provider data hides the overlay.
- Independent persistent toggle in layer browser; preserve existing FarmChunk pins and compass tracking.
