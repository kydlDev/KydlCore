// KyEntry.cs - One of the user's prefabs in the registry (DESIGN 3 / 6): where it comes from (mod GUID and name), what
// it is

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Features.Items.Contracts;

/// <summary>
///     One of the user's prefabs in the <see cref="KyItems" /> registry (DESIGN 3 / 6): where it comes from (mod GUID
///     and name), what it is and how it is named. Read only for consumers; made by the registry.
/// </summary>
public sealed class KyEntry
{
    private Sprite _icon;

    /// <summary>
    ///     The namespaced KY-Items id ("stevethetroll:slippers") of an explicit contribution; "" for a prefab found the
    ///     legacy way.
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>What it is: an item, a piece or a material (shown on the Materials tab).</summary>
    public KyKind Kind { get; set; }

    /// <summary>The GUID of the mod that registered it (e.g. "com.kydldev.DrainTarPit"); "" when unknown.</summary>
    public string ModGuid { get; set; } = "";

    /// <summary>The mod's name, or "build category KY-Items" for a piece found only by its category.</summary>
    public string ModName { get; set; } = "";

    /// <summary>
    ///     The localisation key / name from the game data ("$item_x" or a plain name); <see cref="DisplayName" /> is
    ///     the shown text.
    /// </summary>
    public string NameToken { get; set; } = "";

    /// <summary>The prefab name (the key: one entry per prefab name, case ignored).</summary>
    public string Prefab { get; set; }

    /// <summary>The prefab itself (null in unit tests).</summary>
    public GameObject PrefabObject { get; set; }

    /// <summary>
    ///     How the registry found it: "Contribute" (the spec API), "Register" / "category" (legacy, until every mod
    ///     contributes).
    /// </summary>
    public string Source { get; set; } = "";

    /// <summary>Free tags the registering mod gave (may be empty).</summary>
    public IReadOnlyList<string> Tags { get; set; } = new string[0];

    /// <summary>
    ///     The icon, read from the prefab EVERY time it is asked: a mod may swap it after registering (DrainTarPit puts
    ///     a placeholder first and renders the real icons when a world is loaded), so a copy taken at registration
    ///     would be the placeholder for good. Falls back to the icon seen at registration.
    /// </summary>
    public Sprite Icon
    {
        get
        {
            Sprite live = LiveIcon();
            return live != null ? live : _icon;
        }
        set => _icon = value;
    }

    /// <summary>
    ///     The name shown to the player: the token localised when the game's text is ready, else the token or the
    ///     prefab name.
    /// </summary>
    public string DisplayName
    {
        get
        {
            string token = string.IsNullOrEmpty(NameToken) ? Prefab : NameToken;
            return Localization.instance != null ? Localization.instance.Localize(token) : token;
        }
    }

    private static Sprite FirstOf(Sprite[] icons)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyEntry.FirstOf", CoreLog.Brief, $"KyEntry.FirstOf(icons={CoreLog.Shown(icons)})");
        }

        Sprite result = icons is { Length: > 0 } ? icons[0] : null;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyEntry.FirstOf:returns", CoreLog.Brief,
                $"KyEntry.FirstOf: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private Sprite LiveIcon()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose("KyEntry.LiveIcon()");
        }

        if (PrefabObject == null)
        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose("KyEntry.LiveIcon: returns null (line 48)");
            }

            return null;
        }

        ItemDrop drop = PrefabObject.GetComponent<ItemDrop>();
        if (drop != null)
        {
            Sprite[] icons = drop.m_itemData.m_shared.m_icons;
            {
                Sprite liveIcon = FirstOf(icons);
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose($"KyEntry.LiveIcon: returns {CoreLog.Shown(liveIcon)} (line 53)");
                }

                return liveIcon;
            }
        }

        Piece piece = PrefabObject.GetComponent<Piece>();
        if (piece != null)
        {
            Sprite liveIconResult = piece.m_icon;
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyEntry.LiveIcon: returns {CoreLog.Shown(liveIconResult)} (line 56)");
            }

            return liveIconResult;
        }

        {
            Sprite depositIcon = DepositIcon(PrefabObject);
            if (CoreLog.IsOn())
            {
                ModLog.Verbose($"KyEntry.LiveIcon: returns {CoreLog.Shown(depositIcon)} (line 57)");
            }

            return depositIcon;
        }
    }

    /// <summary>
    ///     A deposit (Pickable) has no icon of its own: it shows the icon of what it yields. Null when there is none.
    /// </summary>
    internal static Sprite DepositIcon(GameObject go)
    {
        if (CoreLog.Due("KyEntry.DepositIcon", CoreLog.Brief))
        {
            ModLog.Every("KyEntry.DepositIcon", CoreLog.Brief, $"KyEntry.DepositIcon(go={CoreLog.Shown(go)})");
        }

        Pickable pick = go != null ? go.GetComponent<Pickable>() : null;
        ItemDrop yields = pick != null && pick.m_itemPrefab != null ? pick.m_itemPrefab.GetComponent<ItemDrop>() : null;
        Sprite[] icons = yields != null ? yields.m_itemData.m_shared.m_icons : null;
        {
            Sprite depositIcon = icons != null && icons.Length > 0 ? icons[0] : null;
            if (CoreLog.Due("KyEntry.DepositIcon:67", CoreLog.Brief))
            {
                ModLog.Every("KyEntry.DepositIcon:67", CoreLog.Brief,
                    $"KyEntry.DepositIcon: returns {CoreLog.Shown(depositIcon)} (line 67)");
            }

            return depositIcon;
        }
    }
}
