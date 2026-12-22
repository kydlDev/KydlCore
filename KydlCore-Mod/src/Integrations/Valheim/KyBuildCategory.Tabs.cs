// KyBuildCategory.Tabs.cs - the ky build category tabs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KydlCore.Integrations.Valheim;

internal static partial class KyBuildCategory
{
    private const float Vector23 = 3f;
    private const float FontSizeMin10 = 10f;
    private const float FontSizeMax20 = 20f;
    private const float LineSpacing0_8 = 0.8f;
    private const float Plus0_5 = 0.5f;

    private static bool HasNoTabs(Hud hud)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyBuildCategory.HasNoTabs", CoreLog.Brief,
                $"KyBuildCategory.HasNoTabs(hud={CoreLog.Shown(hud)})");
        }

        bool result = hud == null || hud.m_pieceCategoryTabs == null || hud.m_pieceCategoryTabs.Length == 0;

        if (CoreLog.IsOn())
        {
            ModLog.Every("KyBuildCategory.HasNoTabs:returns", CoreLog.Brief,
                $"KyBuildCategory.HasNoTabs: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static void AfterTabsMade(Hud hud, int made)
    {
        ModLog.Verbose($"KyBuildCategory.AfterTabsMade(made={made})");
        if (made <= 0)
        {
            ModLog.Verbose("KyBuildCategory.AfterTabsMade: returns, no tab was made");
            return;
        }

        if (Player.m_localPlayer != null && BuildPieces(Player.m_localPlayer) != null)
        {
            UpdateAvailablePieces?.Invoke(Player.m_localPlayer, null);
        }

        ModLog.Verbose($"KyBuildCategory: {made} Hud category tab(s) made (now {hud.m_pieceCategoryTabs.Length})");
    }

    private static int CreateTabs()
    {
        Hud hud = Hud.instance;
        if (HasNoTabs(hud))
        {
            if (CoreLog.Due("KyBuildCategory.CreateTabs:0", CoreLog.Normal))
            {
                ModLog.Every("KyBuildCategory.CreateTabs:0", CoreLog.Normal,
                    $"KyBuildCategory.CreateTabs: no Hud tabs yet - hud={hud != null}");
            }

            return 0;
        }

        int made = 0;
        for (int i = hud.m_pieceCategoryTabs.Length; i < MaxCategory(); i++)
        {
            GameObject tab = CreateTab(hud);
            hud.m_pieceCategoryTabs = hud.m_pieceCategoryTabs.AddItem(tab).ToArray();
            made++;
        }

        AfterTabsMade(hud, made);
        ModLog.Verbose($"KyBuildCategory.CreateTabs: returns {made}");
        return made;
    }

    private static GameObject CreateTab(Hud hud)
    {
        GameObject first = hud.m_pieceCategoryTabs[0];
        GameObject tab = Object.Instantiate(first, first.transform.parent);
        tab.SetActive(false);
        UIInputHandler input = tab.GetComponent<UIInputHandler>() ?? tab.AddComponent<UIInputHandler>();
        MethodInfo click = AccessTools.Method(typeof(Hud), "OnLeftClickCategory", new[] { typeof(UIInputHandler) });
        if (click != null)
        {
            input.m_onLeftDown = (Action<UIInputHandler>)Delegate.Combine(input.m_onLeftDown,
                (Action<UIInputHandler>)Delegate.CreateDelegate(typeof(Action<UIInputHandler>), hud, click));
        }

        foreach (TMP_Text text in tab.GetComponentsInChildren<TMP_Text>(true))
        {
            text.rectTransform.offsetMin = new Vector2(3f, 1f);
            text.rectTransform.offsetMax = new Vector2(-Vector23, -1f);
            text.enableAutoSizing = true;
            text.fontSizeMin = FontSizeMin10;
            text.fontSizeMax = FontSizeMax20;
            text.lineSpacing = LineSpacing0_8;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.CreateTab: tab cloned from '{first.name}', click handler={click != null}");
        }

        return tab;
    }

    private static int UpdateTableCategories(PieceTable table, HashSet<Piece.PieceCategory> visible)
    {
        int changed = 0;
        for (int i = 0; i < (int)VanillaMax; i++)
        {
            changed += Toggle(table, (Piece.PieceCategory)i, visible, VanillaLabel((Piece.PieceCategory)i));
        }

        foreach (KeyValuePair<string, Piece.PieceCategory> kv in Own)
        {
            changed += Toggle(table, kv.Value, visible, "$" + Token(kv.Key));
        }

        if (changed > 0 && CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyBuildCategory.UpdateTableCategories: {changed} category entr{(changed == 1 ? "y" : "ies")} " +
                $"changed");
        }

        return changed;
    }

    private static int Toggle(PieceTable table, Piece.PieceCategory cat, HashSet<Piece.PieceCategory> visible,
        string label)
    {
        bool want = visible.Contains(cat), has = table.m_categories.Contains(cat);
        int changed = 0;
        if (want && !has)
        {
            table.m_categories.Add(cat);
            table.m_categoryLabels.Add(label);
            changed = 1;
        }
        else if (!want && has)
        {
            int i = table.m_categories.IndexOf(cat);
            table.m_categories.RemoveAt(i);
            table.m_categoryLabels.RemoveAt(i);
            changed = 1;
        }
        else
        {
            // no other case needs anything here
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"KyBuildCategory.Toggle: category {(int)cat} '{label}' wanted={want}, was in table={has} -> " +
                $"changed={changed}");
        }

        return changed;
    }

    private static void LearnVanillaLabels(PieceTable t)
    {
        ModLog.Verbose($"KyBuildCategory.LearnVanillaLabels: table '{t.name}' has {t.m_categories.Count} categories");
        for (int j = 0; j < t.m_categories.Count && j < t.m_categoryLabels.Count; j++)
        {
            if (!VanillaLabels.ContainsKey(t.m_categories[j]) && !string.IsNullOrEmpty(t.m_categoryLabels[j]))
            {
                VanillaLabels[t.m_categories[j]] = t.m_categoryLabels[j];
            }
        }
    }

    private static string VanillaLabel(Piece.PieceCategory cat)
    {
        if (!VanillaLabels.ContainsKey(cat))
        {
            foreach (PieceTable t in Resources.FindObjectsOfTypeAll<PieceTable>())
            {
                LearnVanillaLabels(t);
            }
        }

        string found = VanillaLabels.TryGetValue(cat, out string label) ? label : string.Empty;
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.VanillaLabel: {(int)cat} -> '{found}'");
        }

        return found;
    }

    private static int LayoutTabs(PieceTable table)
    {
        Hud hud = Hud.instance;
        var first = (RectTransform)hud.m_pieceCategoryTabs[0].transform;
        var root = (RectTransform)hud.m_pieceCategoryRoot.transform;
        var window = (RectTransform)hud.m_pieceSelectionWindow.transform;
        if (first.parent.TryGetComponent(out HorizontalLayoutGroup row))
        {
            row.enabled = false;
        }

        Vector2 size = first.rect.size;
        int perRow = Mathf.Max((int)(root.rect.width / size.x), 1);
        int count = table.m_categories.Count;
        if (first.parent.TryGetComponent(out GridLayoutGroup grid))
        {
            grid.constraintCount = perRow;
        }

        var origin = new Vector2(-size.x * perRow / 2f + size.x / 2f,
            (size.y + 1f) * Mathf.Floor((count - 1) / (float)perRow) + 5f);
        int placed = 0;
        for (int i = 0; i < count && i < hud.m_pieceCategoryTabs.Length; i++)
        {
            RectTransform rt = hud.m_pieceCategoryTabs[i].GetComponent<RectTransform>();
            rt.anchoredPosition = origin + new Vector2(size.x * (placed % perRow),
                -(size.y + 1f) * (Mathf.Floor(placed / (float)perRow) + Plus0_5));
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            placed++;
        }

        var background = (RectTransform)window.Find("Bkg2");
        if (background != null)
        {
            background.offsetMax = new Vector2(background.offsetMax.x,
                (size.y + 1f) * Mathf.Max(0, Mathf.FloorToInt((placed - 1) / (float)perRow)));
        }
        else
        {
            ModLog.Verbose(
                $"KyBuildCategory.LayoutTabs: background 'Bkg2' not found under '{window.name}' - window not resized");
        }

        Localize localize = hud.GetComponentInParent<Localize>();
        if (localize != null)
        {
            localize.RefreshLocalization();
        }

        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyBuildCategory.LayoutTabs: {placed} tab(s), {perRow} per row, tab size {size}");
        }

        return placed;
    }
}
