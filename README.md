# ValheimNavigation

A client-side navigation toolkit for Valheim: a configurable compass, enhanced world map, pin management, and optional resource, live fish and marine monster layers on the world map and minimap. Built on ValheimModCore.

## Features

### Compass

Camera or player heading, cardinal directions, optional azimuth, saved-pin icons, names and horizontal distances. Choose tracked pins, all available pins or none. Adjust size, width, offset, angular span and distance.

![Compass with tracked pins and distances](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/01-compass.webp)

### Enhanced world map

Player and cursor X/Z coordinates, copy controls, category filters, pin list, search by name, coordinate jump, zoom and centering. The native map texture, fog and cartography are preserved.

![Enhanced world map and pin list](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/02-world-map.webp)

### Pin editor and search

Create or edit your own standard pins, choose local colors, mark completed pins and select compass targets. Find existing pins by name, center the map on them, track them on the compass or open the same editor/info dialog directly from results. Saving or cancelling an edit returns to the current search. Shift+left click on a visible saved map pin opens the same editor/info dialog; normal left clicks still cross pins out. Renaming an existing owned saved pin updates the original native pin, not a duplicate. Shared and automatic pins remain read-only.

![Standard pin editor with colors and tracking](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/03-pin-editor.webp)

![Pin search results](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/09-pin-search.webp)

### Navigation tools

Jump to X/Z coordinates, measure straight-line distances with a map ruler, or choose a temporary destination. The compass shows the direction and distance to your temporary goal, including an edge indicator when it is outside the visible compass range.

![Coordinate navigation dialog](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/10-coordinate-navigation.webp)

![Straight-line distance measurement](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/04-distance-measurement.webp)

![Temporary destination on the world map](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/05b-goal-map.webp)

![Temporary destination on the compass](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/05-temporary-goal.webp)

### Optional resource layers

61 types across ores, special resources, plants, dungeons, settlements, spawners, landmarks and storage. Choose grouping by biome or by type. The global Storage group contains mountain seed-source chests, northern seed barrels, other fixed loot chests and barrels, loot crates and ancient pots. Individual storage types have independent visibility switches. New types start hidden. Player-built storage, mobile cargo and buried chests are excluded. Mountain chest and northern granary markers indicate potential seed sources, not verified contents; contents of chests and barrels are not inspected. Confirmed destruction can mark loot crates and ancient pots depleted. As with other layers, dungeon interiors above the map are not recorded. Wild hives are distinct from built hives. Poteitr crop markers identify grown plants, not wild seed sources. Individual filters, native icons, configurable grouping and object cards. Cluster frames expand to fit the complete count, including large groups. Resource collection is off by default and explored-only by default when enabled.

![Observed resources and category filters](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/06-map-layers.webp)

### Minimap resource overlay

The optional minimap overlay (Settings → Observed map layers → Show selected resources on minimap, off by default) uses the same enabled resource types, exploration rule and depleted filter as the large map. It draws compact dark-outlined dots: green plants/seeds/berries/mushrooms, gold ore, orange storage, cyan special resources, violet locations (dungeons/settlements/landmarks) and red spawners. Nearby points cluster in screen space as the minimap zoom changes; larger circles represent multiple points and mixed circles show equal color sectors for all represented categories. Faded sectors indicate inactive resources. There are no extra saved pins, marker labels, resource scans or per-category minimap settings. A compact color legend beneath the minimap follows its actual position and size and can be hidden separately with Show minimap marker legend (on by default when the overlay is enabled).

![Minimap with resource markers and six-color legend](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/15-minimap-resource-markers.webp)

### Active fish

