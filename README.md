# ValheimNavigation 0.1.1 — experimental

Client-only navigation mod using ValheimModCore 0.1.2. First milestone: native horizontal compass, camera or player heading, cardinal/intercardinal directions, 15-degree ticks, optional azimuth, vanilla saved pin icons, names and horizontal distances. Nearest visible targets take precedence when labels overlap; at most eight targets are displayed. No new pin types or changes to vanilla saves or networking.

## Testing

Install BepInEx and ValheimModCore 0.1.2, then the navigation DLL in BepInEx/plugins. Disable NavCompass to avoid duplicate HUDs. Keep MapCoordinatesDisplay until the map milestone. FarmChunkClient can remain installed; adjust the top offset to avoid its HUD.

Open Escape → Mod settings → ValheimNavigation. Default compass enabled, selected pins, 120-degree view, 2 km range, name and distance labels, distant fade, crossed-out pins hidden. Both shortcuts are unassigned to avoid conflicts.

Open the normal large map. Expand Compass targets in the lower left and toggle saved pins, six per page. Optionally assign Track pin under map cursor in Core settings; it uses the game's map hit radius if the game API is available. The list is the fallback. The map is otherwise vanilla. Saved pins and optional FarmChunkClient 0.7.3 farm pins are supported; transient player, ping and event markers are not included. Open the large map at least once and wait for FarmChunk statistics to arrive. The last observed farm pins remain available after closing the map, until the next map refresh. No extra server requests are sent. Cache is cleared on disconnect/world change, disabled integration or disabled map pins. The optional adapter reads private fields of FarmChunkClient 0.7.3 and can fail safely on other versions. Selected state is local, scoped by world UID and character profile, stored in BepInEx/config/ValheimNavigation/tracking. Matching uses position, type and name; renaming or moving a pin requires selecting it again. Identical saved pins at identical positions share tracking state. No changes to checked state or cartography.

Marker size defaults to a 28-unit icon and 17/16-unit name/distance text, with independent 75–150% marker scaling. Distance uses a separate non-clipped text region.

Runtime checklist: compass north seam, camera/player heading, map selection and vanilla map click interference, persistence across reloads/worlds/characters, deleted pins, scale and offset, Core settings modal, frame rate with many pins, compatibility with FarmChunkClient. Game runtime not covered by CI. If pin reflection or scope APIs change, tracking can be unavailable; see BepInEx log.

## Build

.NET SDK 8, sibling checkout of ValheimModCore at a6dde6456e4517f2b9c47b2a8f6799f78fe9fe92 (public Core 0.1.2 source). CI builds against the same reference assemblies as FarmChunkClient. Run tests/NavigationTests, restore/build src/ValheimNavigation.csproj and run package_mod.py. The package contains only the navigation DLL; dependencies are separate.

See docs/ROADMAP.md. MIT; original implementation, no third-party mod code or assets copied. Vanilla pin sprites are referenced at runtime.
