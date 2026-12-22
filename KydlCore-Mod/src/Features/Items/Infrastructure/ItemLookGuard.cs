// ItemLookGuard.cs - Safeguard (user, 2026-11-30: slippers shown as the bare key "[stevethetroll_slippers]", whips and
// crops drawn

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Items.Contracts;
using UnityEngine;

namespace KydlCore.Features.Items.Infrastructure;

/// <summary>
///     Safeguard (user, 2026-11-30: slippers shown as the bare key "[stevethetroll_slippers]", whips and crops drawn
///     with one wrong picture): every time the KY-Items list is read, each item / piece a mod contributes is looked at
///     the way a player sees it. A name or description that still is a bare key, an item without an icon, an icon
///     smaller than 64 px or named like a logo, and two items of one mod with the same picture are logged as ERRORS
///     (once each), so they show in the mod's log and fail every TestLab test (its "errors 0" check) instead of
///     reaching a player unnoticed.
/// </summary>
internal static class ItemLookGuard
{
    private const float MinIconPx = 64f;
    private static readonly HashSet<string> Reported = new();

    /// <summary>
    ///     True when the text the game shows is empty, still has a "$" or "[", or is the bare key. Expected outcome:
    ///     true for "[key]", "$key" and "key" shown for token "$key".
    /// </summary>
    internal static bool BadText(string shown, string token)
    {
        bool bad = string.IsNullOrWhiteSpace(shown) || shown.StartsWith("[", StringComparison.Ordinal) ||
                   shown.Contains("$") || IsBareKey(shown, token);
        ModLog.Verbose($"ItemLookGuard.BadText: shown='{shown}', token='{token}' -> {bad}");
        return bad;
    }

    private static bool IsBareKey(string shown, string token)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("ItemLookGuard.IsBareKey", CoreLog.Brief,
                $"ItemLookGuard.IsBareKey(shown={CoreLog.Shown(shown)}, token={CoreLog.Shown(token)})");
        }

        bool result = !string.IsNullOrEmpty(token) && token.StartsWith("$", StringComparison.Ordinal) &&
                      string.Equals(shown, token.TrimStart('$'), StringComparison.OrdinalIgnoreCase);

        if (CoreLog.IsOn())
        {
            ModLog.Every("ItemLookGuard.IsBareKey:returns", CoreLog.Brief,
                $"ItemLookGuard.IsBareKey: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     True when the icon is missing, too small or named like a mod logo / banner. Expected outcome: false for a
    ///     sprite of at least 64 px.
    /// </summary>
    internal static bool BadIcon(Sprite icon)
    {
        if (icon == null)
        {
            ModLog.Verbose("ItemLookGuard.BadIcon: no icon -> true");
            return true;
        }

        string name = ((icon.texture != null ? icon.texture.name : "") + " " + icon.name).ToLowerInvariant();
        bool bad = Math.Min(icon.rect.width, icon.rect.height) < MinIconPx || name.Contains("logo") ||
                   name.Contains("banner");
        ModLog.Verbose($"ItemLookGuard.BadIcon: icon {icon.name} {icon.rect.width}x{icon.rect.height} -> {bad}");
        return bad;
    }

    /// <summary>
    ///     Looks at every non-material entry. Needs the game's Localization (returns 0 before it exists). Expected
    ///     outcome: the number of problems found (each is logged once as an Error).
    /// </summary>
    internal static int Check(IReadOnlyList<KyEntry> entries)
    {
        Localization loc = Localization.instance;
        if (loc == null || entries == null)
        {
            ModLog.Verbose("ItemLookGuard.Check: no Localization or no entries yet - nothing checked");
            return 0;
        }

        int problems = 0;
        var iconOwner = new Dictionary<string, string>();
        foreach (KyEntry e in entries)
        {
            if (e.Kind == KyKind.Material || e.PrefabObject == null)
            {
                continue;
            }

            problems += CheckEntry(loc, e, iconOwner);
        }

        ModLog.Verbose($"ItemLookGuard.Check: {entries.Count} entr(ies) looked at, {problems} problem(s)");
        return problems;
    }

    private static int CheckEntry(Localization loc, KyEntry e, Dictionary<string, string> iconOwner)
    {
        int found = 0;
        string token = e.NameToken ?? "", desc = "";
        ItemDrop drop = e.PrefabObject.GetComponent<ItemDrop>();
        Piece piece = e.PrefabObject.GetComponent<Piece>();
        if (drop != null)
        {
            desc = drop.m_itemData.m_shared.m_description;
        }
        else if (piece != null)
        {
            desc = piece.m_description;
        }
        else
        {
            // no other case needs anything here
        }

        if (BadText(loc.Localize(token), token))
        {
            found += Report(e, "name", "shows '" + loc.Localize(token) + "' (token " + token + ")");
        }

        if (!string.IsNullOrEmpty(desc) && BadText(loc.Localize(desc), desc))
        {
            found += Report(e, "description", "shows '" + loc.Localize(desc) + "' (token " + desc + ")");
        }

        if (BadIcon(e.Icon))
        {
            found += Report(e, "icon", "is missing, under " + MinIconPx + " px or a logo");
            ModLog.Verbose($"ItemLookGuard.CheckEntry: {e.Prefab} {found} problem(s) (icon)");
            return found;
        }

        string key = e.ModGuid + "|" + e.Icon.name;
        string other;
        if (iconOwner.TryGetValue(key, out other))
        {
            found += Report(e, "icon", "is the same picture (" + e.Icon.name + ") as " + other);
        }
        else
        {
            iconOwner[key] = e.Prefab;
        }

        ModLog.Verbose($"ItemLookGuard.CheckEntry: {e.Prefab} {found} problem(s)");
        return found;
    }

    private static int Report(KyEntry e, string what, string detail)
    {
        string id = e.Prefab + "|" + what;
        if (!Reported.Add(id))
        {
            ModLog.Verbose($"ItemLookGuard.Report: {id} was already reported");
            return 1;
        }

        ModLog.Error($"ItemLookGuard: {e.ModName} / {e.Prefab}: the {what} {detail} - a player would see this");
        return 1;
    }
}
