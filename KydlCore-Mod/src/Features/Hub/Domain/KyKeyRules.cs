// KyKeyRules.cs - KydlCore 1.3.0 (user 2026-12-18: mods must not decide how a key is read; one tested helper)

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     KydlCore 1.3.0 (user 2026-12-18): the game-free decisions of <see cref="KydlCore.Common.KyKey" />, unit tested:
///     how a key and the keys held with it are written for the player, when a key press may act at all, and which two
///     settings are the same shortcut.
/// </summary>
internal static class KyKeyRules
{
    /// <summary>The key name of "no key" (BepInEx KeyCode.None).</summary>
    internal const string None = "None";

    /// <summary>
    ///     The keys held first, then the key itself, joined with '+'; left and right Shift / Ctrl / Alt read the same
    ///     ("Shift+E"). Empty for no key.
    /// </summary>
    internal static string Label(string main, IEnumerable<string> held)
    {
        string label = string.IsNullOrEmpty(main) || main == None
            ? string.Empty
            : string.Join("+", (held ?? Enumerable.Empty<string>()).Append(main).Select(Short));
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.Label", CoreLog.Brief, $"KyKeyRules.Label(main={main}): returns '{label}'");
        }

        return label;
    }

    /// <summary>
    ///     May a key press act now: there is a local player and the game takes input (no chat, console, menu or text
    ///     box open). Expected outcome: false in every other case.
    /// </summary>
    internal static bool MayAct(bool hasPlayer, bool takesInput)
    {
        bool may = hasPlayer && takesInput;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.MayAct", CoreLog.Brief,
                $"KyKeyRules.MayAct(player={hasPlayer}, input={takesInput}): returns {may}");
        }

        return may;
    }

    /// <summary>
    ///     Is shortcut A more specific than B: the same key, and A is held with every key B is held with plus at least
    ///     one more (Alt+P over P)? Then a press of A is not also a press of B. Left and right Shift / Ctrl / Alt are
    ///     the same key.
    /// </summary>
    internal static bool Supersedes(string mainA, IEnumerable<string> heldA, string mainB, IEnumerable<string> heldB)
    {
        bool result = false;
        if (!string.IsNullOrEmpty(mainA) && mainA != None && mainA == mainB)
        {
            var a = new HashSet<string>((heldA ?? Enumerable.Empty<string>()).Select(Short));
            var b = new HashSet<string>((heldB ?? Enumerable.Empty<string>()).Select(Short));
            result = a.Count > b.Count && b.IsSubsetOf(a);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.Supersedes", CoreLog.Brief,
                $"KyKeyRules.Supersedes(a={mainA}, b={mainB}): returns {result}");
        }

        return result;
    }

    /// <summary>
    ///     A shortcut as a compare text: modifiers sorted, left / right the same; null for no key. Two settings with
    ///     the same compare text are the same shortcut.
    /// </summary>
    internal static string Key(string main, IEnumerable<string> held)
    {
        string result = null;
        if (!string.IsNullOrEmpty(main) && main != None)
        {
            string[] mods = (held ?? Enumerable.Empty<string>()).Select(Short).OrderBy(m => m, StringComparer.Ordinal)
                .ToArray();
            result = string.Join("+", mods.Append(main));
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.Key", CoreLog.Brief, $"KyKeyRules.Key(main={main}): returns '{result}'");
        }

        return result;
    }

    /// <summary>
    ///     Every pair of owners that use the same shortcut ("A and B both use Shift+E"), in the order of
    ///     <paramref name="keys" />. Owners with no key never clash. An empty list = no clash.
    /// </summary>
    internal static List<string> Clashes(KeyValuePair<string, string>[] keys)
    {
        var lines = new List<string>();
        var firstOwner = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; keys != null && i < keys.Length; i++)
        {
            string text = keys[i].Value;
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            if (firstOwner.TryGetValue(text, out string other))
            {
                lines.Add($"{other} and {keys[i].Key} both use {text}");
            }
            else
            {
                firstOwner[text] = keys[i].Key;
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(
                $"KyKeyRules.Clashes: {(keys == null ? 0 : keys.Length)} key(s) -> {lines.Count} clash(es)");
        }

        return lines;
    }

    /// <summary>
    ///     The remembered-press state after one frame (the WSADMounts pattern, KydlCore 1.3.0): a key-down lasts one
    ///     frame but the game's controls are read in the physics step, so a press is kept until it is taken. Not active
    ///     = nothing is kept (a press on foot must not wait for the next ride); a new key-down while active is kept;
    ///     otherwise the old state stays.
    /// </summary>
    internal static bool NextPending(bool pending, bool active, bool down)
    {
        bool next = active && (pending || down);
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.NextPending", CoreLog.Brief,
                $"KyKeyRules.NextPending(pending={pending}, active={active}, down={down}): returns {next}");
        }

        return next;
    }

    private static string Short(string key)
    {
        string name = key.Replace("Left", string.Empty).Replace("Right", string.Empty);
        bool modifier = name == "Shift" || name == "Control" || name == "Alt";
        string shown = modifier ? name.Replace("Control", "Ctrl") : key;
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyKeyRules.Short", CoreLog.Brief, $"KyKeyRules.Short({key}): returns {shown}");
        }

        return shown;
    }
}