Enable any of the 12 fish species in **Map layers → Group by: Type → Fish** or use their natural biome groups. The Ocean group is available in the biome browser, and species with several natural spawn biomes appear once under Multiple biomes. The game spawn rules determine groups when available (vanilla fallback otherwise). The large map shows the species' item icon, with the number in a nearby school; the minimap shows blue fish markers using the regular clustering and legend. Only currently loaded fish within 200 m are sampled every 0.5 seconds; moving, caught or unloaded fish do not leave saved pins. The existing exploration and minimap switches apply. All species start disabled. Shift+left click (Alt+left click for an overlapping resource) opens the live fish card, including a localized bait name and icon read from the native fish instance (vanilla fallback if the bait API is unavailable). The card follows the same fish by runtime identity, updates coordinates and distance, and drops caught or unloaded members. Goal and manually created pins capture its current location, not a moving target; no depletion controls or saved fish records.

### Active marine monsters

Enable **Monsters** under type grouping, or select Serpent in Ocean / Bonemaw in Ashlands. The large map uses trophy icons, and the minimap adds red monster markers and a legend entry. Shift+left click opens a live card with position, distance and current health. Fish and marine monsters share a fixed 200 m detection radius. The client only reads the already loaded native Character registry twice per second when a monster filter and map display are enabled. The overlay does not change simulation distance or load sectors, so actual detection may be shorter. The normal explored-only filter remains in effect and dead, unloaded, out-of-range or unchecked creatures leave the live overlay; no persistent resource records, server dependency or extra RPCs.

### Object details and availability

Inspect individual members of a resource group, copy coordinates, center the map, set a temporary goal or create a standard pin. Supported resources show last-known availability and check time. Mark depleted objects manually or restore them; exhausted objects can be hidden or shown.

![Resource group details and availability](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/07-resource-card.webp)

### Optional FarmChunk integration

Existing farm pins in the list and compass; 64 × 64 m sector outlines (green for loaded, amber for pending) when fresh server statistics are available.

![Loaded FarmChunk sector outline](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/08-farmchunk-integration.webp)

### Settings and customization

Configure compass appearance, target behavior, world map scaling, observed resource layers and hotkeys through the integrated ValheimModCore settings menu. Changes apply immediately. Settings are grouped by purpose; the world map and minimap use the same selected resource filters.

![Compass appearance settings](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/11-settings-compass.webp)

![Compass target settings](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/12-settings-compass-targets.webp)

