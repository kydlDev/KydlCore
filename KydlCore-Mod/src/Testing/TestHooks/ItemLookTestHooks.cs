// ItemLookTestHooks.cs - Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whip

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using KydlCore.Features.Items.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;
using HarmonyLib;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whips
///     shown with the mod logo): the name the game displays for every item / piece a mod contributes, its description
///     and its icon, and the real crafting menu at a workbench.
/// </summary>
internal static partial class ItemLookTestHooks
{
    private static bool NamedLikeALogo(string lower, string tex)
        => lower.Contains("logo") || lower.Contains("banner") || tex.Equals("icon", StringComparison.OrdinalIgnoreCase);

    private const int Length60 = 60;
    private const int Substring60 = 60;

    /// <summary>
    ///     For every non-material KY-Items entry of one mod: the displayed name and description (Localization.Localize
    ///     of the token) and the icon (sprite, texture, size). A name is BAD when it is empty, still holds a "$" or
    ///     "[", or is the bare key; an icon is BAD when it is missing, smaller than 64 px or the texture is named like
    ///     a mod logo ("icon" / "logo" / "banner"). One log line per entry. Expected outcome: "entries E, names bad N,
    ///     descriptions bad D, icons bad I".
    /// </summary>
    [TestHook("kc.itemsLook")]
    private static string ItemsLook(string mod)
    {
        var tally = new LookTally();
        var seenIcons = new HashSet<string>();
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            LookAt(e, seenIcons, tally);
        }

