// KeyConflictTestHooks.cs - KydlCore 1.3.0: hooks for the lab tests of the key conflict window and the hub key fallback

using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Features.Hub.Domain;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Presentation.Hub;
using KydlCore.Ui;
using UnityEngine;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that run the real <see cref="KeyScan" />, <see cref="KeyConflictRules" /> and
///     <see cref="KeyConflictWindow" /> in game. The conflict is made on the lab's own config file (a second key with
///     the lab key's shortcut, F14); the hub key fallback runs with a fake "taken" set and its own marker file.
/// </summary>
internal static class KeyConflictTestHooks
{
    private static KyKey _twin;

    /// <summary>
    ///     Makes a second KyKey on the lab key's shortcut (F14), puts the lab's config file into the scan and returns
    ///     "conflicts N" for what the real scan finds.
    /// </summary>
    [TestHook("kc.conflictMake")]
    private static string ConflictMake()
    {
        KeyTestHooks.EnsureLabKey();
        if (_twin == null)
        {
            using ExpectedWarning expected = ModLog.ExpectWarning("KyKey: key clash");
            _twin = KyKey.Bind(KeyTestHooks.LabConfig, "Lab", "Lab Key Twin", new KeyboardShortcut(KeyCode.F14),
                "KydlCore lab twin key");
        }

        _twin.Setting.Value = new KeyboardShortcut(KeyCode.F14);
        if (!KeyScan.TestConfigs.Contains(KeyTestHooks.LabConfig))
        {
            KeyScan.TestConfigs.Add(KeyTestHooks.LabConfig);
        }

        string result = ConflictCount();
        ModLog.Verbose($"KeyConflictTestHooks.ConflictMake: returns {result}");
        return result;
    }

    /// <summary>
    ///     Gives the lab key and its twin a situation each (the twin must exist: kc.conflictMake first). op different:
    ///     "pump" and "kiln"; op same: both "pump"; op none: both everywhere. Returns what the real scan finds.
    /// </summary>
    [TestHook("kc.conflictContext")]
    private static string ConflictContext(string op)
    {
        KeyTestHooks.LabKey.Context(op == "none" ? null : "pump");
        string twin = op == "same" ? "pump" : "kiln";
        _twin.Context(op == "none" ? null : twin);
        string result = ConflictCount();
        ModLog.Verbose($"KeyConflictTestHooks.ConflictContext({op}): returns {result}");
        return result;
    }

    /// <summary>
    ///     Compares the sorting order of the KydlCore UI panel with the highest one of the game's canvases (also the
    ///     inactive ones). Returns "panel N game M in front true", so the menus draw over the game's own windows.
    /// </summary>
    [TestHook("kc.uiInFront")]
    private static string UiInFront()
    {
        VisualElementProbe();
        int panel = (int)UiKit.Settings.sortingOrder;
        int game = int.MinValue;
        foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (canvas.gameObject.scene.IsValid() && canvas.sortingOrder > game)
            {
                game = canvas.sortingOrder;
            }
        }

        string result = $"panel {panel} game {game} in front {panel > game}";
        ModLog.Verbose($"KeyConflictTestHooks.UiInFront: returns {result}");
        return result;
    }

    // makes sure the panel exists (UiKit builds it on first use)
    private static void VisualElementProbe()
    {
        ModLog.Verbose($"KeyConflictTestHooks.VisualElementProbe: root {(UiKit.Root != null ? "ready" : "missing")}");
    }

    /// <summary>What the real scan finds now: "conflicts N" and each shortcut, for example "conflicts 1 F14".</summary>
    [TestHook("kc.conflictCount")]
    private static string ConflictCount()
    {
        List<KeyConflict> found = KeyConflictRules.Find(KeyScan.Collect());
        string result = $"conflicts {found.Count}";
        foreach (KeyConflict conflict in found)
        {
            result += " " + conflict.Text;
        }

        ModLog.Verbose($"KeyConflictTestHooks.ConflictCount: returns {result}");
        return result;
    }

    /// <summary>Opens the conflict window like the world entry does. Returns "window open" or "no window".</summary>
    [TestHook("kc.conflictOpen")]
    private static string ConflictOpen()
    {
        string result = KeyConflictWindow.Open() != null ? "window open" : "no window";
        ModLog.Verbose($"KeyConflictTestHooks.ConflictOpen: returns {result}");
        return result;
    }

    /// <summary>
    ///     Gives the twin key a shortcut on the hub key (F6): op same: F6, op shift: LeftShift + F6. Returns what the
    ///     real scan finds: "conflicts 1 F6" or "conflicts 0".
    /// </summary>
    [TestHook("kc.keyNoteTwin")]
    private static string KeyNoteTwin(string op)
    {
        ConflictMake();
        using ExpectedWarning expected = ModLog.ExpectWarning("KyKey: key clash");
        _twin.Setting.Value = op == "shift"
            ? new KeyboardShortcut(KeyCode.F6, KeyCode.LeftShift)
            : new KeyboardShortcut(KeyCode.F6);
        string result = ConflictCount();
        ModLog.Verbose($"KeyConflictTestHooks.KeyNoteTwin({op}): returns {result}");
        return result;
    }

    /// <summary>
    ///     Takes the lab's config file out of the scan, so the next tests see no conflict. Returns "clean".
    /// </summary>
    [TestHook("kc.conflictClean")]
    private static string ConflictClean()
    {
        KeyScan.TestConfigs.Clear();
        KeyConflictHost.ForgetTold();
        KeyTestHooks.LabKey?.Context(null);
        _twin?.Context(null);
        if (_twin != null)
        {
            _twin.Setting.Value = KeyboardShortcut.Empty; // later tests: the lab key is the only F14
        }

        if (KeyTestHooks.LabKey != null)
        {
            KeyTestHooks.LabKey.Setting.Value = new KeyboardShortcut(KeyCode.F14);
        }

        ModLog.Verbose("KeyConflictTestHooks.ConflictClean: lab keys back (F14 / none), not scanned any more");
        return "clean";
    }

    /// <summary>
    ///     Runs the hub key fallback with a pretend "F6 is taken" (and "F8 is taken" for op bothTaken) and the lab's
    ///     own marker file. op fresh: no marker, key F6; op again: marker kept, key F6; op bothTaken: no marker, F6 and
    ///     F8 taken; op restore: key F6, marker deleted. Returns "hub key X".
    /// </summary>
    [TestHook("kc.hubKeyFallback")]
    private static string HubKeyFallbackRun(string op)
    {
        string marker = KeyFiles.Path("hub-key-lab-marker.txt");
        var taken = new HashSet<string> { "F6" };
        if (op == "bothTaken")
        {
            taken.Add("F8");
        }

        if (op != "again")
        {
            File.Delete(marker);
        }

        ModSettings.HubKey.Value = KeyCode.F6;
        using ExpectedWarning expected = ModLog.ExpectWarning("HubKeyFallback:"); // F6 is only pretended to be taken
        KeyCode now = op == "restore" ? KeyCode.F6 : HubKeyFallback.Apply(taken, marker);
        string result = $"hub key {now}";
        ModLog.Verbose($"KeyConflictTestHooks.HubKeyFallbackRun({op}): returns {result}");
        return result;
    }
}
