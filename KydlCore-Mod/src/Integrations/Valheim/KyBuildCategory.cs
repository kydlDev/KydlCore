// KyBuildCategory.cs - Custom Hammer build categories (the shared "KY-Items" tab, rule 10; D-104 / D-106): a
// PieceCategory number abo

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Domain;
using UnityEngine;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     Custom Hammer build categories (the shared "KY-Items" tab, rule 10; D-104 / D-106): a PieceCategory number above
///     every listed one, Enum.GetValues / GetNames that list it, one more Hud tab, PieceTable arrays sized for it, and
///     the "by usage" build list (ByUsagePieceList) showing it as a tag. Cooperation with any other mod that adds build
///     categories (D-181): KydlCore never looks for a particular mod. Every number, size and tab count is taken from
///     what the game lists at that moment (BuildCategoryRules), its list patches add only what is not listed yet, and
///     the tab patch runs last and only adds missing tabs, so each category appears once whoever made it. Game code:
///     tested in game (TestLab KydlCore suite, the Hammer's KY-Items tab).
/// </summary>
internal static partial class KyBuildCategory
{
    private const int PieceCategory100 = 100;
    private const int PieceCategory9 = 9;

    private const string TokenPrefix = "kydlcore_cat_";
    private static readonly Dictionary<string, Piece.PieceCategory> Own = new();
    private static readonly Dictionary<Piece.PieceCategory, string> VanillaLabels = new();
    private static readonly Dictionary<object, Dictionary<int, Piece.PieceCategory>> CustomTags = new();
    private static bool _refreshNeeded = true;

    private static readonly AccessTools.FieldRef<ByUsagePieceList, Piece.UsageTagFlags[]> UsageTags =
        AccessTools.FieldRefAccess<ByUsagePieceList, Piece.UsageTagFlags[]>("m_usageTags");

    private static readonly AccessTools.FieldRef<Player, PieceTable> BuildPieces =
        AccessTools.FieldRefAccess<Player, PieceTable>("m_buildPieces");

    private static readonly MethodInfo UpdateAvailablePieces =
        AccessTools.Method(typeof(Player), "UpdateAvailablePiecesList");

    private static readonly AccessTools.FieldRef<ByUsagePieceList, List<int>> AvailableTags =
        AccessTools.FieldRefAccess<ByUsagePieceList, List<int>>("m_availableTags");

    /// <summary>
    ///     The game's "All" category value (100 in Valheim 1.0.21; read by name so a renumbering does not break it).
    /// </summary>
    private static Piece.PieceCategory AllCategory =>
        Enum.TryParse("All", out Piece.PieceCategory all) ? all : (Piece.PieceCategory)PieceCategory100;

    /// <summary>The game's own last category marker ("Max", 9 in Valheim 1.0.21).</summary>
    private static Piece.PieceCategory VanillaMax =>
        Enum.TryParse("Max", out Piece.PieceCategory max) ? max : (Piece.PieceCategory)PieceCategory9;

    /// <summary>
    ///     The category called <paramref name="name" />, made when it does not exist. Expected outcome: its number.
    /// </summary>
    internal static Piece.PieceCategory GetOrCreate(string name)
    {
        Piece.PieceCategory? known = Find(name);
        if (known.HasValue)
        {
            ModLog.Verbose($"KyBuildCategory.GetOrCreate: '{name}' exists = {(int)known.Value}");
            return known.Value;
        }

        var made = (Piece.PieceCategory)BuildCategoryRules.NextNumber(Listed(),
            (int)AllCategory); // above every listed one, other mods' included
        Own[name] = made;
        string token = Token(name);
        Dictionary<string, string> table = ModContexts.For(typeof(KyBuildCategory)).English;
        table[token] = name;
        int words = GameText.AddIfLoaded(new Dictionary<string, string> { { token, name } });
        _refreshNeeded = true;
        CreateTabs();
        ModLog.State("KyBuildCategory", "<none>", name,
            $"new build category {(int)made}, label ${token}, words added now={words}");
        return made;
    }