        return
            $"entries {tally.Entries}, names bad {tally.BadName}, descriptions bad {tally.BadDesc}, icons bad " +
            $"{tally.BadIcon}, icons shared {tally.SharedIcon}";
    }

    private sealed class LookTally
    {
        internal int Entries { get; set; }

        internal int BadName { get; set; }

        internal int BadDesc { get; set; }

        internal int BadIcon { get; set; }

        internal int SharedIcon { get; set; }

        internal void Add(bool nameBad, bool descBad, bool iconBad, bool iconShared)
        {
            Entries++;
            BadName += nameBad ? 1 : 0;
            BadDesc += descBad ? 1 : 0;
            BadIcon += iconBad ? 1 : 0;
            SharedIcon += iconShared ? 1 : 0;
        }
    }

    // the name token and the description of an entry: from its item, else from its piece, else the entry's own token
    private static (string Token, string Desc) TextOf(KyEntry e)
    {
        GameObject go = e.PrefabObject;
        ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
        Piece piece = go != null ? go.GetComponent<Piece>() : null;
        if (drop != null)
        {
            return (drop.m_itemData.m_shared.m_name, drop.m_itemData.m_shared.m_description);
        }

        return piece != null ? (piece.m_name, piece.m_description) : (e.NameToken, "");
    }

    private static (string Texture, float Width, float Height, bool Bad) IconFacts(Sprite icon)
    {
        string tex = icon != null && icon.texture != null ? icon.texture.name : "";
        float w = icon != null ? icon.rect.width : 0f, h = icon != null ? icon.rect.height : 0f;
        string lower = (tex + " " + (icon != null ? icon.name : "")).ToLowerInvariant();
        bool bad = icon == null || Math.Min(w, h) < 64f || NamedLikeALogo(lower, tex);
        return (tex, w, h, bad);
    }

    private static void LookAt(KyEntry e, HashSet<string> seenIcons, LookTally tally)
    {
        (string token, string desc) = TextOf(e);
        Localization loc = Localization.instance;
        string shown = loc != null ? loc.Localize(token ?? "") : token;
        string shownDesc = loc != null ? loc.Localize(desc ?? "") : desc;
        bool nameBad = BadText(shown, token);
        bool descBad = !string.IsNullOrEmpty(desc) && BadText(shownDesc, desc);
        Sprite icon = e.Icon;
        (string tex, float w, float h, bool iconBad) = IconFacts(icon);

        // two items of one mod drawn with the same picture (user, 2026-11-30: whips and crops all alike)
        bool iconShared = icon != null && !seenIcons.Add(icon.name);
        tally.Add(nameBad, descBad, iconBad, iconShared);

        ModLog.Info(
            $"ItemLook: {e.Prefab} [{e.Kind}] name='{shown}' (token {token}){Flag(nameBad, Mark.Name)} " +
            $"desc='{Trim(shownDesc)}'{Flag(descBad, Mark.Desc)} " +
            $"icon={(icon != null ? icon.name : "none")} " +
            $"texture='{tex}'" +
            $" {w:0}x{h:0}{Flag(iconBad, Mark.Icon)}{Flag(iconShared, Mark.Shared)}");
    }

    private enum Mark
    {
        Name,
        Desc,
        Icon,
        Shared
    }

    private static readonly string[] Marks = { " BAD-NAME", " BAD-DESC", " BAD-ICON", " SHARED-ICON" };

    private static string Flag(bool on, Mark mark) => on ? Marks[(int)mark] : "";

    private static bool BadText(string shown, string token)
    {
        return ItemLookGuard.BadText(shown, token);
    }

    private static string Trim(string s)
    {
        return s != null && s.Length > Length60 ? s.Substring(0, Substring60) + "..." : s;
    }

    /// <summary>
    ///     Which of one mod's items / pieces the local player has LEARNED (the game's known recipes: it shows the "New
    ///     crafting recipe" / "New build piece" popup when one is added). Expected outcome: "known K of N" plus ",
    ///     unknown: prefab, ..." for the ones not learned.
    /// </summary>
    [TestHook("kc.itemsKnown")]
    private static string ItemsKnown(string mod)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "no local player";
        }

        HashSet<string> known = AccessTools.Field(typeof(Player), "m_knownRecipes")?.GetValue(p) as HashSet<string>;
        if (known == null)
        {
            return "known recipes not found";
        }

        (int got, int total, string missing) = ScanKnown(p, mod, known);
        string result = "known " + got + " of " + total + (missing.Length > 0 ? ", unknown: " + missing : "");
        ModLog.Info("ItemsKnown: " + mod + " - " + result);
        return result;
    }

    private static (int Got, int Total, string Missing) ScanKnown(Player p, string mod, HashSet<string> known)
    {
        int total = 0, got = 0;
        var missing = new StringBuilder();
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            GameObject go = e.PrefabObject;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            string key = LearnKey(go, drop);
            if (key == null || !Learnable(e))
            {
                continue; // nothing to learn: an item without an enabled recipe, a piece in no build tool's table
            }

            total++;
            got += known.Contains(key) ? 1 : 0;
            if (!known.Contains(key))
            {
                missing.Append(missing.Length > 0 ? ", " : "").Append(e.Prefab).Append(Why(p, go, drop));
            }
        }

        return (got, total, missing.ToString());
    }

    private static string LearnKey(GameObject go, ItemDrop drop)
    {
        Piece piece = go != null ? go.GetComponent<Piece>() : null;
        string pieceKey = piece != null ? piece.m_name : null;
        return drop != null ? drop.m_itemData.m_shared.m_name : pieceKey;
    }

    /// <summary>
    ///     Why an unlearned item is still unknown: " [station X lvl N (known L); lacks: material, ...]" from its
    ///     enabled recipe and the player's known stations / materials.
    /// </summary>
    private static string Why(Player p, GameObject go, ItemDrop drop)
    {
        if (drop == null || ObjectDB.instance == null)
        {
            ModLog.Info("Why: not an item");
            return "";
        }

        Recipe recipe = ObjectDB.instance.m_recipes.FirstOrDefault(r =>
            r != null && r.m_enabled && r.m_item != null && r.m_item.gameObject == go);
        if (recipe == null)
        {
            ModLog.Info("Why: no enabled recipe for " + go.name);
            return "";
        }

        var stations = AccessTools.Field(typeof(Player), "m_knownStations")?.GetValue(p) as Dictionary<string, int>;
        var mats = AccessTools.Field(typeof(Player), "m_knownMaterial")?.GetValue(p) as HashSet<string>;
        string station = StationText(recipe, stations);
        string lacksText = LacksText(recipe, mats);
        string result = " [station " + station + "; unknown materials: " +
                        lacksText + "]";
        ModLog.Info("Why: " + go.name + result);
        return result;
    }

    private static string StationText(Recipe recipe, Dictionary<string, int> stations)
    {
        if (recipe.m_craftingStation == null)
        {
            return "none";
        }

        string known = "no";
        if (stations != null && stations.TryGetValue(recipe.m_craftingStation.m_name, out int lvl))
        {
            known = lvl.ToString();
        }

        return recipe.m_craftingStation.name + " lvl " + recipe.m_minStationLevel + " (known " + known + ")";
    }

    private static string LacksText(Recipe recipe, HashSet<string> mats)
    {
        var lacks = new StringBuilder();
        foreach (Piece.Requirement r in recipe.m_resources.Where(x => x != null && x.m_resItem != null))
        {
            string n = r.m_resItem.m_itemData.m_shared.m_name;
            if (mats == null || !mats.Contains(n))
            {
                lacks.Append(lacks.Length > 0 ? ", " : "").Append(r.m_resItem.name);
            }
        }

        return lacks.Length > 0 ? lacks.ToString() : "none";
    }

    private static bool Learnable(KyEntry e)
    {
        GameObject go = e.PrefabObject;
        if (go == null || ObjectDB.instance == null)
        {
            return false;
        }

        if (go.GetComponent<Piece>() != null)
        {
            return ObjectDB.instance.m_items.Any(i =>
                i != null && i.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces != null &&
                i.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces.m_pieces.Contains(go));
        }

        return ObjectDB.instance.m_recipes.Any(r =>
            r != null && r.m_enabled && r.m_item != null && r.m_item.gameObject == go);
    }

    private static string ShownValue(object v)
    {
        return v switch
        {
            null => "null",
            GameObject go => go.activeInHierarchy ? "active" : "inactive",
            ICollection c => "count " + c.Count + Active(c),
            _ => v.ToString()
        };
    }

    private static string Active(ICollection c)
    {
        int slots = 0, shown = 0;
        foreach (object o in c)
        {
            slots++;
            var go = o as GameObject;
            if (go != null && go.activeInHierarchy)
            {
                shown++;
            }
        }

        return " (" + shown + " of " + slots + " slots show a popup)";
    }
}
