// GameText.cs - Puts the mods' English texts (Loc.Register) into the game's own Localization (KydlCore 1.2.0, D-104)

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     Puts the mods' English texts (Loc.Register) into the game's own Localization (KydlCore 1.2.0, D-104).
///     Localization.AddWord and its result cache are private (assembly_guiutils, decompiled 2026-11-26): reached by
///     reflection once. The game clears its table on every SetupLanguage (startup, language change), so the patch on
///     SetupLanguage adds every table again (English only, rule 15).
/// </summary>
internal static class GameText
{
    private static MethodInfo _addWord;
    private static FieldInfo _cache;

    /// <summary>
    ///     Adds every registered table to <paramref name="localization" />. Expected outcome: the number of words
    ///     added.
    /// </summary>
    internal static int AddAll(Localization localization)
    {
        int added = 0;
        List<KeyValuePair<string, Dictionary<string, string>>> tables = ModContexts.EnglishTables();
        foreach (KeyValuePair<string, Dictionary<string, string>> t in tables)
        {
            added += Add(localization, t.Value);
        }

        added += AddOverlays(localization);
        ModLog.Verbose(
            $"GameText: {added} word(s) of {tables.Count} mod(s) added to the game's localization " +
            $"({(localization == null ? "<none>" : localization.GetSelectedLanguage())})");
        return added;
    }

    /// <summary>
    ///     Adds one mod's table when the game's Localization already exists (a mod that registers after the game set
    ///     its language). Expected outcome: the number of words added (0 before the game made its Localization).
    /// </summary>
    internal static int AddIfLoaded(Dictionary<string, string> table)
    {
        FieldInfo inst = AccessTools.Field(typeof(Localization), "m_instance");
        Localization loc = inst == null ? null : inst.GetValue(null) as Localization;
        int added = loc == null ? 0 : Add(loc, table) + AddOverlays(loc);
        ModLog.Verbose(
            $"GameText.AddIfLoaded: " +
            $"localization" +
            $" {(loc == null ? "not made yet (the SetupLanguage patch adds the table later)" : "exists")} - " +
            $"added={added}, table={(table == null ? 0 : table.Count)}");
        return added;
    }

    /// <summary>
    ///     The players' translation files for the selected language go in after the English texts (a key the file lacks
    ///     stays English). Expected outcome: the number of words added (0 for English or when no mod has a file).
    /// </summary>
    private static int AddOverlays(Localization localization)
    {
        string language = localization == null ? null : localization.GetSelectedLanguage();
        int added = 0;
        if (!string.IsNullOrEmpty(language) && language != "English")
        {
            foreach (Dictionary<string, string> t in ModContexts.Overlays(language))
            {
                added += Add(localization, t);
            }
        }

        ModLog.Verbose($"GameText.AddOverlays: language '{language}' - {added} translated word(s) added");
        return added;
    }

    private static int AddWords(Localization localization, Dictionary<string, string> table)
    {
        int added = 0;
        foreach (KeyValuePair<string, string> kv in table)
        {
            try
            {
                _addWord.Invoke(localization, new object[] { kv.Key, kv.Value ?? "" });
                added++;
            }
            catch (TargetInvocationException e)
            {
                ModLog.Warn(
                    $"GameText: word '{kv.Key}' not added " +
                    $"- {e.InnerException?.GetType().FullName}: {e.InnerException?.Message}; the text shows as " +
                    $"[{kv.Key}]");
            }
        }

        ModLog.Verbose($"GameText.AddWords: returns {added}");
        return added;
    }

    private static int Add(Localization localization, Dictionary<string, string> table)
    {
        int added = 0;
        if (localization == null || table == null)
        {
            ModLog.Verbose(
                $"GameText.Add: nothing added - localization={localization != null}, " +
                $"table={(table == null ? "<none>" : table.Count.ToString())}");
            return added;
        }

        _addWord ??=
            AccessTools.Method(typeof(Localization), "AddWord", new[] { typeof(string), typeof(string) });
        _cache ??= AccessTools.Field(typeof(Localization), "m_cache");
        if (_addWord == null)
        {
            ModLog.Warn("GameText: Localization.AddWord(string, string) not found - mod texts show as [key]");
            return added;
        }

        added = AddWords(localization, table);

        EvictCache(localization);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"GameText.Add: {added} of {table.Count} word(s) added");
        }

        return added;
    }

    /// The game caches Localize results (LRU, 100 entries): an old "[key]" result would stay after the word is added.
    private static bool EvictCache(Localization localization)
    {
        object cache = _cache == null ? null : _cache.GetValue(localization);
        MethodInfo evict =
            cache == null ? null : AccessTools.Method(cache.GetType(), "EvictAll", Type.EmptyTypes);
        if (evict != null)
        {
            evict.Invoke(cache, null);
        }

        bool evicted = evict != null;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"GameText.EvictCache: cache={(cache == null ? "<none>" : cache.GetType().Name)}, evicted={evicted}");
        }

        return evicted;
    }
}
