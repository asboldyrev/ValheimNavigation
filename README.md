# ValheimNavigation 0.3.2 — experimental

Client-only navigation mod using ValheimModCore 0.2.1. First milestone: native horizontal compass, camera or player heading, cardinal/intercardinal directions, 15-degree ticks, optional azimuth, vanilla saved pin icons, names and horizontal distances. Nearest visible targets take precedence when labels overlap; at most eight targets are displayed. No new pin types or changes to vanilla saves or networking.

## Testing

Install BepInEx and ValheimModCore 0.2.1, then the navigation DLL in BepInEx/plugins. Disable NavCompass to avoid duplicate HUDs. Keep MapCoordinatesDisplay until the map milestone. FarmChunkClient can remain installed; adjust the top offset to avoid its HUD.

Open Escape → Mod settings → ValheimNavigation. Default compass enabled, selected pins, 120-degree view, 2 km range, name and distance labels, distant fade, crossed-out pins hidden. Both shortcuts are unassigned to avoid conflicts.

Open the normal large map. Expand Compass targets in the lower left and toggle saved pins, six per page. Optionally assign Track pin under map cursor in Core settings; it uses the game's map hit radius if the game API is available. The list is the fallback. The map is otherwise vanilla. Saved pins and optional FarmChunkClient 0.7.3 farm pins are supported; transient player, ping and event markers are not included. Open the large map at least once and wait for FarmChunk statistics to arrive. The last observed farm pins remain available after closing the map, until the next map refresh. No extra server requests are sent. Cache is cleared on disconnect/world change, disabled integration or disabled map pins. The optional adapter reads private fields of FarmChunkClient 0.7.3 and can fail safely on other versions. Selected state is local, scoped by world UID and character profile, stored in BepInEx/config/ValheimNavigation/tracking. Matching uses position, type and name; renaming or moving a pin requires selecting it again. Identical saved pins at identical positions share tracking state. No changes to checked state or cartography.

Marker size defaults to a 28-unit icon and 17/16-unit name/distance text, with independent 75–150% marker scaling. Distance uses a separate non-clipped text region.

Runtime checklist: compass north seam, camera/player heading, map selection and vanilla map click interference, persistence across reloads/worlds/characters, deleted pins, scale and offset, Core settings modal, frame rate with many pins, compatibility with FarmChunkClient. Game runtime not covered by CI. If pin reflection or scope APIs change, tracking can be unavailable; see BepInEx log.

## Build

.NET SDK 8, sibling checkout of ValheimModCore at 7da3eec3c038f7e6332f8f7e0ba35b85ec2a7f5c (public Core 0.2.1 source). CI builds against the same reference assemblies as FarmChunkClient. Run tests/NavigationTests, restore/build src/ValheimNavigation.csproj and run package_mod.py. The package contains only the navigation DLL; dependencies are separate.

See docs/ROADMAP.md. MIT; original implementation, no third-party mod code or assets copied. Vanilla pin sprites are referenced at runtime.

## 0.2.0 — enhanced world map (first pass)

Native map overlay: map border, player and last hovered coordinates with copy actions, category counts and vanilla type filters, zoom and center controls, expandable categorized pin list, standard pin editor and compass tracking. Double-click empty terrain with a standard icon selected to open the editor; existing pins are editable from the list. Only locally owned standard saved pins can be renamed, assigned another standard icon or crossed out; shared, special and farm pins are informational and can be tracked locally. New pins use the game's AddPin API. Tracking is migrated on editor rename/type change. Vanilla map texture, fog, pings, normal click behavior, cartography, and native side controls remain. The editor uses a pointer-blocking scrim. Category buttons call the game's filters (also affect minimap); farms are a separate list category but use their native dot icon filter on the map. No custom pin IDs or local color metadata yet. The enhanced interface can be disabled independently; if map API/size is unsupported it falls back to the original target picker. Map controls have separate relative scale. Mouse/keyboard-first; controller and touch behavior not yet tested. Search, coordinate jump, independent icon/name scale, local colors and full replacement of vanilla controls are follow-up work. World data overlays are not implemented. Verify double-click, ordinary left/right clicks and pings, input focus, pin edits and shared-map compatibility in-game. Core and FarmChunk remain unchanged.

## 0.2.1 — map chrome

Mutually exclusive map UI: reversible hiding of known vanilla IconPanel/IconPanel2, KeyHints, PublicPanel, SharedPanel and biome text using CanvasGroup. Original controls remain alive and are restored on close, disable, failure or unsupported layout. The map texture, pin roots and interaction surface remain vanilla. Four information rows, compact categories, native icon selector, original public-position and shared-map toggles, keyboard/mouse hints, metric scale measured from screen-to-world mapping. Ctrl+C over map terrain copies cursor coordinates; copy icons also available. Original map key binding queried when available (M fallback). No custom map data or server changes. Unsupported hierarchy or small canvas falls back to vanilla only. Runtime testing required for panel names, toggle availability, input and rendering. Map scale and pin/name scaling are separate features; latter remain planned.

Vanilla control discovery is cached per map opening. The public and shared switches reflect the original controls and never bypass their normal handlers. The two switch controls are disabled when the original toggle is unavailable or not interactable.

## 0.2.2 — map layout polish

Opaque map panels (independent of global HUD opacity), grouped four-row map information, 12-unit symmetric padding and explicit layout heights, compact content-sized keyboard hints on the scale baseline, dark high-contrast switches, larger standard pin selector with solid gold selected state, and an opaque multi-line perimeter frame. Biome behavior, map projection and vanilla map data are unchanged. Test actual rendering at different Core/map scales and languages.

