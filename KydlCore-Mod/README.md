# KydlCore

Shared runtime for all KydlDev mods: one UI root and theme, the KY hub window (F6; the one menu of every KydlDev mod) and the KY-Items category and registry.

## Features
- **KY hub (F6):** one window for every KydlDev mod. Row 1 lists the installed mods, row 2 their tabs (settings, the mod's own pages). Escape closes it; your character does not move while it is open.
- **Settings pages:** every KydlDev mod's player settings as switches, sliders, drop-downs and key pickers, with live reload (a change applies at once).
- **KY-Items:** the hammer category of all KydlDev build pieces and a tab listing every item and piece the installed KydlDev mods add (shown only when such a mod is installed). It works side by side with the hammer categories other mods add.
- **Gamepad:** the KY hub opens with LT + LB + Select (changeable) and works with the D-pad, A and B. Controller support is offered but has not been tested with a real controller yet.
- **Shared look:** dark panels, gold accents, one font for every KydlDev menu.
- **Flight recorder:** when something goes wrong (an error of a KydlDev mod, a failed self-check) KydlCore writes a short report file with what the tracked creatures and the game were doing in the last two minutes, so a bug report can include it. It only keeps this in memory until then.

## How to use
- Press **F6** in game (changeable: `[General] HubKey`).
- KydlCore has no gameplay of its own: install it together with the KydlDev mods that need it (your mod manager does this for you).
- KydlCore is always on: it has no on / off switch, because every KydlDev mod relies on it.

## Configuration
`BepInEx/config/com.kydldev.KydlCore.cfg` (or the hub's Settings tab):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | HubKey | F6 | Opens / closes the KY hub (None = no key) |
| General | Hub Gamepad Combo | LT + LB + Select | Opens / closes the KY hub on a gamepad: LT + LB + Select, LT + LB + Y, L3 + R3 or None |
| General | KY-Items View | List | How the KY-Items and Materials pages of the hub show the prefabs: List or Grid |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |
| Diagnostics | FlightSampleSeconds | 1 | Flight recorder: seconds between two samples (0.25-10) |
| Diagnostics | FlightWindowSeconds | 120 | Flight recorder: seconds of history a report holds (30-600) |
| Diagnostics | FlightMaxDumps | 30 | Most report files written per game start (1-200) |
| Diagnostics | FlightKeepDays | 3 | Reports older than this many days are removed at game start (1-30) |
| Diagnostics | FlightKeepFiles | 100 | Most report files kept; the oldest go first (10-1000) |

Edits to the file are picked up while the game runs.

## Translations

Every KydlDev mod writes its English texts to `BepInEx/config/<Mod>/translation/English.json` at each game start. To translate a mod, copy that file next to itself, name the copy after the game language (`German.json`, `French.json` ...), and translate the texts on the right of each line; leave the keys on the left alone. The texts are used when you select that language in the game. A text your file does not have stays English. Only English comes with the mods; your own files stay on your PC.

A mod can also have its config entry texts translated: its settings page in F6 and F1 shows the texts of the mod's translation file.

## Multiplayer
KydlCore can be installed on your game only: you can join a server without it. When the server has it too, both must have exactly the same version.
The KydlDev gameplay mods themselves must be on every player and the server (each says so in its own description).

## For mod makers (KydlDev mods)
Hub tabs: `KyHub.AddTab / AddPage / RemoveTab / HasTab / ConfigEntries`. KY-Items: `KyItems.Contribute(new KyContribution { Id = "<modid>:<item>", ... })`
(duplicate ids are rejected), `KyItems.Withdraw(id)`, `KyItems.All / FindById / Changed`.
Config menu: `ConfigManagerRefresh.Rebuild()` makes the F1 configuration manager list a setting the mod bound or removed while its window is open (call it from your own Update, not from OnGUI; the KY hub page refreshes itself). Network: `KyRpc` is a mod's own message (register a handler once, send to the server, everybody or one player).
Diagnostics: `FlightRecorder.Track(component, label, () => facts)` for every creature or object the mod moves, `FlightRecorder.Dump(reason)` from a watchdog,
`FlightRecorder.Note / Untrack`; `ModLog.State / Decision / Every / IsDue` write debug lines and feed the recorder's timeline.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`. If `BepInEx/cache/KydlCore/flight/` holds a newer report file, attach that too.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