    /// <summary>
    ///     The category's number when it exists (a game one by name, KydlCore's, or another mod's). Expected outcome:
    ///     the number or null.
    /// </summary>
    internal static Piece.PieceCategory? Find(string name)
    {
        Piece.PieceCategory? found = null;
        if (string.IsNullOrEmpty(name))
        {
            found = null;
        }
        else if (Own.TryGetValue(name, out Piece.PieceCategory own))
        {
            found = own;
        }
        else if (Enum.TryParse(name, true, out Piece.PieceCategory parsed))
        {
            found = parsed;
        }
        else
        {
            Array values = Enum.GetValues(typeof(Piece.PieceCategory));
            string[] names = Enum.GetNames(typeof(Piece.PieceCategory));
            for (int i = 0; i < names.Length && i < values.Length; i++)
            {
                if (names[i] == name)
                {
                    found = (Piece.PieceCategory)values.GetValue(i);
                    break;
                }
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyBuildCategory.Find: '{name}' -> {(found.HasValue ? ((int)found.Value).ToString() : "<none>")}");
        }

        return found;
    }

    /// <summary>
    ///     Every category number the game lists now (Enum.GetValues, extended by KydlCore and by any other category
    ///     mod).
    /// </summary>
    private static int[] Listed()
    {
        Array values = Enum.GetValues(typeof(Piece.PieceCategory));
        int[] listed = new int[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            listed[i] = Convert.ToInt32(values.GetValue(i));
        }

        if (CoreLog.Due("KyBuildCategory.Listed", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.Listed", CoreLog.Normal,
                $"KyBuildCategory.Listed: {listed.Length} category number(s) listed by the game (custom={Own.Count})");
        }

        return listed;
    }

    private static string Token(string name)
    {
        string token = TokenPrefix + string.Join("_",
            (name ?? "").ToLowerInvariant().Split(" (){}[]+-!?/\\&%,.:-=<>\n".ToCharArray()));
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.Token: '{name}' -> {token}");
        }

        return token;
    }

    /// <summary>
    ///     Number of category slots the game's arrays must have (vanilla count + the custom ones). Called from
    ///     transpiled game code.
    /// </summary>
    internal static int MaxCategory()
    {
        int max = BuildCategoryRules.Slots(Listed(),
            (int)AllCategory); // the highest listed number + 1, other mods' categories included
        if (CoreLog.Due("KyBuildCategory.MaxCategory", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.MaxCategory", CoreLog.Normal,
                $"KyBuildCategory.MaxCategory: returns {max} (custom={Own.Count})");
        }

        return max;
    }

    // ---- patch bodies (Integrations/Harmony/BuildCategoryPatches) ----

    internal static Array WithOwnValues(Array values)
    {
        if (Own.Count == 0)
        {
            if (CoreLog.Due("KyBuildCategory.WithOwnValues:0", CoreLog.Normal))
            {
                ModLog.Every("KyBuildCategory.WithOwnValues:0", CoreLog.Normal,
                    $"KyBuildCategory.WithOwnValues: no custom category - {values.Length} value(s) unchanged");
            }

            return values;
        }

        int[] listed = new int[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            listed[i] = Convert.ToInt32(values.GetValue(i));
        }

        var own = new List<int>();
        foreach (Piece.PieceCategory c in Own.Values)
        {
            own.Add((int)c);
        }

        List<int>
            missing = BuildCategoryRules.MissingValues(listed, own); // another mod's list patch may already hold them
        if (missing.Count == 0)
        {
            if (CoreLog.Due("KyBuildCategory.WithOwnValues:listed", CoreLog.Normal))
            {
                ModLog.Every("KyBuildCategory.WithOwnValues:listed", CoreLog.Normal,
                    $"KyBuildCategory.WithOwnValues: all {Own.Count} custom value(s) already listed - " +
                    $"{values.Length} value(s) unchanged");
            }

            return values;
        }

        var all = new Piece.PieceCategory[values.Length + missing.Count];
        values.CopyTo(all, 0);
        for (int i = 0; i < missing.Count; i++)
        {
            all[values.Length + i] = (Piece.PieceCategory)missing[i];
        }

        if (CoreLog.Due("KyBuildCategory.WithOwnValues", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.WithOwnValues", CoreLog.Normal,
                $"KyBuildCategory.WithOwnValues: {values.Length} + {missing.Count} missing custom = {all.Length} " +
                $"value(s) (custom={Own.Count})");
        }

        return all;
    }

