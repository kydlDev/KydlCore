// LabFixtureHooks.cs - KydlCore: a test mod and test items of KydlCore's own, so its lab suite never needs another mod

using System.Linq;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Items.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that register a "KydlCore Lab" mod (3 tabs) in the hub and 5 vanilla items in KY-Items, so the hub and
///     registry tests of the KydlCore suite do not depend on ChestDecor, WhipItUp or any other mod being installed.
/// </summary>
internal static class LabFixtureHooks
{
    private const string LabGuid = "com.kydldev.KydlCoreLab";
    private const string LabTitle = "KydlCore Lab";
    private static readonly string[] LabTabs = { "alpha", "beta", "gamma" };
    private static readonly string[] LabPrefabs = { "Flint", "Resin", "Coal", "Feathers", "Honey" };

    /// <summary>Registers the lab mod with its 3 tabs in the hub. Returns the guid and the tab count.</summary>
    [TestHook("kc.labModAdd")]
    private static string LabModAdd()
    {
        KyHub.Model.AddMod(LabGuid, LabTitle);
        foreach (string tab in LabTabs)
        {
            string text = $"{LabTitle} {tab}";
            KyHub.AddTab(LabGuid, tab, tab, () => new Label(text));
        }

        return $"{LabGuid}, {LabTabs.Count(t => KyHub.HasTab(LabGuid, t))} tabs";
    }

    /// <summary>Removes the lab mod's tabs again. Returns how many tabs are left (0 when clean).</summary>
    [TestHook("kc.labModRemove")]
    private static int LabModRemove()
    {
        foreach (string tab in LabTabs)
        {
            KyHub.RemoveTab(LabGuid, tab);
        }

        KyHub.Model.RemoveMod(LabGuid);
        return LabTabs.Count(t => KyHub.HasTab(LabGuid, t));
    }

    /// <summary>The row-1 title of a mod in the hub ("" when the mod is not in row 1).</summary>
    [TestHook("kc.hubModTitle")]
    private static string HubModTitle(string mod)
    {
        return KyHub.Model.ModTitle(mod) ?? "";
    }

    /// <summary>Contributes 5 vanilla prefabs as KydlCore's own lab items. Returns how many were accepted.</summary>
    [TestHook("kc.labItemsAdd")]
    private static int LabItemsAdd()
    {
        return LabPrefabs.Count(AddItem);
    }

    /// <summary>Withdraws the lab items again. Returns how many lab items are still listed (0 when clean).</summary>
    [TestHook("kc.labItemsRemove")]
    private static int LabItemsRemove()
    {
        foreach (string prefab in LabPrefabs)
        {
            KyItems.Withdraw(IdOf(prefab));
        }

        return LabPrefabs.Count(p => KyItems.FindById(IdOf(p)) != null);
    }

    private static string IdOf(string prefab)
    {
        return $"kydlcore:lab_{prefab.ToLowerInvariant()}";
    }

    private static bool AddItem(string prefab)
    {
        GameObject go = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(prefab) : null;
        if (go == null)
        {
            return false;
        }

        var contribution = new KyContribution();
        contribution.Id = IdOf(prefab);
        contribution.ModGuid = "com.kydldev.KydlCore";
        contribution.Prefab = go;
        contribution.Kind = KyKind.Item;
        string result = KyItems.Contribute(contribution).ToString();
        return result.Contains("accepted");
    }
}
