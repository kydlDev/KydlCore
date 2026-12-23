// KyFonts.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in SteveTheTroll and WaterAndTarPools)

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Core;
using TMPro;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in SteveTheTroll and WaterAndTarPools). The fonts the game has loaded,
///     by name, for a text the player writes in the world (a sign). A menu never uses this: its fonts are KydlCore's.
/// </summary>
public static class KyFonts
{
    private static readonly string[] EmojiFonts = { "NotoEmoji-Regular SDF", "NotoEmoji-Light SDF" };
    private static readonly Dictionary<string, TMP_FontAsset> ByName = new();
    private static string _emoji;
    private static bool _emojiSearched;

    /// <summary>
    ///     The game's font with emoji, made usable in a &lt;font&gt; tag. Expected outcome: its name, null when the
    ///     game has none.
    /// </summary>
    public static string Emoji
    {
        get
        {
            if (!_emojiSearched)
            {
                _emojiSearched = true;
                _emoji = Array.Find(EmojiFonts, name => Find(name) != null);
                if (_emoji != null)
                {
                    MaterialReferenceManager.AddFontAsset(ByName[_emoji]);
                }

                ModLog.Verbose($"KyFonts.Emoji: found '{_emoji ?? "<none>"}'");
            }

            return _emoji;
        }
    }

    /// <summary>The names of the loaded fonts, sorted; searched on first use.</summary>
    public static IReadOnlyList<string> Names()
    {
        if (ByName.Count == 0)
        {
            Refresh();
        }

        var names = ByName.Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        if (CoreLog.Due("KyFonts.Names", CoreLog.Normal))
        {
            ModLog.Verbose($"KyFonts.Names: returns {names.Count}");
        }

        return names;
    }

    /// <summary>
    ///     The font with this name; the loaded fonts are searched again when it is not known (or was unloaded).
    ///     Expected outcome: null for no name and for a font the game does not have.
    /// </summary>
    public static TMP_FontAsset Find(string name)
    {
        TMP_FontAsset font = null;
        bool known = !string.IsNullOrEmpty(name) && ByName.TryGetValue(name, out font) && font != null;
        if (!known && !string.IsNullOrEmpty(name))
        {
            Refresh();
            ByName.TryGetValue(name, out font);
        }

        if (CoreLog.Due("KyFonts.Find", CoreLog.Brief))
        {
            ModLog.Verbose($"KyFonts.Find: '{name}' known={known}, found={font != null}");
        }

        return font;
    }

    /// <summary>Searches the loaded fonts again. Expected outcome: how many there are.</summary>
    public static int Refresh()
    {
        ByName.Clear();
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (!string.IsNullOrEmpty(font.name) && !ByName.ContainsKey(font.name))
            {
                ByName[font.name] = font;
            }
        }

        ModLog.Verbose($"KyFonts.Refresh: {ByName.Count} font(s): {string.Join(", ", ByName.Keys)}");
        return ByName.Count;
    }
}