    internal static string[] WithOwnNames(string[] names)
    {
        List<string> missing =
            Own.Count == 0
                ? new List<string>()
                : BuildCategoryRules.MissingNames(names, Own.Keys.ToList()); // never a name twice
        string[] all = missing.Count == 0 ? names : names.AddRangeToArray(missing.ToArray());
        if (CoreLog.Due("KyBuildCategory.WithOwnNames", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.WithOwnNames", CoreLog.Normal,
                $"KyBuildCategory.WithOwnNames: {names.Length} -> {all.Length} name(s) ({missing.Count} added, " +
                $"custom={Own.Count})");
        }

        return all;
    }

    internal static int ExpandAvailable(PieceTable table)
    {
        int added = 0;
        if (table.m_availablePieces.Count > 0 || Own.Count > 0)
        {
            List<List<Piece>> byCategory = Traverse.Create(table).Field("m_availablePiecesByCategory")
                .GetValue<List<List<Piece>>>();
            if (byCategory != null && byCategory.Count > 0)
            {
                for (int i = byCategory.Count; i < MaxCategory(); i++)
                {
                    byCategory.Add(new List<Piece>());
                    added++;
                }
            }
        }

        if (added > 0 && CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.ExpandAvailable: {added} category list(s) added (max {MaxCategory()})");
        }

        return added;
    }

    internal static int ResizeSelection(PieceTable table)
    {
        var tr = Traverse.Create(table);
        List<List<Piece>> byCategory = tr.Field("m_availablePiecesByCategory").GetValue<List<List<Piece>>>();
        int size = byCategory == null ? 0 : byCategory.Count;
        foreach (string field in new[] { "m_selectedPiece", "m_lastSelectedPiece" })
        {
            Vector2Int[] arr = tr.Field(field).GetValue<Vector2Int[]>();
            if (arr != null && arr.Length < size)
            {
                Array.Resize(ref arr, size);
                tr.Field(field).SetValue(arr);
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.ResizeSelection: selection arrays sized to {size}");
        }

        return size;
    }

    internal static int AddUsageTags(ByUsagePieceList list, PieceTable table)
    {
        int added = 0;
        if (table == null || Own.Count == 0)
        {
            if (CoreLog.Due("KyBuildCategory.AddUsageTags:0", CoreLog.Normal))
            {
                ModLog.Every("KyBuildCategory.AddUsageTags:0", CoreLog.Normal,
                    $"KyBuildCategory.AddUsageTags: nothing to add - table={table != null}, custom={Own.Count}");
            }

            return added;
        }

        var byCategory = new Dictionary<Piece.PieceCategory, int>();
        var tags = new Dictionary<int, Piece.PieceCategory>();
        List<int> available = AvailableTags(list);
        int usageCount = UsageTags(list).Length;
        foreach (Piece piece in table.m_availablePieces)
        {
            if (piece == null || byCategory.ContainsKey(piece.m_category) || !Own.ContainsValue(piece.m_category))
            {
                continue;
            }

            int id = usageCount + available.Count;
            byCategory[piece.m_category] = id;
            available.Add(id);
            tags[id] = piece.m_category;
            added++;
        }

        CustomTags[list] = tags;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.AddUsageTags: {added} custom tag(s) in the by-usage list");
        }

        return added;
    }

    internal static string TagName(ByUsagePieceList list, int index)
    {
        string name = null;
        List<int> available = AvailableTags(list);
        if (CustomTags.TryGetValue(list, out Dictionary<int, Piece.PieceCategory> tags) && index >= 0 &&
            index < available.Count && tags.TryGetValue(available[index], out Piece.PieceCategory cat))
        {
            name = "$" + Token(Own.First(kv => kv.Value == cat).Key);
        }

        if (CoreLog.Due("KyBuildCategory.TagName", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.TagName", CoreLog.Normal,
                $"KyBuildCategory.TagName: index {index} -> {name ?? "<vanilla>"}");
        }

        return name;
    }

