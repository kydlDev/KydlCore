// KeyConflictRules.cs - KydlCore 1.3.0 (user 2026-12-19): which key settings of the loaded plugins are the same
// shortcut, which hub key to use when F6 is taken, and when the conflict window is shown. No game types: unit tested.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>One key setting of a loaded plugin (a KeyCode or KeyboardShortcut entry).</summary>
internal sealed class KeyOwner
{
    internal KeyOwner(string id, string modName, string text, bool ours, object handle, string context = null)
    {
        CoreLog.Every("KeyOwner.KeyOwner", CoreLog.Brief, $"KeyOwner.KeyOwner({id})");
        Id = id;
        ModName = modName;
        Text = text;
        Ours = ours;
        Handle = handle;
        Context = context;
    }

    /// <summary>
    ///     Where the key acts: null = everywhere, all the time (a global key like the hub key); otherwise the name of
    ///     the one situation it works in ("riding", "pump"). Two contextual keys only clash in the SAME context.
    /// </summary>
    internal string Context { get; }

    /// <summary>"Mod/Section/Key": what the log and the window show.</summary>
    internal string Id { get; }

    /// <summary>The plugin's name.</summary>
    internal string ModName { get; }

    /// <summary>The shortcut as a compare text (<see cref="KyKeyRules.Key" />); never empty here.</summary>
    internal string Text { get; }

    /// <summary>True for a KydlDev plugin: its key may be changed in the conflict window.</summary>
    internal bool Ours { get; }

    /// <summary>The game side's own object for this setting (the config entry); the rules never look at it.</summary>
    internal object Handle { get; }

    /// <summary>The game's own name of the control; null for a setting of a mod.</summary>
    internal string Button { get; set; }

    /// <summary>True for a control of the game itself.</summary>
    internal bool Game => Button != null;

    /// <summary>True when the key holds the game's Use back while it is held (KyKey.BlockingVanillaUse).</summary>
    internal bool BlocksUse { get; set; }
}

/// <summary>Two or more settings that are the same shortcut, at least one of them a KydlDev key.</summary>
internal sealed class KeyConflict
{
    internal KeyConflict(string text, IReadOnlyList<KeyOwner> owners)
    {
        CoreLog.Every("KeyConflict.KeyConflict", CoreLog.Brief, $"KeyConflict.KeyConflict({text})");
        Text = text;
        Owners = owners;
    }

    /// <summary>The shared shortcut (compare text).</summary>
    internal string Text { get; }

    /// <summary>Every setting that uses it, in the order they were found.</summary>
    internal IReadOnlyList<KeyOwner> Owners { get; }
}

/// <summary>The game-free decisions of the key conflict window and the hub key fallback.</summary>
internal static class KeyConflictRules
{
    /// <summary>The key the hub starts with (setting default).</summary>
    internal const string HubDefault = "F6";

    /// <summary>The key the hub moves to when <see cref="HubDefault" /> is taken.</summary>
    internal const string HubFallback = "F8";

    private static readonly string[] GlobalKeys =
    {
        "Insert", "Delete", "Home", "End", "PageUp", "PageDown", "Pause", "ScrollLock", "Print", "Backspace"
    };

    /// <summary>
    ///     Every shortcut used by two or more settings where at least one is a KydlDev key. Settings with no key (empty
    ///     text) are ignored. An empty list = no conflict.
    /// </summary>
    internal static List<KeyConflict> Find(IEnumerable<KeyOwner> owners)
    {
        var found = new List<KeyConflict>();
        foreach (IGrouping<string, KeyOwner> group in (owners ?? Enumerable.Empty<KeyOwner>())
                 .Where(o => !string.IsNullOrEmpty(o.Text)).GroupBy(o => o.Text, StringComparer.Ordinal))
        {
            KeyOwner[] list = group.ToArray();
            KeyOwner[] clashing = list.Where(a => list.Any(b => !ReferenceEquals(a, b) && Clash(a, b))).ToArray();
            if (clashing.Length > 1)
            {
                found.Add(new KeyConflict(group.Key, clashing));
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyConflictRules.Find: {found.Count} conflict(s)");
        }

        return found;
    }

    /// <summary>
    ///     Do two settings on the same shortcut get in each other's way? Only when at least one is a KydlDev key AND
    ///     they act in the same situation: either one works everywhere (no context), or both name the same context.
    ///     Alt+E for "fill a kiln" and Alt+E at a pump never fire on the same thing, so they do not clash. For a
    ///     control of the game see <see cref="KeySharingRules.TakesGameKey" />.
    /// </summary>
    internal static bool Clash(KeyOwner a, KeyOwner b)
    {
        bool together = a.Game || b.Game
            ? KeySharingRules.TakesGameKey(a, b)
            : SameSituation(a.Context, b.Context);
        bool clash = together && (a.Ours || b.Ours);
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyConflictRules.Clash", CoreLog.Brief,
                $"KeyConflictRules.Clash({a.Id} [{a.Context ?? "global"}], {b.Id} [{b.Context ?? "global"}]): {clash}");
        }

