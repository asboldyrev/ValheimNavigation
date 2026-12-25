# ValheimNavigation

A client-side navigation toolkit for Valheim: a configurable compass, enhanced world map, pin management and optional resource layers. Built on ValheimModCore.

## Features

- **Compass:** camera or player heading, cardinal directions, optional azimuth, saved-pin icons, names and horizontal distances. Choose tracked pins, all available pins or none. Adjust size, width, offset, angular span and distance.
- **Enhanced world map:** player and cursor X/Z coordinates, copy controls, category filters, pin list, search by name, coordinate jump, zoom and centering.
- **Pin editor:** create or edit your own standard pins, choose local colors, mark completed pins and select compass targets. Native pin format, fog and cartography are preserved.
- **Navigation tools:** straight-line distance ruler and one temporary destination, including direction and distance on the compass.
- **Optional resource layers:** 27 types across ores, special resources, plants, dungeons, settlements, spawners and landmarks. Individual filters, native icons, configurable grouping and object cards.
- **Availability tracking:** last-known status and check time for supported resources, manual depleted/restore actions, optional display of exhausted resources.
- **Optional FarmChunk integration:** existing farm pins in the list and compass; 64 × 64 m sector outlines (green for loaded, amber for pending) when fresh server statistics are available.

## Installation

Install with r2modman or Thunderstore Mod Manager. Required dependencies are BepInExPack for Valheim and ValheimModCore 0.2.1 (or a compatible later version). For manual installation place ValheimNavigation.dll in BepInEx/plugins after installing the dependencies.

Client-side only: no Navigation server installation is required. FarmChunkClient is optional; the sector adapter was tested with 0.7.4. If another compass or map UI mod overlaps with Navigation, disable the conflicting feature or use Navigation's vanilla map fallback.

## Quick start

Open Escape → Mod settings → ValheimNavigation. Settings are organized into Compass, Compass targets, World map, Map layers and Hotkeys. Existing config keys are retained when upgrading from experimental versions.

- Open the large map and expand the pin list to select compass targets.
- Double-click empty terrain to create a standard pin in the enhanced editor.
- Copy coordinates with the copy controls or Ctrl+C over the map; use X/Z to jump to coordinates.
- Use the ruler to measure straight-line distance; use the goal control to choose a temporary destination.
- Enable Map layers in the map information panel, then select the object types to display. Use Shift+left click (also Alt+left click) on a resource marker to inspect actual group members, copy coordinates, center, set a goal or create a pin.
- Enable FarmChunk sectors in the layer browser if FarmChunkClient is installed. If its map pins are disabled, open its F2 statistics panel to obtain data.

The three configurable hotkeys (toggle compass, track pin under cursor, clear temporary goal) are unassigned by default.

## Data and limitations

Resource collection is **off by default**. When enabled, it observes nearby loaded objects (100 m horizontal radius, roughly ten-second scan cycle). Explored-only mode is the default; explicitly enabling all observed objects can show nearby loaded objects behind fog. This is not a seed-based map generator or a line-of-sight detector.

Resource positions and availability are last-known observations, not a guarantee of remaining quantities. Some prefab variants or locations may not be detected; underground dungeon interiors are excluded from surface observations. Objects harvested while disconnected may remain stale. Skull/ancient-root quantities are not inferred. Manual exhausted marks can be reversed. Farm sectors require fresh authorized statistics from FarmChunkClient; Navigation sends no extra requests.

Tracking, colors and resource data are stored locally per world and character under BepInEx/config/ValheimNavigation. Native pin saves and cartography remain compatible; additional metadata is local. Temporary goals are session-only. Ordinary pin category visibility is retained within a session. No seed generation, external data upload or world mutations are performed by Navigation.

The enhanced map can be disabled to restore the vanilla interface. Mouse and keyboard are the intended controls. Development builds were tested in-game by the author; not every resource variant, hardware configuration or other mod combination has been verified. Performance across different PCs remains to be evaluated. Report reproducible problems with your game/mod versions and BepInEx log.

## Source and feedback

[Source code](https://github.com/asboldyrev/ValheimNavigation) · [Roadmap](https://github.com/asboldyrev/ValheimNavigation/blob/release/1.0.0/docs/ROADMAP.md) · [Issues](https://github.com/asboldyrev/ValheimNavigation/issues)

MIT license. Original implementation; game sprites are referenced at runtime. English, Russian and German UI.

## Русский

ValheimNavigation — клиентский мод для навигации: компас, улучшенная карта, координаты, поиск и редактор меток, линейка, временные цели и дополнительные слои ресурсов. Установка на сервер не требуется. Необходим ValheimModCore 0.2.1.

Настройки: Esc → Настройки модов → ValheimNavigation. Слои выключены по умолчанию. Включай нужные категории в панели карты, Shift+ЛКМ открывает карточку объекта. Состояние ресурса отражает последнюю проверку, а не гарантированное наличие. FarmChunkClient поддерживается опционально. Генерации по сиду нет.
