using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using KydlCore.Features.Items.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that look at what a PLAYER sees of a mod's items (user, 2026-11-30: slippers shown as the bare key, whips
///     shown with the mod logo): the name the game displays for every item / piece a mod contributes, its description
///     and its icon, and the real crafting menu at a workbench.
/// </summary>
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
[SuppressMessage("Major Code Smell", "S3776:Cognitive Complexity of methods should not be too high",
    Justification =
        "Test-only hook: one lab scenario read top to bottom, called only by the TestLab; splitting it would scatter " +
        "the scenario")]
internal static class ItemLookTestHooks
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                     BindingFlags.NonPublic;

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
        int entries = 0, badName = 0, badDesc = 0, badIcon = 0, sharedIcon = 0;
        var seenIcons = new HashSet<string>();
        Localization loc = Localization.instance;
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            entries++;
            string token = "", desc = "";
            GameObject go = e.PrefabObject;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            if (drop != null)
            {
                token = drop.m_itemData.m_shared.m_name;
                desc = drop.m_itemData.m_shared.m_description;
            }
            else if (piece != null)
            {
                token = piece.m_name;
                desc = piece.m_description;
            }
            else
            {
                token = e.NameToken;
            }

            string shown = loc != null ? loc.Localize(token ?? "") : token;
            string shownDesc = loc != null ? loc.Localize(desc ?? "") : desc;
            bool nameBad = BadText(shown, token);
            bool descBad = !string.IsNullOrEmpty(desc) && BadText(shownDesc, desc);
            Sprite icon = e.Icon;
            string tex = icon != null && icon.texture != null ? icon.texture.name : "";
            float w = icon != null ? icon.rect.width : 0f, h = icon != null ? icon.rect.height : 0f;
            string lower = (tex + " " + (icon != null ? icon.name : "")).ToLowerInvariant();
            bool iconBad = icon == null || Math.Min(w, h) < 64f || lower.Contains("logo") || lower.Contains("banner") ||
                           tex.Equals("icon", StringComparison.OrdinalIgnoreCase);
            if (nameBad)
            {
                badName++;
            }

            if (descBad)
            {
                badDesc++;
            }

            if (iconBad)
            {
                badIcon++;
            }

            bool iconShared =
                icon != null &&
                !seenIcons.Add(icon
                    // two items of one mod drawn with the same picture (user, 2026-11-30: whips and crops all alike)
                    .name);
            if (iconShared)
            {
                sharedIcon++;
            }

            ModLog.Info(
                $"ItemLook: {e.Prefab} [{e.Kind}] name='{shown}' (token {token}){(nameBad ? " BAD-NAME" : "")} " +
                $"desc='{Trim(shownDesc)}'{(descBad ? " BAD-DESC" : "")} " +
                $"icon={(icon != null ? icon.name : "none")} " +
                $"texture='{tex}'" +
                $" {w:0}x{h:0}{(iconBad ? " BAD-ICON" : "")}{(iconShared ? " SHARED-ICON" : "")}");
        }

        return
            $"entries {entries}, names bad {badName}, descriptions bad {badDesc}, icons bad {badIcon}, icons " +
            $"shared {sharedIcon}";
    }

    private static bool BadText(string shown, string token)
    {
        return ItemLookGuard.BadText(shown, token);
    }

    private static string Trim(string s)
    {
        return s != null && s.Length > 60 ? s.Substring(0, 60) + "..." : s;
    }

    /// <summary>
    ///     Opens the game's own inventory + crafting panel at the crafting station named <paramref name="station" />
    ///     that is closest to the player (spawn it first). Expected outcome: "craft menu open at STATION, N recipe(s)"
    ///     or a reason.
    /// </summary>
    [TestHook("kc.craftMenuOpen")]
    private static string CraftMenuOpen(string station)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return "no local player";
        }

        CraftingStation best = null;
        float bestDistance = float.MaxValue;
        foreach (CraftingStation s in Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None))
        {
            if (!s.gameObject.name.StartsWith(station, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            float d = Vector3.Distance(s.transform.position, player.transform.position);
            if (d < bestDistance)
            {
                best = s;
                bestDistance = d;
            }
        }

        if (best == null)
        {
            return "no crafting station '" + station + "' in the scene";
        }

        InventoryGui gui = InventoryGui.instance;
        if (gui == null)
        {
            return "no InventoryGui";
        }

        typeof(Player).GetMethod("SetCraftingStation", Any)?.Invoke(player, new object[] { best });
        typeof(InventoryGui).GetMethod("Show", Any)?.Invoke(gui, new object[] { null, 0 });
        MethodInfo update = typeof(InventoryGui).GetMethod("UpdateCraftingPanel", Any);
        if (update != null)
        {
            update.Invoke(gui, update.GetParameters().Length == 1 ? new object[] { true } : new object[0]);
        }

        int count = Recipes(gui)?.Count ?? -1;
        return $"craft menu open at {best.gameObject.name} ({bestDistance:0.0} m), {count} recipe(s)";
    }

    /// <summary>
    ///     Selects one recipe in the open crafting panel by the item prefab name. Expected outcome: "selected NAME
    ///     (index I): 'DISPLAYED NAME'" or a reason.
    /// </summary>
    [TestHook("kc.craftMenuSelect")]
    private static string CraftMenuSelect(string prefab)
    {
        InventoryGui gui = InventoryGui.instance;
        if (gui == null)
        {
            return "no InventoryGui";
        }

        IList list = Recipes(gui);
        if (list == null)
        {
            return "recipe list not found";
        }

        for (int i = 0; i < list.Count; i++)
        {
            Recipe recipe = RecipeOf(list[i]);
            if (recipe == null || recipe.m_item == null || !string.Equals(recipe.m_item.gameObject.name, prefab,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            MethodInfo set = typeof(InventoryGui).GetMethod("SetRecipe", Any);
            if (set == null)
            {
                return "InventoryGui.SetRecipe not found";
            }

            set.Invoke(gui, new object[] { i, true });
            string shown = Localization.instance.Localize(recipe.m_item.m_itemData.m_shared.m_name);
            return $"selected {prefab} (index {i}): '{shown}'";
        }

        return "recipe '" + prefab + "' is not in the open crafting panel (" + list.Count + " recipe(s))";
    }

    /// <summary>Closes the inventory panel. Expected outcome: "closed".</summary>
    [TestHook("kc.craftMenuClose")]
    private static string CraftMenuClose()
    {
        InventoryGui.instance?.Hide();
        return "closed";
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

        FieldInfo field = typeof(Player).GetField("m_knownRecipes", Any);
        HashSet<string> known = field != null ? field.GetValue(p) as HashSet<string> : null;
        if (known == null)
        {
            return "known recipes not found";
        }

        int total = 0, got = 0;
        var missing = new StringBuilder();
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            GameObject go = e.PrefabObject;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            string pieceKey = piece != null ? piece.m_name : null;
            string key = drop != null ? drop.m_itemData.m_shared.m_name : pieceKey;
            if (key == null || !Learnable(e))
            {
                continue; // nothing to learn: an item without an enabled recipe, a piece in no build tool's table
            }

            total++;
            if (known.Contains(key))
            {
                got++;
            }
            else
            {
                missing.Append(missing.Length > 0 ? ", " : "").Append(e.Prefab).Append(Why(p, go, drop));
            }
        }

        string result = "known " + got + " of " + total + (missing.Length > 0 ? ", unknown: " + missing : "");
        ModLog.Info("ItemsKnown: " + mod + " - " + result);
        return result;
    }

    /// <summary>
    ///     The real way a player gets a recipe (user, 2026-12-01: no "nocost", spawn what the recipes need and have the
    ///     player pick it up): switches the "nocost" cheat off, spawns the crafting stations, a Hammer and every
    ///     ingredient of the items / pieces of one mod next to the local player, and has the player pick the items up
    ///     with the game's own Player.Pickup (that is when the game learns the recipes and queues its "New crafting
    ///     recipe" / "New build piece" popups). Changes the test character. Expected outcome: "nocost off, picked up N:
    ///     ..., stations: ...".
    /// </summary>
    [TestHook("kc.pickupFor")]
    private static string PickupFor(string mod)
    {
        Player p = Player.m_localPlayer;
        if (p == null || ObjectDB.instance == null || ZNetScene.instance == null)
        {
            return "no local player";
        }

        FieldInfo noCost = typeof(Player).GetField("m_noPlacementCost", Any);
        if (noCost != null)
        {
            noCost.SetValue(p, false);
        }

        var entries = KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material).ToList();
        var ingredients = new Dictionary<string, int>();
        var stations = new HashSet<string>();
        var levels = new Dictionary<string, int>();
        var ours = new HashSet<string>();

        void Need(Piece.Requirement[] resources, CraftingStation station, int minLevel = 1)
        {
            if (station != null)
            {
                stations.Add(station.gameObject.name);
                levels[station.m_name] = Math.Max(minLevel, levels.TryGetValue(station.m_name, out int lv) ? lv : 1);
            }

            if (resources == null)
            {
                return;
            }

            foreach (Piece.Requirement r in resources)
            {
                if (r != null && r.m_resItem != null)
                {
                    ingredients[r.m_resItem.gameObject.name] = Math.Max(r.m_amount,
                        ingredients.TryGetValue(r.m_resItem.gameObject.name, out int have) ? have : 1);
                }
            }
        }

        foreach (Recipe r in ObjectDB.instance.m_recipes)
        {
            if (r != null && r.m_item != null && entries.Any(e => e.PrefabObject == r.m_item.gameObject))
            {
                Need(r.m_resources, r.m_craftingStation, r.m_minStationLevel);
            }
        }

        foreach (KyEntry e in entries)
        {
            Piece piece = e.PrefabObject != null ? e.PrefabObject.GetComponent<Piece>() : null;
            if (piece != null)
            {
                Need(piece.m_resources, piece.m_craftingStation);
            }

            ItemDrop drop = e.PrefabObject != null ? e.PrefabObject.GetComponent<ItemDrop>() : null;
            string pieceKey = piece != null ? piece.m_name : null;
            string key = drop != null ? drop.m_itemData.m_shared.m_name : pieceKey;
            if (key != null)
            {
                ours.Add(key);
            }
        }

        // a player who owns the stations has built them (and their extensions) before: the game's known stations carry
        // the levels the recipes need
        var known = typeof(Player).GetField("m_knownStations", Any)?.GetValue(p) as Dictionary<string, int>;
        if (known != null)
        {
            foreach (KeyValuePair<string, int> kv in levels)
            {
                known[kv.Key] = Math.Max(kv.Value, known.TryGetValue(kv.Key, out int cur) ? cur : 0);
            }
        }

        // a fresh character: no learned recipes, materials, stations or pieces (user, 2026-12-01)
        p.ResetCharacterKnownItems();
        if (known != null)
        {
            foreach (KeyValuePair<string, int> kv in levels)
            {
                known[kv.Key] = kv.Value;
            }
        }

        UnlockQueueRecorder.OnlyShow(ours);
        // DrakesTestLab hides the unlock popups while it runs (TestRules.HideUnlockPopups, on by default); this test is
        // about seeing them
        Type rules = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DrakesTestLab.Bootstrap.TestRules", false)).FirstOrDefault(x => x != null);
        FieldInfo hide = rules != null
            ? rules.GetField("HideUnlockPopups", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            : null;
        if (hide != null)
        {
            hide.SetValue(null, false);
        }

        ModLog.Info("PickupFor: DrakesTestLab HideUnlockPopups " + (hide != null ? "set to false" : "not found"));

        MethodInfo pickup = typeof(Player).GetMethod("Pickup", Any, null,
            new[] { typeof(GameObject), typeof(bool), typeof(bool) }, null);
        if (pickup == null)
        {
            return "Player.Pickup not found";
        }

        Vector3 at = p.transform.position + p.transform.forward * 1.5f + Vector3.up * 0.5f;
        int picked = 0;
        var names = new StringBuilder();
        foreach (KeyValuePair<string, int> kv in new[] { new KeyValuePair<string, int>("Hammer", 1) }.Concat(
                     ingredients))
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(kv.Key);
            if (prefab == null)
            {
                continue;
            }

            GameObject go = Object.Instantiate(prefab, at, Quaternion.identity);
            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop != null)
            {
                drop.m_itemData.m_stack = Math.Max(1, Math.Min(kv.Value, drop.m_itemData.m_shared.m_maxStackSize));
            }

            if (pickup.Invoke(p, new object[] { go, false, false }) is bool ok && ok)
            {
                picked++;
                names.Append(names.Length > 0 ? ", " : "").Append(kv.Key).Append(" x").Append(kv.Value);
            }
        }

        var spawned = new StringBuilder();
        int n = 0;
        foreach (string st in stations)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(st);
            if (prefab == null)
            {
                continue;
            }

            Object.Instantiate(prefab, p.transform.position + p.transform.right * (3f + 3f * n++), Quaternion.identity);
            spawned.Append(spawned.Length > 0 ? ", " : "").Append(st);
        }

        string result =
            $"nocost off, picked up {picked}: {names}, stations: {(spawned.Length > 0 ? spawned.ToString() : "none")}";
        ModLog.Info("PickupFor: " + mod + " - " + result);
        return result;
    }

    /// <summary>
    ///     The game's unlock popups ("New crafting recipe" / "New build piece", MessageHud): every MessageHud field
    ///     with "unlock" in its name with its value (queue lengths, whether the popup object is active), so a test can
    ///     tell a popup is queued or on screen. Expected outcome: "name=value; ...".
    /// </summary>
    [TestHook("kc.unlockPopups")]
    private static string UnlockPopups()
    {
        MessageHud hud = MessageHud.instance;
        if (hud == null)
        {
            return "no MessageHud";
        }

        var sb = new StringBuilder();
        foreach (FieldInfo f in typeof(MessageHud).GetFields(Any))
        {
            if (f.Name.IndexOf("nlock", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            object v = f.GetValue(hud);
            string shown = ShownValue(v);
            sb.Append(sb.Length > 0 ? "; " : "").Append(f.Name).Append('=').Append(shown);
        }

        sb.Append(sb.Length > 0 ? "; " : "").Append("queued by the game since start=")
            .Append(UnlockQueueRecorder.Count);
        if (UnlockQueueRecorder.Recent.Length > 0)
        {
            sb.Append(" [").Append(UnlockQueueRecorder.Recent).Append(']');
        }

        string result = sb.ToString();
        ModLog.Info("UnlockPopups: " + result);
        return result;
    }

    /// <summary>
    ///     True when the game has nothing left to show of its unlock popups: the unlock queue is empty and no popup
    ///     slot is on screen (the last "New crafting recipe" popup has disappeared). A test waits on this before the
    ///     final screenshot. Expected outcome: true / false.
    /// </summary>
    [TestHook("kc.popupsIdle")]
    private static bool PopupsIdle()
    {
        MessageHud hud = MessageHud.instance;
        if (hud == null)
        {
            ModLog.Info("PopupsIdle: no MessageHud -> true");
            return true;
        }

        int queued = 0, shown = 0;
        foreach (FieldInfo f in typeof(MessageHud).GetFields(Any))
        {
            if (f.Name.IndexOf("nlock", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (!(f.GetValue(hud) is ICollection c))
            {
                continue;
            }

            if (f.Name.IndexOf("Queue", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                queued += c.Count;
            }
            else
            {
                foreach (object o in c)
                {
                    if (o is GameObject go && go != null && go.activeInHierarchy)
                    {
                        shown++;
                    }
                }
            }
        }

        bool idle = queued == 0 && shown == 0;
        ModLog.Info("PopupsIdle: queued=" + queued + " shown=" + shown + " -> " + idle);
        return idle;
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

        var stations = typeof(Player).GetField("m_knownStations", Any)?.GetValue(p) as Dictionary<string, int>;
        var mats = typeof(Player).GetField("m_knownMaterial", Any)?.GetValue(p) as HashSet<string>;
        string station = "none";
        if (recipe.m_craftingStation != null)
        {
            int lvl = -1;
            if (stations != null)
            {
                stations.TryGetValue(recipe.m_craftingStation.m_name, out lvl);
            }

            station = recipe.m_craftingStation.name + " lvl " + recipe.m_minStationLevel + " (known " +
                      (stations != null && stations.ContainsKey(recipe.m_craftingStation.m_name)
                          ? lvl.ToString()
                          : "no") + ")";
        }

        var lacks = new StringBuilder();
        foreach (Piece.Requirement r in recipe.m_resources)
        {
            if (r == null || r.m_resItem == null)
            {
                continue;
            }

            string n = r.m_resItem.m_itemData.m_shared.m_name;
            if (mats == null || !mats.Contains(n))
            {
                lacks.Append(lacks.Length > 0 ? ", " : "").Append(r.m_resItem.name);
            }
        }

        string result = " [station " + station + "; unknown materials: " +
                        (lacks.Length > 0 ? lacks.ToString() : "none") + "]";
        ModLog.Info("Why: " + go.name + result);
        return result;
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

    [SuppressMessage("Major Code Smell", "S1168:Empty arrays and collections should be returned instead of null",
        Justification =
            "null means no such list or the file could not be read; callers tell that apart from an empty list")]
    private static IList Recipes(InventoryGui gui)
    {
        FieldInfo field = typeof(InventoryGui).GetField("m_availableRecipes", Any);
        return field != null ? field.GetValue(gui) as IList : null;
    }

    private static Recipe RecipeOf(object pair)
    {
        if (pair == null)
        {
            return null;
        }

        PropertyInfo key = pair.GetType().GetProperty("Key");
        return key != null ? key.GetValue(pair, null) as Recipe : null;
    }
}

/// <summary>
///     Test only: remembers every call of the game's MessageHud.QueueUnlockMsg (topic: description), so a test can tell
///     the game DID queue an unlock popup for an item.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
[HarmonyPatch(typeof(MessageHud), nameof(MessageHud.QueueUnlockMsg))]
internal static class UnlockQueueRecorder
{
    private static readonly List<string> Seen = new();

    private static HashSet<string> only;
    internal static int Count { get; private set; }

    /// <summary>The last 12 queued popups, topic: description, separated by " | ".</summary>
    internal static string Recent
    {
        get
        {
            lock (Seen)
            {
                return string.Join(" | ", Seen.Skip(Math.Max(0, Seen.Count - 12)));
            }
        }
    }

    internal static int VanillaHidden { get; private set; }

    /// <summary>
    ///     From now on only popups for these item / piece names (the game's $tokens) reach the game's queue; the
    ///     vanilla unlocks a Hammer and its ingredients teach would otherwise take minutes to drain and bury the mod's
    ///     popups.
    /// </summary>
    internal static void OnlyShow(HashSet<string> names)
    {
        lock (Seen)
        {
            only = names;
        }

        ModLog.Info("UnlockQueueRecorder.OnlyShow: " + names.Count + " name(s)");
    }

    private static bool Prefix(string description)
    {
        bool pass;
        lock (Seen)
        {
            pass = only == null || only.Contains(description);
        }

        if (!pass)
        {
            VanillaHidden++;
        }

        return pass;
    }

    private static void Postfix(string topic, string description, bool __runOriginal)
    {
        lock (Seen)
        {
            if (only != null && !only.Contains(description))
            {
                return;
            }
        }

        Count++;
        int q = -1;
        try
        {
            FieldInfo f = typeof(MessageHud).GetField("m_unlockMsgQueue",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null && MessageHud.instance != null && f.GetValue(MessageHud.instance) is ICollection c)
            {
                q = c.Count;
            }
        }
        catch (Exception)
        {
            q = -2;
        }

        string sd = "n/a";
        try
        {
            Type t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ServerDevcommands.Settings", false))
                .FirstOrDefault(x => x != null);
            PropertyInfo prop = t != null
                ? t.GetProperty("DisableUnlockMessages",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                : null;
            if (prop != null)
            {
                sd = prop.GetValue(null, null).ToString();
            }
        }
        catch (Exception)
        {
            sd = "error";
        }

        string lab;
        try
        {
            Type tr = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.TestRules", false)).FirstOrDefault(x => x != null);
            Type di = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.Discovery", false)).FirstOrDefault(x => x != null);
            BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            lab = "hide=" + (tr?.GetField("HideUnlockPopups", all)?.GetValue(null) ?? "?") + " quiet=" +
                  (di?.GetProperty("Quiet", all)?.GetValue(null, null) ?? "?");
        }
        catch (Exception)
        {
            lab = "error";
        }

        ModLog.Info("UnlockQueued #" + Count + " lab(" + lab + ") original ran=" + __runOriginal + " sdDisable=" + sd +
                    " t=" + Time.realtimeSinceStartup.ToString("F1") + " '" + topic + ": " + description +
                    "' queue now " + q);
        lock (Seen)
        {
            Seen.Add(topic + ": " + description);
            if (Seen.Count > 200)
            {
                Seen.RemoveAt(0);
            }
        }
    }
}
