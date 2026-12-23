# Changelog

## 1.3.0

### New
- Less work per frame for every KydlDev mod while debug logging is off: a debug line that nobody writes is refused before KydlCore looks up which mod asked.
- The log never holds the full address of a Discord webhook any more: every line a KydlDev mod writes shows `/api/webhooks/(hidden)` instead. Whoever has such an address can post in that channel, and players share their logs.
- Webhook addresses on the F6 settings pages are hidden behind a blurred strip, so they cannot be read in a video or on a picture. An eye beside the box shows the address; another click hides it again. Empty boxes and all other texts stay as they were.
- The texts of a mod's config entries (name, description, section) can be translated: a mod calls `KyConfigText.Register(Config)` once and the F6 hub page shows the translated texts from the mod's translation file (`config/<Mod>/translation/English.json` lists every section name, setting name, description and drop-down value; a player copies it to German.json and so on). The .cfg file itself is never changed: keys and values stay English. KydlCore's own settings are translatable this way too.
- The tab names of the hub (General, DebugLog, Settings, KY-Items, Materials and a mod's own tabs, registered with `KyConfigText.RegisterTabs`) are translated the same way.
- For mod authors: new shared helpers so a mod needs less own code: `KyMaterials`, `KyConversions`, `KyDrops`, `KyTrade`, `KyCreatures`, `KyLocations`, `KyVegetation`, recipe, skill and status-effect config (`KyRecipeConfig`, skill and status-effect settings) and `KyClock`, a clock a test can set (built on the `TimeProvider` package, embedded in KydlCore.dll).
- Every caught exception is written to the log with its exact error (type and message), so a failure can be found from the log alone.
- `KyMaterials.ConvertHdrp` puts a model's HDRP/Lit materials (colour, normal and mask maps) onto one of the game's own shaders, so a model made in Unity's HDRP shows with the right textures in Valheim. `KyHdrpOptions` chooses whether the mask map is used.
- `KyOutline` draws a coloured ring around a creature (through walls or not), follows it while it moves and can be switched on and off. It uses the first asset bundle of KydlCore (the `KydlCore/Outline` shader). FocusFollowedPlayer's glow and SteveTheTroll's rage ring use it instead of two copies of the same code.
- `KyViewer`: one shared 3D view for every mod that shows a model on its F6 page (turn, move, zoom, reset, own buttons). Before, every mod had a copy of it.
- `KyBleed`: one shared bleeding effect for every KydlDev weapon. A creature has one bleeding at a time, also when weapons of two mods hit it. It always has exactly its number of ticks, also when the game stood still for a moment, and creatures hit by one swing lose their health in different frames, so a big fight does not stutter.
- For mod authors: `TestLabSupport.ConfigTextsMissing`, `ConfigTextCount` and `ConfigTextShown` check that every shown setting has its texts.
- `KyKey`: one shared way for a mod to read its keyboard key. A mod binds a shortcut setting once (`KyKey.Bind`) and asks `Pressed`, `Held`, `Released` and `Label`; KydlCore reads the key (with the keys held with it), only acts while a player is in the world and the game takes input (not in chat, the console, a menu or a text box), answers once per frame, writes the key as text for hover texts and warns in the log when two keys of KydlDev mods are the same shortcut. `KyKey.BlockingVanillaUse()` marks a key that includes the Use key (for example Shift+E): while it is held the game's own interact does not run, so the player does not also sit or open the chest.
- `KyKeyHint.Shortcut`: a key hint row can show a mod's own `KyKey` (with the keys held with it) and follows the setting live, not only a plain KeyCode.
- Mods can open one settings tab (`KyHub.OpenGroup`), hide one (`KyHub.SetGroupVisible`, e.g. an Admin tab for admins only) and one key hint row (`KyKeyHint.Visible`).
- `KyAdmin`: one admin check for every KydlDev mod. `KyAdmin.IsLocalAdmin` tells a mod whether this player may see admin controls, `KyAdmin.IsAdmin(sender)` whether the sender of a mod's network message is an admin (on the server this is the check that counts). The game's own check on a player's PC compares the exact text `Steam_<id>` with the admin list, so an admin written in adminlist.txt as the bare number (the usual form, which the server accepts) was not treated as an admin on the own PC. KydlCore uses the server's own answer (sent at login and when adminlist.txt changes) and reads the list the way the server does. KyBoatStoolChests and CargoToGo use it.
- A key can remember a press (`KyKey.Remembered`, `Take`, `Pending`): the game reads its controls one step after the key goes down, so KydlCore keeps the press until the mod takes it. `KyKey.SimulatePress` lets a test press a key without a keyboard.
- The KY hub key moves from F6 to F8 on its own when another mod already uses F6 (once, and only while the key is still the default F6; set it back in the KydlCore settings if you want F6).
- When you enter a world, a window lists every KydlDev key that is the same key as another setting (of any mod) and lets you press a new key for it right there. The new key is saved in that mod's config and works at once. "Do not remind me" keeps the window away until the conflicts change.
- Only keys that really get in each other's way are listed: the same key counts as a conflict when one of them works everywhere (menu keys like F6) or both work in the same situation. A key that only acts in one place (for example Alt+E at a pump) does not clash with another mod's Alt+E at a kiln. Mods tell KydlCore the situation with `KyKey.Context("pump")`.
- The conflict window also knows the game's own controls (Inventory, Sit, Map and so on), with the keys you set in the game's settings: a KydlDev key that works everywhere and is also one of them is a conflict. A key that replaces a game action on purpose in one situation (reloading a musket) is not.
- When the last conflict is solved, the window closes by itself after 30 seconds. After you picked a new key it says whether anything else uses that key.
- A key you change while playing is checked too, in the F6 menu, a config file or the game's settings: a new conflict opens the window as soon as no other window is open.
- The F6 menu shows a line under a key setting: the settings it is in conflict with, or those that may also react to the key because they use it with other keys held (E and Shift+E). That line is only a hint and never opens the window.
- Keys that another mod keeps as text (`LeftShift + G`) are compared too, and one mod whose settings cannot be read no longer stops the check of all the others.
- A key observer (on by default) notes when a KydlDev mod and another mod read the same key in the same frame in a situation that can be the same, and stores it in `BepInEx/cache/KydlCore/keys/observed-key-clashes.txt`; those pairs then show up in the conflict window. Create `keys/observer-off.txt` to switch it off. It sees `Input.GetKeyDown` and `ZInput.GetKeyDown`, so it is a hint.
- `keys/known-keys.txt` lists keys of other mods that cannot be seen from their config (for example Shift+E of Shift Fill From Storage); players can add lines. All these files live in `BepInEx/cache/KydlCore/keys/`.
- If the KY hub key (F6, or F8 after the fallback) is also used by another plugin, a warning is logged at start and the key is listed in the conflict window.
- When two keys of one mod share the main key and one needs more keys held (P and Alt+P), pressing the longer one no longer also presses the shorter one.
- The F6 menu and every other window of KydlCore's UI kit now draw in front of the game's own windows (inventory, crafting, map, the Escape menu). Before, they could be hidden behind them.
- A mod that reads its own shortcut setting (not a `KyKey`) can still tell the conflict window where the key acts: `KyKey.DeclareContext(setting, "situation")`.

### Fixed
- A long text on the settings page, such as a recipe with four materials, ran past its text box. The box is as wide as its text now, and a longer text goes on in the next line instead of being cut off.
- The name of a setting beside a wide text box was cut off with "..."; it goes on in the next line now.
- Joining a server with a different version of a KydlDev mod showed only "Incompatible version". The dialog now names the mod and both versions (for example "KydlCore may not be higher than version 1.2.4. You have version 1.3.0."), and says so when no KydlDev mod differs (then the game itself or another mod does). The same text is written to the log.

### Changed
- For mod authors: code that nearly every KydlDev mod had as its own copy is in KydlCore now: `KyModInstaller` (start, stop, F6 page, features), `KyBundles` (asset bundles), `KyPatches` (game patches; one that fails says what is missing and the others go on), `KyMovedSettings` (the value of a setting that moved or was renamed), `KyFonts`, `KyClips` and `KyEffects`.
- A config file of a KydlDev mod that you save outside the game is read at once by KydlCore, for every KydlDev mod; the mods do not watch their own files any more.
- For mod authors: public fields of the shared types are properties, public events use `EventHandler<T>`, public constants are properties where possible, optional parameters are overloads, `ICommand<T>` is the `Command<T>` base class and some `out` parameters are tuple returns. Every KydlDev mod is rebuilt against 1.3.0.
- The old KY-Items sources (`KyItems.Register` and the build category scan) are gone: every mod contributes with `KyItems.Contribute`.
- The shared code was cleaned and split into smaller classes with no change for players.

### Testing
- Unit tests: 1060 passed.
- Integration tests: 58 passed.
- Mutation tests (Stryker): 95.6% over 53 rule files, every one of them at 85% or more; line coverage 99.2%.
- Visual tests: 6 (the F6 pages General and DebugLog, a webhook address hidden and shown, the KY-Items grid and the key conflict window, photographed in game and looked at; no icon changed).
- TestLab (DrakesTestLab): 3 full runs in a row, 21 of 21 tests each, on the release DLL. The KydlCore suite needs no other mod installed.

## 1.2.4

### Changed
- The translation files of a mod are in `config/<Mod>/translation/` (was `config/<Mod>-translation/`), so everything of a mod stays in its own config folder. An existing `<Mod>-translation` folder is moved there once at the first start, with the language files inside.

### Fixed
- A mod that calls `Loc.Register` more than once (SteveTheTroll registers its UI texts and its hub texts separately) lost every table but the last: the second call replaced the first. English worked because the words were handed to the game at once, but after a language change (or with the game in another language) only the last table was put back, so most texts showed as `[key]`. The tables of one mod are now merged. Found with a game running in French.
- Mod texts could show their bare key in brackets (for example `[mymod_tab_name]`) instead of the English text for some players. The game's own [key] replacement now also works inside longer texts (`[a]: [b]`), and `Loc.T` repairs its own result, so it no longer depends on the order of patches or on another mod that clears the game's text table.

### Docs
- README: a Translations section; the FAQ has a new question, how to translate a KydlDev mod.

### Testing
- Unit tests: 685 passed (the translation files, the `[key]` repair and the merged tables).
- Integration tests: 48 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build with the other KydlDev mods switched on, all green (the release requirement).
- Visual tests: 0 (no icon or view changed).

## 1.2.3

### Changed
- For mod authors: `PlayerId`, `OperationResponse<T>` and `ValidationResult` compare by value (`==`, `!=`, `Equals`) without boxing.
- For mod authors: `CommandDispatcher`, `FeatureRegistry`, `ManualClock` and `OperationResponse<T>.Success` have overloads instead of optional parameters, and the three `TestCleanupRules` distances are read-only properties instead of constants. Existing mods keep working; a mod rebuilt against 1.2.3 needs no code change.
- The shared code is tidier and logs more with the debug log on (throttled, so the game does not slow down). Nothing changes for players.

### Testing
- Unit tests: 655 passed.
- Integration tests: 39 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build with the other KydlDev mods switched on, all green (the release requirement).
- Visual tests: 0 (no icon or view changed).

## 1.2.2

### Changed
- The KY-Items build category now works side by side with any other mod that adds its own Hammer categories: KydlCore numbers its category above every category the game lists, adds its names and tabs only when they are not there yet, and runs its category code after the other mods'. Each tab shows once, whoever made it. The KY-Items tab and its pieces are checked in every TestLab run.
- KydlCore no longer looks for or works with any particular third-party modding library; the old item scan for mods that were not yet moved to KydlCore is gone (every KydlDev mod now registers its items with KydlCore).

### New
- For mod authors: `ConfigManagerRefresh.Rebuild()` - makes the F1 configuration manager list a setting your mod bound or removed while its window is open (no close and reopen). Works with the BepInEx, Valheim and shudnal managers. Call it from your own Update, not from OnGUI. Tested in game through SuperSoundSliderThingPlus (its TestLab suite and by hand); it has no KydlCore test of its own.
- For mod authors: `KyRpc` - a mod's own network message (register a handler once; KydlCore puts it into every world session; send to the server, to everybody or to one player).

### Testing
- New unit tests for the category numbers (4 tests); a new check that the built KydlCore.dll references only the game, Unity, BepInEx, Harmony and .NET.
- Unit tests: 654 passed.
- Integration tests: 39 passed.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build, all green (the release requirement). The gamepad hub test no longer depends on how many tabs the profile has.
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 1.2.1

### Fixed
- A mod's item or text could show its bare key in brackets (for example `[stevethetroll_slippers]` in the crafting menu) when the game's text table did not hold the word at that moment. The text is now taken from the mod's own table in that case, so it never shows the key.

### Testing
- New test hooks `kc.itemsLook`, `kc.itemsKnown`, `kc.pickupFor`, `kc.unlockPopups`, `kc.popupsIdle` and `kc.craftMenu*` look at every item of a mod in the lab (name, description, icon, shared icons) and check that the game teaches its recipes and pieces and shows its "New crafting recipe" / "New build piece" popups when a fresh character picks up the materials (no "nocost" cheat).
- Unit tests: 650 passed.
- Integration tests: 38 passed.
- Coverage of the testable code: 98.4%. Mutation testing (Stryker): 96.3% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 1.2.0

### New
- Gamepad support
  - Open the KY hub with LT + LB + Select (changeable: `[General] Hub Gamepad Combo`: LT + LB + Select, LT + LB + Y, L3 + R3 or None). Move between controls with the D-pad, A presses and B goes back.
  - Key-hint panels (for example the musket's) show the gamepad button glyphs too.
  - Controller support is offered, but it has not been tested with a real controller yet (only with simulated button presses in the test lab).
- For mod authors: gamepad
  - `KyPadCombo` (a gamepad combo a player can change: hold LT + LB and press a button; `Bind`, `Down()`, `Held()`; two mods with the same combo are reported in the log).
  - `KyPadMask` (a mod claims a gamepad control while it needs it, so the game does not act on it too) and `KyKeyHint.PadCombo` (key hint rows with the combo's gamepad marks).
  - `KyKeyHint.GamepadButton`, `KyKeyHints.Redraw()`, `KydlCore.Ui.UiPad` (gamepad marks, focus ring, submit and adjust for a mod's own UI elements) and `UiScroll.Reveal`. Nothing was removed or renamed.
- For mod authors: KydlCore's own versions of what the KydlDev mods used from a third-party modding library
  - `KyNetwork` (version check on joining a server and server-decided admin settings, through the built-in ServerSync), `ConfigurationManagerAttributes`, `ConfigOrder` and mod texts through the game's own localization (`Loc`).
  - `KyPrefabs` (clone, add and find prefabs; `WhenVanillaAvailable` runs the action at once when the vanilla prefabs are already loaded, otherwise on the next ObjectDB copy), `KyIcons` (icons drawn from a prefab) and the KY-Items game side (items, recipes and pieces added by KydlCore itself, the "KY-Items" Hammer tab).
  - `KyStatusEffects`, `KySkills` (skill numbers stay the same as before, so skill levels are kept; `SetIcon` for an icon made later), `KyKeyHints` (key hints for a held item, keyboard and mouse), `FeatureRules` and a public `GameClock`.

### Changed
- KydlCore no longer needs a third-party modding library.
- For mod authors: a mod that requires KydlCore 1.2.0 no longer gets that library through KydlCore; it must use the replacements above.

### Fixed
- The name of a skill made with KySkills showed as `skill_-1977943704` when the skill went up a level (in the message, in the skills screen and on the skill's status effects). The name now shows in every place. The mods with their own skills (GunPowdered, WhipItUp) get the fix from this version.
- A null reference error in the game's input-hint update each time a key-hint panel was shown.

### Testing
- Unit tests: 650 passed.
- Integration tests: 38 passed.
- Property-based tests (FsCheck, included in the unit tests above): 26 property checks with generated inputs.
- Coverage of the testable code: 98.4%. Mutation testing (Stryker): 96.3% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 13.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 11 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 1.1.3
- New for mod authors: ServerSync is part of KydlCore (namespace `KydlCore.ServerSync`: `ConfigSync`, `SyncedConfigEntry<T>`, `CustomSyncedValue<T>`). A config entry added with `AddConfigEntry` is synced from the server to every client, and admin-only entries need no other library. A mod that uses it must require KydlCore 1.1.3.

## 1.1.2
- New: KY-Items has a grid view (4 square icons per row with name and prefab) next to the list; switch at the top right, remembered in `[General] KY-Items View`.
- New: a Materials tab in the KY hub for deposits and crafting ingredients (`KyKind.Material`).
- New for mod authors: `ModLog.ExpectWarning` marks warnings a test provokes on purpose, so they do not count as failures.
- New for mod authors' TestLab suites: the start-of-test arena cleanup removes dropped items, creatures, and logs, stumps and pieces that were not in the world template, and puts back terrain a test changed.
- Changed for mod authors: `KyPage.Sections` and `KySection.Rows` are read-only lists; sections and rows are added with `Section(...)`, `Value(...)`, `Slider(...)` and the other builder methods as before. A mod that reads them must be rebuilt against this version.
- Fixed: mods that look up a game item prefab right when the game is ready (`KyPrefabs.WhenVanillaAvailable` / `VanillaPrefabsAvailable`) found nothing at game start, because KydlCore sent the signal before the game had filled its item list. It now comes after. GunPowdered's musket could not make its bullet because of this.
- Changed: every method logs on entry and on each return when the debug log is on; per-frame lines are throttled, so a log stays readable. Less log spam overall (the flight recorder's echo and repeated network lines are throttled).
- Fixed: Valheim could hang at start because the log listener wrote log lines about itself without end.
- Fixed: logged values stay on one line, and a logged value containing the text "CHECK OFF" no longer counts as a failed check.
- Fixed: the UI kit compiles again in a mod's own Unity project.

### Testing
- Unit tests: 570 passed. Integration tests: 39 passed.
- Coverage of the testable code: 98.4%. Mutation testing (Stryker): 96.3% of the mutants are caught by the tests.
- SonarQube: no Medium or High impact issue.
- DrakesTestLab: the KydlCore suite green 3 times in a row on this build, and GunPowdered's full suites on top of it.

## 1.1.1
- New: in the KY hub (F6) every settings category of a mod has its own tab, for every mod. Categories that belong together share one tab (for example all "Staff of Protection - ..." sections of ComfortMagicBubbles). "General" comes first and "DebugLog" last, also when a mod has tabs of its own (they sit in between). A mod with a single category keeps its one "Settings" tab.
- New for mod authors: `KyHub.SetGroupPanel` puts a panel of the mod's own at the end of one settings tab and can leave out the plain entries of the sections that panel draws itself (they stay in the F1 menu and the cfg file); `KyHub.RemoveGroupPanel` takes it away again. An overload with `atTop` puts the panel above the entries instead, and `KyHub.SetGroupPage` does the same with a declarative page (buttons and notes, like `AddPage`), so a mod's own actions share the tab of their config category instead of a second tab with the same name.
- Changed: every page in the KY hub is now shown with KydlCore's own text sizes, font and text colours, also a page a mod builds itself (before, such a page could be shown with bigger text than the Settings pages). A size, font or text colour a mod sets is replaced.
- Fixed: on a Settings page, a value that a mod keeps in step with another one now follows at once. Example: the `Hex` box of a colour row did not change while the Red / Green / Blue sliders were moved.

### Testing
- Unit tests: 543 passed. Integration tests: 36 passed.
- Property-based tests (FsCheck, included in the unit tests above): 23 property checks with generated inputs.
- Coverage of the testable code: 98.3%. Mutation testing (Stryker): 96.3% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 13.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 8 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 1.1.0
- New for mod authors: the flight recorder. `FlightRecorder.Track(component, label, facts)` keeps the last two minutes of a creature or object (position, speed, health, AI target, network owner, whether its zone is loaded, the mod's own facts); `FlightRecorder.Dump(reason)`, `Note`, `Untrack`, `LastDumpPath` and `TrackedCount` complete it. It is always on, in memory only.
- It writes a report file to `BepInEx/cache/KydlCore/flight/` only when something goes wrong: a failed DrakesTestLab test, a CHECK OFF, an error of a KydlDev mod, or a mod's own `FlightRecorder.Dump`. At most 30 files per game start; files older than 3 days and everything beyond the newest 100 are removed at game start. Attach such a file to a bug report.
- New for mod authors: `ModLog.State`, `ModLog.Decision`, `ModLog.Every` and `ModLog.IsDue` (debug lines as before, and always on the flight recorder's timeline, even with the debug log off).
- New settings in the `[Diagnostics]` section (hub Settings tab): `FlightSampleSeconds` (1 s), `FlightWindowSeconds` (120 s), `FlightMaxDumps` (30), `FlightKeepDays` (3), `FlightKeepFiles` (100). They only size the recorder; it cannot be switched off.
- Nothing was removed or renamed: mods built for KydlCore 1.0.0 keep working. A server that runs 1.1.0 needs the same version on every player who has KydlCore (exact match).
- Tested in game with the full TestLab suite (8 tests, including the new flight recorder test): 3 green runs in a row on 2026-11-08; no errors from this mod, all 13 KydlDev mods loaded together.

## 1.0.0
- Tested in game with the full TestLab suite (7 tests): 3 green runs in a row on 2026-11-05, plus the ecosystem run with all 12 KydlDev mods loaded together.
- New for mod authors: PieceLearning (learn a build piece with the game's normal "new piece" message, check known pieces / items).
- Settings pages: a setting name that is too long is cut with "..." instead of running under its slider, long text values
  (webhook URLs) stay inside their box, and sliders are about 10 % shorter with a gap to the name. New mod icon.
- KydlDev spec layout; KY-Items: registry with namespaced contributions (KyItems.Contribute / Withdraw / FindById), duplicates rejected; KyHub.HasTab; KydlCore can no longer be switched off (no EnableAll); exact network version, joins servers without KydlCore (VersionCheckOnly). Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
- First version (project created 2026-10-29). Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
