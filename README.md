# KydlCore

The shared base of all KydlDev mods: one menu (the KY hub, F6), one look, and the KY-Items category in the hammer. It has no gameplay of its own; your mod manager installs it together with the mods that need it.

## Features
- **KY hub (F6):** one window for every KydlDev mod, with its settings and its own pages. A change applies at once. Esc closes it, and your character does not move while it is open.
- **Key check:** when you enter a world, a window lists KydlDev keys that clash with another mod or with the game's own controls, and lets you press a new key right there.
- **KY-Items:** a hammer category for all KydlDev build pieces, and a tab that lists every item and piece these mods add.
- **Translations:** every KydlDev mod can be translated, its settings page included.
- **Gamepad:** the hub opens with LT + LB + Select. Not tested with a real controller yet.
- **Flight recorder:** when something goes wrong, KydlCore writes a short report of the last two minutes that you can add to a bug report.

## Settings
In the hub, or in `BepInEx/config/com.kydldev.KydlCore.cfg`:

| Setting | Default | What it does |
|---|---|---|
| HubKey | F6 | Opens and closes the hub. It moves to F8 once if another mod already uses F6 |
| Hub Gamepad Combo | LT + LB + Select | The same on a gamepad |
| KY-Items View | List | List or Grid |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The Diagnostics section sets how much the flight recorder keeps.

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Translate a mod
Each mod writes `BepInEx/config/<Mod>/translation/English.json` when the game starts. Copy it to the name of your game language (`German.json`, `French.json` ...) and translate the texts on the right of each line. A line you leave out stays English.

## Multiplayer
You can join a server that does not have KydlCore. If the server has it, both need exactly the same version. The other KydlDev mods say on their own page who needs them.

## For mod makers
Hub pages (`KyHub`), items and pieces (`KyItems`, `KyPrefabs`), keys (`KyKey`), admin check (`KyAdmin`), network messages (`KyRpc`), translated settings (`KyConfigText`), start-up of a mod (`KyModInstaller`), bleeding (`KyBleed`), outlines (`KyOutline`), a 3D viewer (`KyViewer`) and logging (`ModLog`, `FlightRecorder`). The code comments describe each of them.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem and attach `BepInEx/LogOutput.log`, plus the newest file in `BepInEx/cache/KydlCore/flight/` if there is one.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
