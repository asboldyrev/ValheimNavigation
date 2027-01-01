# Changelog

## 1.2.5 — experimental

- Remove potential fishing zones, terrain surveying, zone cache access, map/minimap overlay, legend and controls. Keep native spawn biome metadata for live fish grouping and native bait inspection.
- Use a single fixed 200 m horizontal detection range for live fish and both marine monsters. Remove the independent monster radius setting; retain filters, cards and passive loaded-entity sampling. Existing obsolete settings and zone-cache files are ignored.

## 1.2.4 — experimental

- Add opt-in active Serpent and Bonemaw layers under Monsters or Ocean/Ashlands respectively; use trophy icons on the large map, red minimap markers and a live health card.
- Independent monster search range (500 m default, 100–1000 m); keep fish at 200 m. Sample only the game's existing Character registry at 0.5 s while the layer is displayed. Preserve exploration filters, no world simulation changes, saved records, forced sector loads or server RPCs.

## 1.2.3 — experimental

- Enable Shift/Alt-click inspection of active fish and schools. Refresh member positions by runtime identity, remove missing fish, and close when none remain. Show suitable native bait with localized name and item icon; fall back to vanilla bait prefabs if the API is unavailable. Fish cards have no resource depletion controls; goals and manual pins capture the current position.

## 1.2.2 — experimental

- Size large-map cluster frames to the complete count using TextMeshPro text metrics, with independent padded icon and number regions. Keep singleton markers and marker height unchanged. Cache measurement by count and marker scale; keep the full frame inside the map. Applies to resources and live fish.

## 1.2.1 — experimental

- Add 12 opt-in live fish layers, with individual species switches under Fish or their natural biome; species from multiple biomes appear once in the shared group. Add an Ocean group.
- Read enabled native spawn biome masks for grouping when available; use the known vanilla habitats as fallback, including Tetra in mountain caves.
- Observe nearby loaded fish only, refreshing positions every half-second; show species icons and school counts on the large map, blue markers on the minimap. No native pins or persistent fish positions.
- Expand the layer mask to two 64-bit words; preserve existing resource IDs, settings and fog rules. The optional fishing-zone survey remains separate.

## 1.2.0 — experimental

- Add opt-in potential fishing habitats on the large map and minimap. Choose all surface fish or a specific species from the layer browser.
- Read enabled native fish spawn biome/altitude rules. Survey nearby explored, loaded terrain in 4 m cells; preserve positive observations per world/character and resample when returning.
- Draw passive teal areas and a minimap legend entry. No live fish radar, spawn changes, native pins or server dependency.
- The first version does not predict actual spawn events, check temporary spawn blockers or survey cave ponds. Previously explored water needs to be visited after enabling the survey. Runtime verification required.

## 1.1.5 — public bugfix

- Save the live pin-name input, including a deliberately empty name; preserve the draft when the editor or map UI is rebuilt.
- Rename the original saved local native pin in place, refresh/recreate its native name presentation cache, and preserve its position, author, owner, icon (if unchanged), local tracking and selected color.
- Keep shared and automatic pins read-only; show an error instead of silently closing an unsuccessful edit. Refresh search/list after editing.
- Add input and empty-name regression tests. The author confirmed the rename fix works in-game.

Client-side only; dependency versions, configuration keys and save formats are unchanged.

## 1.1.4 — public update

Includes the author-tested 1.1.0–1.1.4 development series.

### Resource layers and filters
- Expand the observed catalog to 61 active object types, with plants, berries, mushrooms, ores and other resources from the Ashlands, Deep North and earlier biomes.
- Browse resource layers by biome (default) or by type. Shared resources retain a single visibility toggle; the global Storage group is available in both views.
- Add wild beehives, mountain chests as possible onion seed sources, Poteitr crops, northern seed barrels, other fixed loot chests and barrels, loot crates and ancient pots. Seed-source markers do not guarantee loot contents. Player-built storage, mobile cargo, buried treasure and retired tree layers are excluded.
- Confirmed destruction can mark loot crates and ancient pots depleted. Contents of openable chests and barrels are not inspected.
- Preserve existing config keys, the local coordinate/state file format and layer IDs; the retired tree IDs remain reserved. New types are hidden by default. Collection remains locally observed and explored-only by default.

### Minimap
- Add an optional resource overlay with six category colors, automatic zoom-dependent grouping, mixed-color circles and faded inactive sectors. The minimap follows the same selected resource types, exploration and depleted filters as the world map.
- Add a compact separately hideable six-color legend beneath the minimap. The markers are opt-in and do not create native pins, labels, additional scans or network requests.

### Pin management
- Search results now support tracking and the same edit/info actions as the pin list. Saving or cancelling returns to the current search.
- Shift+left click a visible saved native pin to open its editor (information for read-only pins). Normal clicks retain native behavior. Shift prioritizes pins over resource markers; Alt+left click selects resources underneath overlapping pins. Modified drags and invalidated targets do not edit or cross out pins.

Client-side only; existing dependency versions are unchanged. Author gameplay testing was successful. The public README includes the minimap screenshot; not every resource variant or third-party HUD layout has been independently tested.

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

