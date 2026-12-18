// KyKey.cs - SHARED (KydlCore 1.3.0; user 2026-12-18: "mods don't have control on how it is implemented")

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0; user 2026-12-18: a mod must not decide how its key is read). One keyboard shortcut of a
///     mod action: a BepInEx <see cref="KeyboardShortcut" /> setting bound once, read with the shortcut's own
///     IsDown / IsPressed / IsUp (modifiers included), only while a local player exists and the game takes input
///     (no chat, console, menu or text box), the same answer for every call in one frame, the readable text for hover
///     texts, and a warning in the log when two keys of any KydlDev mod are the same shortcut. The gamepad way of an
///     action stays <see cref="KyPadCombo" />.
///     Not run in game yet: BoatStoolChests moves to it after its key test passes.
/// </summary>
public sealed class KyKey
{
    private static readonly List<KyKey> All = new();

    // Player.TakeInput is protected: false while chat, console, menu or a text box has the input
    private static readonly Func<Player, bool> TakesInput =
        AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));

    private readonly ModContext _ctx;
    private bool _down;
    private int _frame = -1;

    private KyKey(ModContext ctx, ConfigEntry<KeyboardShortcut> setting, string id)
    {
        ModLog.Every("KyKey.KyKey", CoreLog.Brief, "KyKey.KyKey");
        _ctx = ctx;
        Setting = setting;
        Id = id;
    }

    /// <summary>"Mod/Section/Key" of the setting: what the log and the clash warning use.</summary>
    public string Id { get; }

    /// <summary>The shortcut setting.</summary>
    public ConfigEntry<KeyboardShortcut> Setting { get; }

    /// <summary>The shortcut as people read it ("Shift+E"); empty for no key.</summary>
    public string Shown => KyKeyRules.Label(Setting.Value.MainKey.ToString(),
        Setting.Value.Modifiers.Select(m => m.ToString()));

    /// <summary>
    ///     Binds the shortcut setting <paramref name="section" /> / <paramref name="key" /> (default
    ///     <paramref name="defaultKey" />) for <paramref name="what" /> ("Opens the stool chest"). Expected outcome:
    ///     the key (never null).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static KyKey Bind(ConfigFile config, string section, string key, KeyboardShortcut defaultKey, string what)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        string description = $"{what}. A key, with the keys held with it (for example LeftShift+E)."
                             + " Set it to None for no key.";
        ConfigEntry<KeyboardShortcut> setting = config.Bind(section, key, defaultKey, description);
        var bound = new KyKey(ctx, setting, $"{ctx.Name}/{section}/{key}");
        lock (All)
        {
            All.Add(bound);
        }

        setting.SettingChanged += (_, _) =>
        {
            ModLog.Info(ctx, $"KyKey: {bound.Id} is now {bound.Shown}");
            KyKeyHints.Redraw();
            WarnClashes();
        };
        ModLog.Verbose(ctx, $"KyKey: {bound.Id} bound - {bound.Shown}");
        int clashes = WarnClashes();
        ModLog.Verbose(ctx, $"KyKey.Bind: returns {bound.Id} ({clashes} clash(es))");
        return bound;
    }

    /// <summary>
    ///     Did the whole shortcut go down this frame (the keys held with it were down)? The same answer for every call
    ///     in one frame. Expected outcome: true on the press frame only, never while the game takes no input.
    /// </summary>
    public bool Pressed()
    {
        if (_frame == Time.frameCount)
        {
            ModLog.Every("KyKey.Pressed:cached", CoreLog.Brief, $"KyKey.Pressed: {Id} returns {_down} (same frame)");
            return _down;
        }

        _frame = Time.frameCount;
        KeyboardShortcut shortcut = Setting.Value;
        _down = shortcut.MainKey != KeyCode.None && MayAct() && shortcut.IsDown();
        if (_down)
        {
            ModLog.Info(_ctx, $"KyKey: {Id} pressed ({Shown})");
        }
        else
        {
            ModLog.Every("KyKey.Pressed:" + Id, CoreLog.Brief, $"KyKey.Pressed: {Id} returns false ({Shown})");
        }

        return _down;
    }

    /// <summary>Is the whole shortcut held now? Expected outcome: false for no key or while the game takes no input.</summary>
    public bool Held()
    {
        KeyboardShortcut shortcut = Setting.Value;
        bool held = shortcut.MainKey != KeyCode.None && MayAct() && shortcut.IsPressed();
        ModLog.Every("KyKey.Held:" + Id, CoreLog.Brief, $"KyKey.Held: {Id} returns {held}");
        return held;
    }

    /// <summary>Did the main key of the shortcut go up this frame? Expected outcome: false for no key.</summary>
    public bool Released()
    {
        KeyboardShortcut shortcut = Setting.Value;
        bool up = shortcut.MainKey != KeyCode.None && shortcut.IsUp();
        ModLog.Every("KyKey.Released:" + Id, CoreLog.Brief, $"KyKey.Released: {Id} returns {up}");
        return up;
    }

    /// <summary>
    ///     The shortcut for a hover text ("Shift+E"): only the key text, the caller adds the brackets and colour.
    /// </summary>
    public string Label()
    {
        string label = Shown;
        ModLog.Every("KyKey.Label:" + Id, CoreLog.Brief, $"KyKey.Label: {Id} returns '{label}'");
        return label;
    }

    private string CompareText()
    {
        KeyboardShortcut shortcut = Setting.Value;
        string text = KyKeyRules.Key(shortcut.MainKey.ToString(), shortcut.Modifiers.Select(m => m.ToString()));
        ModLog.Every("KyKey.CompareText:" + Id, CoreLog.Brief, $"KyKey.CompareText: {Id} returns '{text}'");
        return text;
    }

    private static bool MayAct()
    {
        Player player = Player.m_localPlayer;
        bool may = KyKeyRules.MayAct(player != null, player != null && TakesInput(player));
        ModLog.Every("KyKey.MayAct", CoreLog.Brief, $"KyKey.MayAct: returns {may}");
        return may;
    }

    /// <summary>Logs a warning for every two keys that are the same shortcut. Expected outcome: the number of clashes.</summary>
    private static int WarnClashes()
    {
        KeyValuePair<string, string>[] keys;
        lock (All)
        {
            keys = All.Select(k => new KeyValuePair<string, string>(k.Id, k.CompareText())).ToArray();
        }

        List<string> clashes = KyKeyRules.Clashes(keys);
        foreach (string line in clashes)
        {
            ModLog.Warn($"KyKey: key clash - {line}; change one of them in the config");
        }

        ModLog.Every("KyKey.WarnClashes", CoreLog.Brief,
            $"KyKey.WarnClashes: returns {clashes.Count} ({keys.Length} key(s))");
        return clashes.Count;
    }
}
