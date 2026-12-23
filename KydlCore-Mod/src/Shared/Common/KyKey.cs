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
///     mod action: a BepInEx <see cref="KeyboardShortcut" /> setting bound once, read with the shortcut's own IsDown /
///     IsPressed / IsUp (modifiers included), only while a local player exists and the game takes input (no chat,
///     console, menu or text box), the same answer for every call in one frame, the readable text for hover texts, and
///     a warning in the log when two keys of any KydlDev mod are the same shortcut. The gamepad way of an action stays
///     <see cref="KyPadCombo" />. Not run in game yet: KyBoatStoolChests moves to it after its key test passes.
/// </summary>
public sealed class KyKey
{
    private static readonly List<KyKey> All = new();

    // Player.TakeInput is protected: false while chat, console, menu or a text box has the input. Built on first use
    // (not in the static constructor): a mod that binds a key in a unit test, outside the game, must not fail because
    // the game class cannot be loaded there.
    private static Func<Player, bool> _takesInput;

    private readonly ModContext _ctx;
    private Func<bool> _activeWhen;
    private bool _blocksUse;
    private string _context;
    private bool _down;
    private int _frame = -1;
    private bool _remembers;
    private string _shown;
    private KeyboardShortcut _shownOf;
    private int _testPresses;

    private KyKey(ModContext ctx, ConfigEntry<KeyboardShortcut> setting, string id)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.KyKey", CoreLog.Brief, "KyKey.KyKey");
        }

        _ctx = ctx;
        Setting = setting;
        Id = id;
    }

    private static Func<Player, bool> TakesInput =>
        _takesInput ??= AccessTools.MethodDelegate<Func<Player, bool>>(
            AccessTools.Method(typeof(Player), "TakeInput"));

    /// <summary>"Mod/Section/Key" of the setting: what the log and the clash warning use.</summary>
    public string Id { get; }

    /// <summary>The shortcut setting.</summary>
    public ConfigEntry<KeyboardShortcut> Setting { get; }

    /// <summary>The shortcut as people read it ("Shift+E"); empty for no key.</summary>
    public string Shown
    {
        get
        {
            // hover texts ask every frame: the text is built again only when the player changed the shortcut
            KeyboardShortcut now = Setting.Value;
            if (_shown == null || !now.Equals(_shownOf))
            {
                _shownOf = now;
                _shown = KyKeyRules.Label(now.MainKey.ToString(), now.Modifiers.Select(m => m.ToString()));
            }

            return _shown;
        }
    }

    /// <summary>
    ///     Is a remembered press waiting to be taken? Expected outcome: false for a key that does not remember.
    /// </summary>
    public bool Pending { get; private set; }

    /// <summary>
    ///     Binds the shortcut setting <paramref name="section" /> / <paramref name="key" /> (default
    ///     <paramref name="defaultKey" />) for <paramref name="what" /> ("Opens the stool chest"). Expected outcome:
    ///     the key (never null).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static KyKey Bind(ConfigFile config, string section, string key, KeyboardShortcut defaultKey, string what)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        string description = $"{what}. In the F6 menu click the button and press the key, with the keys held with it " +
                             $"(for example LeftShift+E); Escape keeps the old one. An empty value in the config " +
                             $"file means no key.";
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("KyKey.Pressed:cached", CoreLog.Brief,
                    $"KyKey.Pressed: {Id} returns {_down} (same frame)");
            }

            return _down;
        }

        _frame = Time.frameCount;
        if (_testPresses > 0)
        {
            _testPresses--;
            _down = true;
            ModLog.Info(_ctx, $"KyKey: {Id} pressed (test press, {_testPresses} left)");
            return _down;
        }

        KeyboardShortcut shortcut = Setting.Value;
        _down = shortcut.MainKey != KeyCode.None && MayAct() && shortcut.IsDown() && !MoreSpecificHeld(shortcut);
        if (_down)
        {
            ModLog.Info(_ctx, $"KyKey: {Id} pressed ({Shown})");
        }
        else if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.Pressed:" + Id, CoreLog.Brief, $"KyKey.Pressed: {Id} returns false ({Shown})");
        }
        else
        {
            // no other case needs anything here
            CoreLog.Verbose("KyKey.Pressed: logging is off, nothing to write");
        }

        return _down;
    }

    // another key of the same mod on the same key with more keys held (P and Alt+P): the more specific one wins,
    // pressing Alt+P must not also press P
    private bool MoreSpecificHeld(KeyboardShortcut mine)
    {
        bool found = false;
        KyKey[] others;
        lock (All)
        {
            others = All.ToArray();
        }

        foreach (KyKey other in others)
        {
            KeyboardShortcut theirs = other.Setting.Value;
            if (other != this && other._ctx == _ctx && theirs.IsPressed() && KyKeyRules.Supersedes(
                    theirs.MainKey.ToString(), theirs.Modifiers.Select(m => m.ToString()),
                    mine.MainKey.ToString(), mine.Modifiers.Select(m => m.ToString())))
            {
                found = true;
                break;
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.MoreSpecificHeld:" + Id, CoreLog.Brief,
                $"KyKey.MoreSpecificHeld: {Id} returns {found}");
        }

        return found;
    }

    /// <summary>
    ///     Is the whole shortcut held now? Expected outcome: false for no key or while the game takes no input.
    /// </summary>
    public bool Held()
    {
        KeyboardShortcut shortcut = Setting.Value;
        bool held = shortcut.MainKey != KeyCode.None && MayAct() && shortcut.IsPressed();
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.Held:" + Id, CoreLog.Brief, $"KyKey.Held: {Id} returns {held}");
        }

        return held;
    }

    /// <summary>Did the main key of the shortcut go up this frame? Expected outcome: false for no key.</summary>
    public bool Released()
    {
        KeyboardShortcut shortcut = Setting.Value;
        bool up = shortcut.MainKey != KeyCode.None && shortcut.IsUp();
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.Released:" + Id, CoreLog.Brief, $"KyKey.Released: {Id} returns {up}");
        }

        return up;
    }

    /// <summary>
    ///     The shortcut for a hover text ("Shift+E"): only the key text, the caller adds the brackets and colour.
    /// </summary>
    public string Label()
    {
        string label = Shown;
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.Label:" + Id, CoreLog.Brief, $"KyKey.Label: {Id} returns '{label}'");
        }

        return label;
    }

    private string CompareText()
    {
        KeyboardShortcut shortcut = Setting.Value;
        string text = KyKeyRules.Key(shortcut.MainKey.ToString(), shortcut.Modifiers.Select(m => m.ToString()));
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.CompareText:" + Id, CoreLog.Brief, $"KyKey.CompareText: {Id} returns '{text}'");
        }

        return text;
    }

    private static bool MayAct()
    {
        Player player = Player.m_localPlayer;
        bool may = KyKeyRules.MayAct(player != null, player != null && TakesInput(player));
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.MayAct", CoreLog.Brief, $"KyKey.MayAct: returns {may}");
        }

        return may;
    }

    /// <summary>
    ///     Test hook kc.keyPress: the next <see cref="Pressed" /> of the key whose id is or ends with
    ///     <paramref name="id" /> is true. Returns the full id, or a "no key" text.
    /// </summary>
    internal static string PressForTests(string id)
    {
        KyKey found;
        lock (All)
        {
            found = All.FirstOrDefault(k => string.Equals(k.Id, id, StringComparison.OrdinalIgnoreCase))
                    ?? All.FirstOrDefault(k => k.Id.EndsWith("/" + id, StringComparison.OrdinalIgnoreCase));
        }

        if (found == null)
        {
            string none = $"no key '{id}' (known: {List()})";
            ModLog.Warn($"KyKey.PressForTests: {none}");
            return none;
        }

        found.SimulatePress();
        ModLog.Verbose($"KyKey.PressForTests: returns {found.Id}");
        return found.Id;
    }

    /// <summary>Test hook kc.keys: every bound key as "id=shown", joined with "; ".</summary>
    internal static string List()
    {
        string text;
        lock (All)
        {
            text = string.Join("; ", All.Select(k => $"{k.Id}={k.Shown}"));
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.List", CoreLog.Brief, $"KyKey.List: returns '{text}'");
        }

        return text;
    }

    /// <summary>
    ///     Says where the key acts: only in this one situation ("riding", "pump"). The key conflict window then only
    ///     warns about another key on the same shortcut that works everywhere or in the SAME situation. A key with no
    ///     context is taken as working everywhere (the safe default). Expected outcome: the same key.
    /// </summary>
    public KyKey Context(string situation)
    {
        _context = string.IsNullOrWhiteSpace(situation) ? null : situation.Trim();
        ModLog.Verbose(_ctx, $"KyKey.Context: {Id} acts in {_context ?? "every situation"}");
        return this;
    }

    /// <summary>
    ///     For a mod that reads its own shortcut setting (not a <see cref="KyKey" />): says where the key acts, like
    ///     <see cref="Context" />, so the key conflict window can tell it from another mod's key on the same shortcut.
    ///     The mod keeps reading the key its own way. Expected outcome: nothing changes for a null entry.
    /// </summary>
    public static void DeclareContext(ConfigEntry<KeyboardShortcut> setting, string situation)
    {
        KeySituations.Declare(setting, situation);
        ModLog.Verbose("KyKey.DeclareContext: a shortcut setting");
    }

    /// <summary>Same, for a setting that is one key without held keys.</summary>
    public static void DeclareContext(ConfigEntry<KeyCode> setting, string situation)
    {
        KeySituations.Declare(setting, situation);
        ModLog.Verbose("KyKey.DeclareContext: a key setting");
    }

    /// <summary>Does the key of this setting hold the game's Use back? Expected outcome: false for no KyKey.</summary>
    internal static bool BlocksUse(ConfigEntryBase entry)
    {
        bool blocks;
        lock (All)
        {
            blocks = All.Any(k => ReferenceEquals(k.Setting, entry) && k._blocksUse);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.BlocksUse", CoreLog.Brief, $"KyKey.BlocksUse: returns {blocks}");
        }

        return blocks;
    }

    /// <summary>The situation the key was bound to with <see cref="Context" />; null = everywhere.</summary>
    internal static string ContextOf(ConfigEntryBase entry)
    {
        string context = null;
        lock (All)
        {
            context = All.FirstOrDefault(k => ReferenceEquals(k.Setting, entry))?._context;
        }

        context ??= KeySituations.Of(entry);

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.ContextOf", CoreLog.Brief, $"KyKey.ContextOf: returns {context ?? "everywhere"}");
        }

        return context;
    }

    /// <summary>
    ///     The key remembers a press until <see cref="Take" /> uses it. The game reads its controls in the physics
    ///     step, but a key-down lasts one frame: KydlCore looks at the key every frame and keeps the press for the next
    ///     control frame (WSADMounts' attack key). Expected outcome: the same key.
    /// </summary>
    public KyKey Remembered()
    {
        ModLog.Verbose(_ctx, $"KyKey.Remembered: {Id} (no active check)");
        return Remembered(null);
    }

    /// <summary>
    ///     Same as <see cref="Remembered()" />, but a press is only kept while <paramref name="activeWhen" /> is true
    ///     (for example while the player rides); when it is false the press is forgotten. Expected outcome: the same
    ///     key.
    /// </summary>
    public KyKey Remembered(Func<bool> activeWhen)
    {
        _remembers = true;
        _activeWhen = activeWhen;
        ModLog.Verbose(_ctx,
            $"KyKey.Remembered: {Id} keeps a press until Take() ({(activeWhen == null ? "always" : "while active")})");
        return this;
    }

    /// <summary>
    ///     For tests (TestLab hooks): the key behaves as if it went down in the next frame, with no keyboard needed. A
    ///     key that remembers keeps that press until <see cref="Take" /> as for a real one. Expected outcome: the same
    ///     key.
    /// </summary>
    public KyKey SimulatePress()
    {
        _testPresses++;
        ModLog.Info(_ctx, $"KyKey: test press queued for {Id} ({Shown})");
        return this;
    }

    /// <summary>
    ///     Uses the remembered press: true once per press, then false until the key goes down again. Expected outcome:
    ///     false when no press is waiting.
    /// </summary>
    public bool Take()
    {
        bool taken = Pending;
        Pending = false;
        if (taken)
        {
            ModLog.Verbose(_ctx, $"KyKey.Take: {Id} press used ({Shown})");
        }

        return taken;
    }

    /// <summary>
    ///     Every frame (KydlCore Plugin.Update): updates the remembered press of every key that remembers. Expected
    ///     outcome: the number of keys that wait for a Take.
    /// </summary>
    internal static int TickRemembered()
    {
        KyKey[] keys;
        lock (All)
        {
            keys = All.Where(k => k._remembers).ToArray();
        }

        int waiting = 0;
        foreach (KyKey key in keys)
        {
            bool active = key._activeWhen == null || key._activeWhen();
            bool down = key.Pressed();
            key.Pending = KyKeyRules.NextPending(key.Pending, active, down);
            if (key.Pending)
            {
                waiting++;
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.TickRemembered", CoreLog.Brief,
                $"KyKey.TickRemembered: returns {waiting} ({keys.Length} remembering key(s))");
        }

        return waiting;
    }

    /// <summary>
    ///     Marks this key as one that includes the game's Use key (for example Shift+E): while it is held the game's
    ///     own interact does not run (<c>KyKeyUsePatch</c>), so the player does not also sit, open a chest or switch a
    ///     door. Expected outcome: the same key.
    /// </summary>
    public KyKey BlockingVanillaUse()
    {
        _blocksUse = true;
        ModLog.Verbose(_ctx, $"KyKey.BlockingVanillaUse: {Id} holds back the game's Use while it is held");
        return this;
    }

    /// <summary>
    ///     Is a key that blocks the game's Use held now? Expected outcome: false when no such key is held.
    /// </summary>
    internal static bool UseBlocked()
    {
        bool blocked = false;
        lock (All)
        {
            for (int i = 0; i < All.Count && !blocked; i++)
            {
                blocked = All[i]._blocksUse && All[i].Held();
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.UseBlocked", CoreLog.Brief, $"KyKey.UseBlocked: returns {blocked}");
        }

        return blocked;
    }

    /// <summary>
    ///     Logs a warning for every two keys that are the same shortcut. Expected outcome: the number of clashes.
    /// </summary>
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

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyKey.WarnClashes", CoreLog.Brief,
                $"KyKey.WarnClashes: returns {clashes.Count} ({keys.Length} key(s))");
        }

        return clashes.Count;
    }
}