Earlier settings screenshots (before the minimap options were added): [World map](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/13-settings-world-map.webp) · [Observed map layers and hotkeys](https://raw.githubusercontent.com/asboldyrev/ValheimNavigation/release/1.1.4/docs/screenshots/14-settings-layers-hotkeys.webp).

## Installation

Install with r2modman or Thunderstore Mod Manager. Required dependencies are BepInExPack for Valheim and ValheimModCore 0.2.1 (or a compatible later version). For manual installation place ValheimNavigation.dll in BepInEx/plugins after installing the dependencies.

Client-side only: no Navigation server installation is required. FarmChunkClient is optional; the sector adapter was tested with 0.7.4. If another compass or map UI mod overlaps with Navigation, disable the conflicting feature or use Navigation's vanilla map fallback.

## Quick start

Open Escape → Mod settings → ValheimNavigation. Settings are organized into Compass, Compass targets, World map, Observed map layers and Hotkeys. Existing resource filter settings and stored observations are retained when upgrading. The temporary fishing-zone and independent monster-range settings from experimental 1.2.x builds are ignored.

- Open the large map and expand the pin list to select compass targets.
- Double-click empty terrain to create a standard pin in the enhanced editor.
- Copy coordinates with the copy controls or Ctrl+C over the map; use X/Z to jump to coordinates.
- Use the ruler to measure straight-line distance; use the goal control to choose a temporary destination.
- Enable Map layers in the map information panel, then select the object types to display. Use Shift+left click (also Alt+left click) on a resource marker to inspect actual group members, copy coordinates, center, set a goal or create a pin. Shift+left click on a visible saved native pin opens the same edit/info dialog as the pin list; ordinary left clicks still cross pins out. Alt+left click selects resources underneath overlapping native pins.
- Enable individual fish species or the two marine monsters in the type or biome browser. Use Shift+left click on their markers to inspect bait or current health; use Alt+left click if a normal map pin overlaps.
- To display the selected layers on the minimap, enable **Show selected resources on minimap** in Observed map layers. The color legend can be hidden separately with **Show minimap marker legend**.
- Enable FarmChunk sectors in the layer browser if FarmChunkClient is installed. If its map pins are disabled, open its F2 statistics panel to obtain data.

The three configurable hotkeys (toggle compass, track pin under cursor, clear temporary goal) are unassigned by default.

## Data and limitations

Resource collection is **off by default**. When enabled, it observes nearby loaded objects (100 m horizontal radius, roughly ten-second scan cycle). Explored-only mode is the default; explicitly enabling all observed objects can show nearby loaded objects behind fog. This is not a seed-based map generator or a line-of-sight detector.

Live fish and marine monsters use a separate, temporary snapshot of currently loaded creatures within 200 m. Positions refresh every 0.5 seconds while displayed; leaving range, catching/killing a creature or unloading it removes its marker. No spawn prediction, fishing-zone survey, forced sector loading, or global server-side tracking.

Resource positions and availability are last-known observations, not a guarantee of remaining quantities. Some prefab variants or locations may not be detected; underground dungeon interiors are excluded from surface observations. Objects harvested while disconnected may remain stale. Skull/ancient-root quantities are not inferred. Manual exhausted marks can be reversed. Farm sectors require fresh authorized statistics from FarmChunkClient; Navigation sends no extra requests.

Tracking, colors and resource data are stored locally per world and character under BepInEx/config/ValheimNavigation. Native pin saves and cartography remain compatible; additional metadata is local. Temporary goals are session-only. Ordinary pin category visibility is retained within a session. No seed generation, external data upload or world mutations are performed by Navigation.

The enhanced map can be disabled to restore the vanilla interface. Mouse and keyboard are the intended controls. Development builds were tested in-game by the author; not every resource variant, hardware configuration or other mod combination has been verified. Performance across different PCs remains to be evaluated. Report reproducible problems with your game/mod versions and BepInEx log.

## Source and feedback

[Source code](https://github.com/asboldyrev/ValheimNavigation/tree/release/1.2.5) · [Roadmap](https://github.com/asboldyrev/ValheimNavigation/blob/release/1.2.5/docs/ROADMAP.md) · [Issues](https://github.com/asboldyrev/ValheimNavigation/issues)

MIT license. Original implementation; game sprites are referenced at runtime. English, Russian and German UI. Screenshots show actual gameplay. The minimap screenshot is from the tested 1.1.4 build; earlier screenshots illustrate the 1.0.0 interface.

## Русский

ValheimNavigation — клиентский мод для навигации: компас, улучшенная карта, координаты, поиск и редактор меток, линейка, временные цели и дополнительные слои ресурсов, живых рыб и морских монстров на большой карте и миникарте. Установка на сервер не требуется. Необходим ValheimModCore 0.2.1.

Настройки: Esc → Настройки модов → ValheimNavigation. Слои выключены по умолчанию. Включай нужные ресурсы в панели карты: доступны группы по биомам или типам. Shift+ЛКМ открывает редактор обычной метки или карточку ресурса; Alt+ЛКМ выбирает ресурс даже при пересечении с обычной меткой. В разделе «Слои карты» можно отдельно включить маркеры на миникарте и скрыть легенду цветов. Состояние ресурса отражает последнюю проверку, а не гарантированное наличие. FarmChunkClient поддерживается опционально. Генерации по сиду нет.


В версии 1.2.5 добавлены 12 видов живой рыбы, змей и костегрыз. Выбирай отдельные виды в категориях «Рыбы» и «Монстры» или в соответствующих биомах, включая океан. На миникарте рыбы отмечены синим, монстры — красным. Shift+ЛКМ по метке показывает подходящую наживку для рыбы или текущее здоровье монстра. Единый радиус обнаружения — 200 м, обновление каждые 0,5 с; отображаются только загруженные игрой существа с учётом фильтра тумана войны. Новые виды выключены по умолчанию. Мод не загружает дополнительные чанки и не меняет спавн. Исправлен выход больших чисел за рамки кластеров на большой карте.