        return clash;
    }

    // a key without a situation works everywhere
    private static bool SameSituation(string one, string other)
    {
        bool same = one == null || other == null || one == other;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyConflictRules.SameSituation", CoreLog.Brief,
                $"KeyConflictRules.SameSituation({one}, {other}): returns {same}");
        }

        return same;
    }

    /// <summary>
    ///     The context of a key of ANOTHER mod, which says nothing about it. Function keys and the editing block
    ///     (Insert, Home, ...) are menu / toggle keys that work all the time: null = global. Every other key (letters,
    ///     digits, arrows, space, mouse) is taken as an action key of its own situation: "other:" + the mod.
    /// </summary>
    internal static string ContextForUnknown(string text, string modName)
    {
        string main = (text ?? string.Empty).Split('+').Last();
        bool global = GlobalKeys.Contains(main, StringComparer.Ordinal) || IsFunctionKey(main);
        string context = global ? null : "other:" + modName;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyConflictRules.ContextForUnknown({text}, {modName}): returns {context ?? "global"}");
        }

        return context;
    }

    /// <summary>Expected outcome: true for F1 to F15.</summary>
    private static bool IsFunctionKey(string key)
    {
        const int lastFunctionKey = 15;
        bool number = int.TryParse(key.StartsWith("F", StringComparison.Ordinal) ? key.Substring(1) : string.Empty,
            out int n);
        bool isFunctionKey = number && n >= 1 && n <= lastFunctionKey;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyConflictRules.IsFunctionKey({key}): returns {isFunctionKey}");
        }

        return isFunctionKey;
    }

    /// <summary>
    ///     What the window shows for a setting: "Mod / Key" (the section is left out: "GameProbe / ScreenshotKey").
    /// </summary>
    internal static string Display(KeyOwner owner)
    {
        string[] parts = owner.Id.Split('/');
        string text = parts.Length >= 2 ? $"{owner.ModName} / {parts[parts.Length - 1]}" : owner.Id;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyConflictRules.Display", CoreLog.Brief, $"KeyConflictRules.Display: returns '{text}'");
        }

        return text;
    }

    /// <summary>
    ///     What "do not remind me" stores for a KydlDev setting: its id and its shortcut (a new key asks again).
    /// </summary>
    internal static string DismissKey(KeyOwner owner)
    {
        string key = owner.Id + "|" + owner.Text;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KeyConflictRules.DismissKey", CoreLog.Brief,
                $"KeyConflictRules.DismissKey: returns '{key}'");
        }

        return key;
    }

    /// <summary>
    ///     The conflicts the player still wants to hear about: those with at least one KydlDev setting that is not in
    ///     <paramref name="dismissed" /> (<see cref="DismissKey" /> texts).
    /// </summary>
    internal static List<KeyConflict> Visible(IEnumerable<KeyConflict> conflicts, ISet<string> dismissed)
    {
        var visible = (conflicts ?? Enumerable.Empty<KeyConflict>())
            .Where(c => c.Owners.Any(o => o.Ours && (dismissed == null || !dismissed.Contains(DismissKey(o)))))
            .ToList();
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyConflictRules.Visible: {visible.Count} conflict(s) not dismissed");
        }

        return visible;
    }

    /// <summary>
    ///     The hub key to use. The player's key stays whatever it is, except: still the default, never moved before,
    ///     another plugin uses it and the fallback is free -> the fallback. <paramref name="taken" /> holds the compare
    ///     texts of the keys of the OTHER plugins.
    /// </summary>
    internal static string HubKeyFor(string current, bool alreadyMoved, ISet<string> taken)
    {
        string chosen = current;
        bool onlyDefaultTaken = taken != null && taken.Contains(HubDefault) && !taken.Contains(HubFallback);
        bool move = onlyDefaultTaken && !alreadyMoved && current == HubDefault;
        if (move)
        {
            chosen = HubFallback;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"KeyConflictRules.HubKeyFor(current={current}, alreadyMoved={alreadyMoved}): returns {chosen}");
        }

        return chosen;
    }

    /// <summary>
    ///     Show the window now? Only in the frame a world was entered (no player before, a player now) and when a
    ///     conflict is left that the player did not dismiss.
    /// </summary>
    internal static bool ShouldShow(bool hadPlayer, bool hasPlayer, int visibleConflicts)
    {
        bool show = !hadPlayer && hasPlayer && visibleConflicts > 0;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KeyConflictRules.ShouldShow(had={hadPlayer}, has={hasPlayer}): returns {show}");
        }

        return show;
    }
}