    internal static int PiecesWithTag(ByUsagePieceList list, int tagId, PieceTable table, IList<Piece> result)
    {
        int added = 0;
        if (table == null || !CustomTags.TryGetValue(list, out Dictionary<int, Piece.PieceCategory> tags) ||
            !tags.TryGetValue(tagId, out Piece.PieceCategory cat))
        {
            if (CoreLog.Due("KyBuildCategory.PiecesWithTag:0", CoreLog.Normal))
            {
                ModLog.Every("KyBuildCategory.PiecesWithTag:0", CoreLog.Normal,
                    $"KyBuildCategory.PiecesWithTag: tag {tagId} is not a custom one - nothing added");
            }

            return added;
        }

        foreach (Piece piece in table.m_availablePieces)
        {
            if (piece != null && piece.m_category == cat && !result.Contains(piece))
            {
                result.Add(piece);
                added++;
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.PiecesWithTag: tag {tagId} = category {(int)cat} - {added} piece(s)");
        }

        return added;
    }

    /// <summary>
    ///     GetTagById with a custom tag id (beyond the game's usage tags) must not index past the array: returns -1
    ///     flags instead.
    /// </summary>
    internal static bool IsCustomTagId(ByUsagePieceList list, int id)
    {
        bool custom = id < 0 || id >= UsageTags(list).Length;
        if (CoreLog.Due("KyBuildCategory.IsCustomTagId", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.IsCustomTagId", CoreLog.Normal,
                $"KyBuildCategory.IsCustomTagId: id {id} -> custom={custom}");
        }

        return custom;
    }

    internal static Piece.UsageTagFlags SafeGetTagById(ByUsagePieceList list, int id)
    {
        Piece.UsageTagFlags[] usage = UsageTags(list);
        Piece.UsageTagFlags flags = id < 0 || id >= usage.Length ? (Piece.UsageTagFlags)(-1) : usage[id];
        if (CoreLog.Due("KyBuildCategory.SafeGetTagById", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.SafeGetTagById", CoreLog.Normal,
                $"KyBuildCategory.SafeGetTagById: id {id} of {usage.Length} -> {(int)flags}");
        }

        return flags;
    }

    internal static bool RefreshIfNeeded()
    {
        bool was = _refreshNeeded;
        if (was)
        {
            _refreshNeeded = false;
            Refresh();
        }

        if (CoreLog.Due("KyBuildCategory.RefreshIfNeeded", CoreLog.Normal))
        {
            ModLog.Every("KyBuildCategory.RefreshIfNeeded", CoreLog.Normal,
                $"KyBuildCategory.RefreshIfNeeded: refreshed={was}");
        }

        return was;
    }

    internal static void MarkRefresh()
    {
        _refreshNeeded = true;
        ModLog.Verbose($"KyBuildCategory.MarkRefresh: refresh needed={_refreshNeeded}");
    }

    /// <summary>
    ///     Hud tabs for every custom category, and the local player's Hammer table showing the categories it has pieces
    ///     in (tab layout included).
    /// </summary>
    internal static int Refresh()
    {
        int tabs = CreateTabs();
        Player player = Player.m_localPlayer;
        PieceTable table = player == null ? null : BuildPieces(player);
        if (table == null || Hud.instance == null)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyBuildCategory.Refresh: tabs={tabs}, no build table yet");
            }

            return tabs;
        }

        var visible = new HashSet<Piece.PieceCategory>();
        foreach (GameObject go in table.m_pieces)
        {
            Piece p = go == null ? null : go.GetComponent<Piece>();
            if (p != null)
            {
                visible.Add(p.m_category);
            }
        }

        UpdateTableCategories(table, visible);
        LayoutTabs(table);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyBuildCategory.Refresh: tabs={tabs}, table categories={table.m_categories.Count}, " +
                $"visible={visible.Count}");
        }

        return tabs;
    }
}
