using System;
using System.IO;
using System.Linq;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Features.Diagnostics.Contracts;
using KydlCore.Features.Diagnostics.Infrastructure;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Features.Items.Contracts;
using KydlCore.Integrations.Valheim;
using KydlCore.Presentation.Hub.Registration;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     KydlCore D-084: hooks for DrakesTestLab (KydlCore-Mod/tests/TestLab/suites/KydlCore). They call the REAL hub /
///     registry code; reads return short values a suite can compare.
/// </summary>
internal static class TestHooks
{
    /// Every test starts here (MIGRATION_DECISIONS C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70
    /// m from the lab start, facing +z, god mode on.
    [TestHook("kc.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// <summary>
    ///     All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    /// </summary>
    [TestHook("kc.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// <summary>
    ///     D-176: errors of ANY KydlDev mod since this test started (the lab's "Test state reset." line or
    ///     kc.errorMark), from every log source - also Unity-log exceptions whose stack names our code, which noErrors
    ///     with a source misses. "errors 0" or
    ///     "errors N;
    ///     first: ...". Every template test asserts it: { "check": "hook", "name": "kc.errorsThisTest", "expect":
    ///     "errors 0" }.
    /// </summary>
    [TestHook("kc.errorsThisTest")]
    private static string ErrorsThisTest()
    {
        return ErrorWatch.SinceMarkText();
    }

    /// <summary>
    ///     D-176: errors seen so far no longer count for kc.errorsThisTest (a test that causes an error on purpose
    ///     marks after it). Returns "marked, N dropped".
    /// </summary>
    [TestHook("kc.errorMark")]
    private static string ErrorMark()
    {
        return $"marked, {ErrorWatch.Mark("kc.errorMark hook")} dropped";
    }

    /// <summary>
    ///     D-176: the KyKeyHints panel on screen, both sides: "item I; keys: ...; pad: ...; layouts L/N live" or "no
    ///     panel shown".
    /// </summary>
    [TestHook("kc.keyHintRows")]
    private static string KeyHintRows()
    {
        return KeyHintPanels.Describe();
    }

    /// <summary>
    ///     D-176: the hub's gamepad combo (open / close) without a controller. Returns whether the hub is open
    ///     afterwards.
    /// </summary>
    [TestHook("kc.padCombo")]
    private static bool PadCombo()
    {
        return HubPad.ComboForTests();
    }

    /// <summary>
    ///     D-177: queues one press of a mod's gamepad combo (KyPadCombo; the full id "Mod/Section/Key" or its end
    ///     "Section/Key"). Returns the full id, or "no combo ..." with the known ids.
    /// </summary>
    [TestHook("kc.padComboPress")]
    private static string PadComboPress(string id)
    {
        return KyPadCombo.PressForTests(id);
    }

    /// <summary>
    ///     D-177: every bound gamepad combo of every mod as "id=shown" ("CargoToGo/Controls/Pack Gamepad Combo=LT + LB
    ///     + Y; ...").
    /// </summary>
    [TestHook("kc.padCombos")]
    private static string PadCombos()
    {
        return KyPadCombo.List();
    }

    /// <summary>
    ///     The game's own level-up text for a mod skill with a NEGATIVE number (identifier "GunPowdered.Muskets" =
    ///     -2030942280), looked up the way the game does ("$msg_skillup $skill_" + number + ": 1"). Expected outcome: "
    ///     <number>
    ///         -> Skill improved KcTestSkill: 1 | name: KcTestSkill" (the level-up line, then the skills-screen name).
    /// </summary>
    [TestHook("kc.skillLevelupText")]
    private static string SkillLevelupText()
    {
        Skills.SkillType type =
            KySkills.Add("GunPowdered.Muskets", "KcTestSkill", "A test skill of the KydlCore lab.", null);
        string text = Localization.instance.Localize("$msg_skillup $skill_" + type.ToString().ToLower() + ": 1");
        string name =
            Localization.instance.Localize("$skill_" +
                                           type.ToString()
                                               // the skills screen and the status effects look the name up like this
                                               .ToLower());
        return (int)type + " -> " + text + " | name: " + name;
    }

    /// <summary>
    ///     D-177: how many gamepad combos of all mods (and the hub's) are the same; each one is also logged as a
    ///     warning.
    /// </summary>
    [TestHook("kc.padComboClashes")]
    private static int PadComboClashes()
    {
        return KyPadCombo.WarnClashes();
    }

    /// <summary>
    ///     D-177: the gamepad buttons mods claim (KyPadMask) as "button=on/off (why)"; on = the game reads that control
    ///     as not pressed right now.
    /// </summary>
    [TestHook("kc.padMask")]
    private static string PadMask()
    {
        return KyPadMask.Describe();
    }

    /// <summary>
    ///     D-177: would the game read this game button ("JoyHotbarUse", "JoyGP", "JoyDPadUp") as not pressed right now
    ///     because a mod claims its control? true / false.
    /// </summary>
    [TestHook("kc.padMaskBlocks")]
    private static bool PadMaskBlocks(string name)
    {
        return KyPadMask.Blocks(ZInput.instance, name);
    }

    /// <summary>
    ///     D-176: one gamepad press on the front KydlCore window, through the same code as the controller: up, down,
    ///     left, right, a, b, lb, rb, lt, rt, rsup, rsdown. Returns "&lt;cmd&gt;: focus &lt;control&gt;" (e.g. "down:
    ///     focus Toggle 'Enable' on").
    /// </summary>
    [TestHook("kc.pad")]
    private static string Pad(string cmd)
    {
        return HubPad.Command(cmd);
    }

    /// <summary>
    ///     D-176: presses `cmd` (default down) until the gamepad focus describes a control containing `text`, at most
    ///     `max` presses. Returns "found after N: &lt;control&gt;" or "not found after N: &lt;control&gt;".
    /// </summary>
    [TestHook("kc.padFind")]
    private static string PadFind(string text, string cmd = "down", int max = 40)
    {
        string focus = HubPad.FocusText();
        int n = 0;
        while (n < max && focus.IndexOf(text ?? "", StringComparison.OrdinalIgnoreCase) < 0)
        {
            HubPad.Command(string.IsNullOrEmpty(cmd) ? "down" : cmd);
            focus = HubPad.FocusText();
            n++;
        }

        bool found = focus.IndexOf(text ?? "", StringComparison.OrdinalIgnoreCase) >= 0;
        string result = $"{(found ? "found" : "not found")} after {n}: {focus}";
        ModLog.Verbose($"TestHooks.PadFind('{text}', {cmd}, {max}): {result}");
        return result;
    }

    /// <summary>D-176: what the gamepad focus is on.</summary>
    [TestHook("kc.padFocus")]
    private static string PadFocus()
    {
        return HubPad.FocusText();
    }

    [TestHook("kc.hubOpen")]
    private static bool HubOpen(string mod = null, string tab = null)
    {
        KyHub.Open(string.IsNullOrEmpty(mod) ? null : mod, string.IsNullOrEmpty(tab) ? null : tab);
        return KyHub.IsOpen;
    }

    /// <summary>
    ///     KydlCore D-096: sets the KY-Items view (grid = true) and builds the KY-Items page as the hub does. Returns
    ///     "grid|list, cards C, rows R, button B": C = icon cards of the grid, R = entries, B = the view button's text.
    /// </summary>
    [TestHook("kc.kyItemsView")]
    private static string KyItemsView(bool grid)
    {
        if (ModSettings.KyItemsView == null)
        {
            return "no setting";
        }

        ModSettings.KyItemsView.Value = grid ? ItemsView.Grid : ItemsView.List;
        VisualElement page = KyItemsTab.BuildPage(KyItemsTab.ItemsId);
        int cards = page.Query("kydl-item-card").ToList().Count;
        Button button = page.Q<Button>("kydl-kyitems-view");
        int entries = KyItems.All.Count(e => e.Kind != KyKind.Material);
        return
            $"{(KyItemsTab.Grid ? "grid" : "list")}, cards {cards}, entries {entries}, one card " +
            $"each {cards == entries}, button {(button != null ? button.text : "none")}";
    }

    /// <summary>
    ///     Rule 42 (visual in-game check of icons): lists only the KY-Items of one mod (guid) on the KY-Items page, ""
    ///     = all mods again, so a GameProbe shot of the grid shows exactly that mod's icons. Returns how many entries
    ///     of that mod the page lists (non-material).
    /// </summary>
    [TestHook("kc.kyItemsFilter")]
    private static int KyItemsFilter(string mod)
    {
        KyItemsTab.ModFilter = mod ?? "";
        return string.IsNullOrEmpty(mod)
            ? KyItems.All.Count(e => e.Kind != KyKind.Material)
            : KyItems.ByMod(mod).Count(e => e.Kind != KyKind.Material);
    }

    /// <summary>
    ///     Rule 42: the icons of one mod's KY-Items entries (non-material): "entries E, with icon I, smallest WxH,
    ///     below MIN B" (B = icons whose shorter side is under minPx; a missing icon counts as below). The numeric
    ///     limit lives here because min on a hook step is ignored by the lab.
    /// </summary>
    [TestHook("kc.itemsIcons")]
    private static string ItemsIcons(string mod, int minPx)
    {
        int entries = 0, withIcon = 0, below = 0;
        float smallest = float.MaxValue, smallestOther = 0f;
        foreach (KyEntry e in KyItems.ByMod(mod).Where(x => x.Kind != KyKind.Material))
        {
            entries++;
            Sprite icon = e.Icon;
            if (icon == null)
            {
                below++;
                continue;
            }

            withIcon++;
            float w = icon.rect.width, h = icon.rect.height, side = w < h ? w : h;
            if (side < smallest)
            {
                smallest = side;
                smallestOther = w < h ? h : w;
            }

            if (side < minPx)
            {
                below++;
            }
        }

        return
            $"entries {entries}, with icon {withIcon}, " +
            $"smallest {(withIcon > 0 ? smallest.ToString("0") + "x" + smallestOther.ToString("0") : "none")}, " +
            $"below {minPx} {below}";
    }

    [TestHook("kc.hubIsOpen")]
    private static bool HubIsOpen()
    {
        return KyHub.IsOpen;
    }

    [TestHook("kc.hubClose")]
    private static bool HubClose()
    {
        KyHub.Close();
        return KyHub.IsOpen;
    }

    /// <summary>Mods in the hub's row 1 (comma separated guids); the hub reads them when it opens.</summary>
    [TestHook("kc.hubMods")]
    private static string HubMods()
    {
        return string.Join(",", KyHub.Model.ModGuids().ToArray());
    }

    /// <summary>Number of row-2 tabs the mod has in the hub.</summary>
    [TestHook("kc.hubTabCount")]
    private static int HubTabCount(string mod)
    {
        return KyHub.Model.TabIds(mod).Length;
    }

    /// <summary>
    ///     The mod has at least min row-2 tabs (a numeric limit has to live in the hook: min on a hook step is ignored
    ///     by the lab).
    /// </summary>
    [TestHook("kc.hubTabsAtLeast")]
    private static bool HubTabsAtLeast(string mod, int min)
    {
        return KyHub.Model.TabIds(mod).Length >= min;
    }

    /// <summary>The mod has this tab; a tab shown as one tab per config category (1.1.1) still counts.</summary>
    [TestHook("kc.hubHasTab")]
    private static bool HubHasTab(string mod, string tab)
    {
        return KyHub.Model.HasTab(mod, tab);
    }

    [TestHook("kc.hubTabs")]
    private static string HubTabs(string mod)
    {
        return string.Join(",", KyHub.Model.TabIds(mod));
    }

    /// <summary>Number of KY-Items entries of one mod (0 = all mods).</summary>
    [TestHook("kc.itemsCount")]
    private static int ItemsCount(string mod = null)
    {
        return string.IsNullOrEmpty(mod) ? KyItems.All.Count : KyItems.ByMod(mod).Count();
    }

    /// <summary>
    ///     At least min KY-Items entries of one mod (empty = all mods); a limit in the hook because min on a hook step
    ///     is ignored by the lab.
    /// </summary>
    [TestHook("kc.itemsAtLeast")]
    private static bool ItemsAtLeast(int min, string mod = null)
    {
        return ItemsCount(mod) >= min;
    }

    [TestHook("kc.itemsReady")]
    private static bool ItemsReady()
    {
        return KyItems.Ready;
    }

    /// <summary>
    ///     Spec 5: the real KyItems.Contribute with a game prefab (listing only, never added to the game). Returns the
    ///     KyResult text.
    /// </summary>
    [TestHook("kc.itemsContribute")]
    private static string ItemsContribute(string id, string prefab, string owner)
    {
        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (go == null && ObjectDB.instance != null)
        {
            go = ObjectDB.instance.GetItemPrefab(prefab);
        }

        return KyItems.Contribute(new KyContribution { Id = id, ModGuid = owner, Prefab = go, Kind = KyKind.Item })
            .ToString();
    }

    /// <summary>The prefab name listed under a contribution id ("" when none).</summary>
    [TestHook("kc.itemsById")]
    private static string ItemsById(string id)
    {
        KyEntry e = KyItems.FindById(id);
        return e != null ? e.Prefab : "";
    }

    [TestHook("kc.itemsWithdraw")]
    private static bool ItemsWithdraw(string id)
    {
        return KyItems.Withdraw(id);
    }

    /// <summary>
    ///     1.1.0: the real FlightRecorder.Track on the local player (with one fact text). Returns whether it is
    ///     tracked.
    /// </summary>
    [TestHook("kc.flightTrackPlayer")]
    private static bool FlightTrackPlayer(string label)
    {
        return FlightRecorder.Track(Player.m_localPlayer, label, () => "lab fact");
    }

    [TestHook("kc.flightUntrack")]
    private static bool FlightUntrack()
    {
        return FlightRecorder.Untrack(Player.m_localPlayer);
    }

    [TestHook("kc.flightNote")]
    private static bool FlightNote(string text)
    {
        return FlightRecorder.Note(text);
    }

    /// <summary>The real FlightRecorder.Dump: the dump file's path ("" when none was written).</summary>
    [TestHook("kc.flightDump")]
    private static string FlightDump(string reason)
    {
        return FlightRecorder.Dump(reason) ?? "";
    }

    /// <summary>Whether the newest dump file of this game start exists and holds the text.</summary>
    [TestHook("kc.flightDumpHas")]
    private static bool FlightDumpHas(string text)
    {
        string path = FlightRecorder.LastDumpPath;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            ModLog.Verbose(
                $"TestHooks.FlightDumpHas: returns false - no dump file of this game start (path " +
                $"'{path ?? "<none>"}')");
            return false;
        }

        try
        {
            bool has = File.ReadAllText(path).Contains(text);
            ModLog.Verbose($"TestHooks.FlightDumpHas: '{text}' in {Path.GetFileName(path)} = {has}");
            return has;
        }
        catch (IOException e)
        {
            ModLog.Warn(
                $"TestHooks.FlightDumpHas: reading {path} failed ({e.GetType().FullName}): {e.Message} - returns " +
                $"false");
            return false;
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn(
                $"TestHooks.FlightDumpHas: no access to {path} ({e.GetType().FullName}): {e.Message} - returns false");
            return false;
        }
    }
}