## 0.2.3 — map layering and shared components

The enhanced large map promotes the native large-map subtree (texture and pins) above Core windows, with Navigation controls one order higher and the Core settings menu still above both. No transforms, fog, map projection or global HUD sorting are changed. While the enhanced map is open, lower Core canvases cannot receive pointer input. On close, disable, settings opening or failure, original native sorting is restored and Core input is released. Requires a native ScreenSpaceOverlay map hierarchy; unsupported layouts fall back to vanilla. Map components now use Core 0.2.1 PanelStack, FlatRow, FitLabel, StyledButton, IconButton, CopyButton, Chip, Switch, FittedLabel, Frame and TextInput. Compass rendering and FarmChunkClient are unchanged. Verify Unity rendering, native map pin/input behavior, settings and repeated open/close in-game. No new map functionality or server changes.

## 0.2.4 — category selection and world reticle

The enhanced map remembers explicit category toggles within the current world/character session, including all-hidden state. Native auto-enabling a type does not change the selection; reconcile managed flags before native pin drawing when the hook exists, and during map rendering. Unknown/third-party categories are untouched. Disabling the enhanced map or leaving the session resets this local selection; no saved-map format changes. Suppress native crosshair, bow reticle, hover text and piece-health HUD via scoped CanvasGroup alpha while the enhanced map is visible, restoring original alpha on close/fallback. F5–F7 and other registered hotkeys remain functional. The mouse pointer and other HUD panels are not changed. CI tests category state; Unity visuals and native filter rendering require in-game checks.

## 0.2.5 — reveal category on new pin save

Selecting a pin type, opening the new-pin editor, changing the draft type or cancelling does not enable its category. After successful native creation, the final saved pin type is enabled in the enhanced map's session filter state and the native filter array is reconciled. This reveals all pins in that category without changing other categories. Existing-pin edits and vanilla-map behavior are unchanged. The 0.2.4 filter persistence and world HUD fixes are retained. Automated tests cover the filter transition; actual pin creation and cancellation require in-game validation.

## 0.2.6 — independent large-map pin sizes

Two shared Core sliders in the map's bottom-right panel adjust native pin icon and name presentation independently (50–200%, 100% = native size). Settings persist in BepInEx config and are also available under World map in Mod settings. The map chrome, compass, minimap, native zoom, filters, saved pin data and network are not changed. Scaling is applied to active native pin rects/name text within the large-map subtree only, tracks native changes without cumulative multiplication, and restores owned values at 100%, on close, or when the enhanced map is disabled. Pins rendered by independent third-party canvases are not resized. Missing reflected members may limit support. In 0.2.7 individual pin failures are isolated per scaling channel; valid pins and both sliders remain usable when the underlying members exist. Native interaction radius remains unchanged. Actual icon/name placement, checked marks, shared/farm pins and performance require in-game validation. No copied third-party code or assets.

## 0.2.7 — scale control recovery

Remove the shared session-wide scaling failure latch. Unity-destroyed label components are explicitly checked using Unity null semantics before accessing their transforms. Each icon/name channel handles failures per pin, restores stale targets independently, and retries on a changed scale or the next map opening. Slider interactability now depends only on the underlying API, not on a single pin's failure. Full exceptions for the first three failures per channel are logged to BepInEx. Existing scale settings are retained. The reported freeze at 50% icons / 95% names is consistent with the old shared latch; the actual triggering exception has not been captured. Runtime verification is required; mathematical and fault-isolation tests are not Unity tests.

## 0.3.0 — search and coordinate navigation

The bottom-left Map pins panel now includes Search and X/Z buttons, even while collapsed (requires the map pin panel setting enabled). Search matches all available saved/farm names across categories, case-insensitive, all entered words; results are paginated. Clicking a result explicitly reveals its managed category and centers the native map. Typing/cancelling does not alter filters. The search field remains mounted while results update. X/Z accepts clipboard pairs, whitespace pairs, labeled pairs and decimal-comma values separated by a semicolon. Invalid or excessively large values are rejected. Go only centers the map, never teleports, creates pins, or reveals fog. Requires the existing native map center adapter. Both dialogs use Core input controls, and close with the map. Actual in-game centering, input and layout need runtime validation. Pin scaling and other mods are unchanged.

## 0.3.1 — local pin colors

New/edit pin editor includes a default option and seven fixed colors. Applies only on successful Save, to locally owned standard saved pins. Cancel leaves color unchanged. Native icon and name presentation on the enhanced large map and the Navigation compass use the color; native opacity, checked state, minimap, data and cartography are unchanged. Colors are stored separately under BepInEx/config/ValheimNavigation/colors, scoped by world and character. Rename/type changes made in the enhanced editor migrate the color. Identical pin keys share a color; edits made outside this editor can orphan the old color entry. No shared/farm pin recoloring or multiplayer synchronization. Unity rendering and visual restoration require runtime testing. Coordinates and search are unchanged.

## 0.3.2 — map ruler

Toggle Ruler in the lower-right map controls. Click terrain to place A, move the cursor for a live horizontal X/Z distance, then click B to fix it. A third click starts the next measurement. Exit Ruler or close the map to clear both points; opening search/coordinates/pin editor also exits ruler. During ruler mode native pin click actions are suppressed, but normal drag/zoom is retained; clicks on controls and drags do not choose a point. The passive line and endpoint labels are projected by inverting the game's existing screen-to-world mapping and clipped to the map. No pin creation, exploration, world or server changes. The displayed distance is straight-line horizontal distance, not terrain path length. Tests cover point state, projection inversion, clipping and distance formatting; actual map input and projection require in-game testing. Existing settings and features are unchanged.
