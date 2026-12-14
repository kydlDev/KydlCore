// KyItemsModel.cs - The pure part of the KY-Items registry (PLAN T-040, DESIGN 6): the list of entries with one entry per prefab n

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Contracts;
using KydlCore.Features.Items.Domain;

namespace KydlCore.Features.Items.Infrastructure;

/// <summary>
///     The pure part of the KY-Items registry (PLAN T-040, DESIGN 6): the list of entries with one entry per prefab
///     name, the lookups and the rule "which mod GUID is the user's". No Unity calls and no logging (like WindowStack /
///     HubModel): <see cref="KyItems" /> finds the prefabs in the game and puts them here.
/// </summary>
internal sealed class KyItemsModel
{
    private const string LogKyItemsModelAdd32 = "KyItemsModel.Add:32";
    private const string LogKyItemsModelAddReturnsFalseLine = "KyItemsModel.Add: returns false (line 32)";
    private const string LogKyItemsModelAdd35 = "KyItemsModel.Add:35";
    private const string LogKyItemsModelAddReturnsTrueLine = "KyItemsModel.Add: returns true (line 35)";
    private const string LogKyItemsModelFind42 = "KyItemsModel.Find:42";
    private const string LogKyItemsModelFindReturnsNullLine = "KyItemsModel.Find: returns null (line 42)";
    private const string LogKyItemsModelIsUserGuid153 = "KyItemsModel.IsUserGuid:153";
    private const string LogKyItemsModelIsUserGuidReturns = "KyItemsModel.IsUserGuid returns";

    internal const string GuidPrefix = "com.kydldev.";

    private readonly List<KyEntry> _all = new();
    private readonly Dictionary<string, KyEntry> _byPrefab = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Every entry in the order they were added.</summary>
    internal IReadOnlyList<KyEntry> All => _all;

    /// <summary>
    ///     Adds an entry. Expected outcome: true when it is new; false (nothing changes) for null, an empty prefab
    ///     name, or a prefab name that is already there (the first entry wins: the same prefab found by two ways is
    ///     listed once).
    /// </summary>
    internal bool Add(KyEntry entry)
    {
        if (CoreLog.Due("KyItemsModel.Add", CoreLog.Brief))
        {
            ModLog.Every("KyItemsModel.Add", CoreLog.Brief, $"KyItemsModel.Add(entry={CoreLog.Shown(entry)})");
        }

        if (entry == null || string.IsNullOrEmpty(entry.Prefab) || _byPrefab.ContainsKey(entry.Prefab))
        {
            if (CoreLog.Due("KyItemsModel.Add:32", CoreLog.Brief))
            {
                ModLog.Every(LogKyItemsModelAdd32, CoreLog.Brief, LogKyItemsModelAddReturnsFalseLine);
            }

            return false;
        }

        _byPrefab[entry.Prefab] = entry;
        _all.Add(entry);
        {
            if (CoreLog.Due("KyItemsModel.Add:35", CoreLog.Brief))
            {
                ModLog.Every(LogKyItemsModelAdd35, CoreLog.Brief, LogKyItemsModelAddReturnsTrueLine);
            }

            return true;
        }
    }

    /// <summary>The entry of a prefab name (case ignored), or null.</summary>
    internal KyEntry Find(string prefab)
    {
        if (CoreLog.Due("KyItemsModel.Find", CoreLog.Brief))
        {
            ModLog.Every("KyItemsModel.Find", CoreLog.Brief, $"KyItemsModel.Find(prefab={CoreLog.Shown(prefab)})");
        }

        if (prefab == null)
        {
            if (CoreLog.Due("KyItemsModel.Find:42", CoreLog.Brief))
            {
                ModLog.Every(LogKyItemsModelFind42, CoreLog.Brief, LogKyItemsModelFindReturnsNullLine);
            }

            return null;
        }

        KyEntry e;
        _byPrefab.TryGetValue(prefab, out e); // e stays null when the name is unknown
        {
            KyEntry find = e;
            if (CoreLog.Due("KyItemsModel.Find:45", CoreLog.Brief))
            {
                ModLog.Every("KyItemsModel.Find:45", CoreLog.Brief,
                    $"KyItemsModel.Find: returns {CoreLog.Shown(find)} (line 45)");
            }

            return find;
        }
    }

    /// <summary>The entries of one mod GUID (case ignored), in order; none for null / empty.</summary>
    internal IEnumerable<KyEntry> ByMod(string modGuid)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyItemsModel.ByMod(modGuid={CoreLog.Shown(modGuid)})");
        }

        if (string.IsNullOrEmpty(modGuid))
        {
            IEnumerable<KyEntry> byMod = Enumerable.Empty<KyEntry>();
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyItemsModel.ByMod: returns {CoreLog.Shown(byMod)} (line 52)");
            }

            return byMod;
        }

        return _all.Where(e => string.Equals(e.ModGuid, modGuid, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>
    ///     Makes this list the one in <paramref name="next" />. Expected outcome: true when the set of prefab names
    ///     changed (a new one or a gone one), so the registry raises Changed; false when only the same prefabs were
    ///     found again (their entries are still replaced by the fresh ones).
    /// </summary>
    internal bool ReplaceWith(KyItemsModel next)
    {
        if (CoreLog.Due("KyItemsModel.ReplaceWith", CoreLog.Brief))
        {
            ModLog.Every("KyItemsModel.ReplaceWith", CoreLog.Brief, $"KyItemsModel.ReplaceWith(next={CoreLog.Shown(next)})");
        }

        bool changed =
            !new HashSet<string>(_byPrefab.Keys, StringComparer.OrdinalIgnoreCase).SetEquals(next._byPrefab.Keys);
        _all.Clear();
        _byPrefab.Clear();
        foreach (KyEntry e in next._all.ToList())
        {
            Add(e);
        }

        {
            bool replaceWith = changed;
            if (CoreLog.Due("KyItemsModel.ReplaceWith:66", CoreLog.Brief))
            {
                ModLog.Every("KyItemsModel.ReplaceWith:66", CoreLog.Brief,
                    $"KyItemsModel.ReplaceWith: returns {CoreLog.Shown(replaceWith)} (line 66)");
            }

            return replaceWith;
        }
    }

    /// <summary>
    ///     The user's mods: "com.kydldev.*" (case ignored) with a name after the prefix. Consumers leave out their own
    ///     GUID themselves.
    /// </summary>
    internal static bool IsUserGuid(string guid)
    {
        ModLog.Every(LogKyItemsModelIsUserGuid153, CoreLog.Brief, LogKyItemsModelIsUserGuidReturns);
        return KyItemRules.IsUserGuid(guid);
    }
}
