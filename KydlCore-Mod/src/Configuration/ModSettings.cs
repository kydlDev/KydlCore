// ModSettings.cs - All settings in one place (user rule, every mod): * PLAYER CONFIG (BepInEx entries below, bound once from Plug

using System.Diagnostics.CodeAnalysis;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible",
    Justification =
        "Set once while the plugin starts (or swapped by tests); the other mods read them, so they cannot be readonly")]
internal static class ModSettings
{
    // [General] NO EnableAll (MIGRATION_DECISIONS B12, user 2026-11-03): KydlCore and everything it does by default can
    // never be switched off
    /// Opens / closes the KY hub (D-015, PLAN T-030). F6 is not bound by the game: a scan of the game assemblies for
    /// KeyCode.F6 (287) finds it only in ZInput's KeyCode -> InputSystem.Key conversion table, never as a button or a
    /// Input.GetKey call (2026-10-30). Read where it is used (PROJECT_RULES 17), never cached.
    public static ConfigEntry<KeyCode> HubKey;

    /// <summary>
    ///     D-176 (user 2026-11-28): the gamepad combo that opens / closes the hub (game button names: hold the first
    ///     ones, press the last; "None" = no combo). Default LT + LB + Select/Back: the game blocks its map on that
    ///     combo and opens its console on LT + LB + Start. A list, so it is chosen with the gamepad too.
    /// </summary>
    public static ConfigEntry<string> HubPadCombo;

    /// <summary>D-176: the combos the hub's gamepad setting offers.</summary>
    internal static readonly string[] PadCombos =
        { PadRules.DefaultCombo, "JoyLTrigger+JoyLBumper+JoyButtonY", "JoyLStick+JoyRStick", "None" };

    // [General] how the KY-Items / Materials pages show the prefabs (user 2026-11-19, D-096): a list, or a grid of big
    // icons
    internal static ConfigEntry<ItemsView> KyItemsView;

    /// <summary>[DebugLog] Enable: KydlCore's own verbose log lines (off by default; TestLab turns it on).</summary>
    public static ConfigEntry<bool> DebugLog;


    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    // -----------------------------------
    public static readonly Tunable<float> ExampleSpeed = new("Example", "ExampleSpeed", 1f, 0f, 10f,
        "Example dev-only value (0-10, with a range as PROJECT_RULES 11 asks): replace or remove. Read it with " +
        "ModSettings.ExampleSpeed.Value.");

    // [Diagnostics] the flight recorder (Features\Diagnostics, user 2026-11-06): always on; these only size it
    public static readonly Tunable<float> FlightSampleSeconds = new("Diagnostics", "FlightSampleSeconds", 1f, 0.25f,
        10f,
        "Flight recorder: seconds between two samples of every tracked object and of the environment (0.25-10 s). A " +
        "change starts a fresh recording.");

    public static readonly Tunable<int> FlightWindowSeconds = new("Diagnostics", "FlightWindowSeconds", 120, 30, 600,
        "Flight recorder: how many seconds of history a dump holds (30-600 s). A change starts a fresh recording.");

    public static readonly Tunable<int> FlightMaxDumps = new("Diagnostics", "FlightMaxDumps", 30, 1, 200,
        "Flight recorder: the most dump files written per game start (1-200), so a repeating problem never fills the " +
        "disk.");

    public static readonly Tunable<int> FlightKeepDays = new("Diagnostics", "FlightKeepDays", 3, 1, 30,
        "Flight recorder: dumps older than this many days are removed at game start (1-30 days).");

    public static readonly Tunable<int> FlightKeepFiles = new("Diagnostics", "FlightKeepFiles", 100, 10, 1000,
        "Flight recorder: at most this many dump files are kept; the oldest go first, at game start (10-1000 files).");

    /// Expected outcome: every player entry is bound (returns that check).
    public static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        HubKey = c.Bind("General", "HubKey", KeyCode.F6,
            "Opens / closes the KY hub, the one menu of every KydlDev mod. Pick any key from the list; None = the " +
            "hub has no key. Takes effect at once.");
        HubPadCombo = c.Bind("General", "Hub Gamepad Combo", PadRules.DefaultCombo, new ConfigDescription(
            "Opens / closes the KY hub on a gamepad: hold the first buttons and press the last one (default: hold LT " +
            "+ LB and press Select / Back). "
            + "In the hub: D-pad or left stick moves, A picks, left / right change sliders, B goes back, LB / RB " +
            "switch tabs, LT / RT switch mods, the right stick scrolls. "
            + "None = no gamepad combo. Controller support has not been tested with a real controller.",
            new AcceptableValueList<string>(PadCombos)));
        KyItemsView = c.Bind("General", "KY-Items View", ItemsView.List,
            "How the KY-Items and Materials pages of the hub show the prefabs: List (small icon, name and id per " +
            "line) or Grid (four big icons per row with the name and the prefab name under each). The button at " +
            "the top right of those pages switches it too.");
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        HubKey.SettingChanged += (s, e) =>
            ModLog.Info($"Config: HubKey = {HubKey.Value} (read on every key check, so the change applies at once)");
        ModLog.Verbose($"Config: bound (hub key {HubKey.Value}, debug log {DebugLog.Value})");
        HubPadCombo.SettingChanged += (s, e) =>
            ModLog.Info($"Config: Hub Gamepad Combo = {HubPadCombo.Value} (read on every check, applies at once)");
        return HubKey != null && HubPadCombo != null && KyItemsView != null && DebugLog != null;
    }
}

/// <summary>How the KY-Items pages show the prefabs ([General] KY-Items View).</summary>
internal enum ItemsView
{
    List,
    Grid
}
