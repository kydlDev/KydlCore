// PadTestHooks.cs - KydlCore D-176: the gamepad and key-hint hooks for DrakesTestLab (split from TestHooks)

using System;
using KydlCore.Common;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Testing.TestHooks;

/// <summary>KydlCore D-176: hooks for the gamepad (combos, mask, focus) and the key-hint panel.</summary>
internal static class PadTestHooks
{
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
    ///     KydlCore 1.3.0: queues one press of a mod's keyboard key (KyKey; the full id "Mod/Section/Key" or its end
    ///     "Section/Key"). Returns the full id, or "no key ..." with the known ids.
    /// </summary>
    [TestHook("kc.keyPress")]
    private static string KeyPress(string id)
    {
        return KyKey.PressForTests(id);
    }

    /// <summary>
    ///     KydlCore 1.3.0: every bound keyboard key of every mod as "id=shown" ("KyBoatStoolChests/Controls/Stool
    ///     Key=Shift+E; ...").
    /// </summary>
    [TestHook("kc.keys")]
    private static string Keys()
    {
        return KyKey.List();
    }

    /// <summary>
    ///     The game's own level-up text for a mod skill with a NEGATIVE number (identifier "GunPowdered.Muskets" =
    ///     -2030942280), looked up the way the game does ("$msg_skillup $skill_" + number + ": 1"). Expected outcome:
    ///     "&lt;number&gt; -> Skill improved KcTestSkill: 1 | name: KcTestSkill" (the level-up line, then the
    ///     skills-screen name).
    /// </summary>
    [TestHook("kc.skillLevelupText")]
    private static string SkillLevelupText()
    {
        Skills.SkillType type =
            KySkills.Add("GunPowdered.Muskets", "KcTestSkill", "A test skill of the KydlCore lab.", null);
        string text = Localization.instance.Localize("$msg_skillup $skill_" + type.ToString().ToLower() + ": 1");
        // the skills screen and the status effects look the name up like this
        string name = Localization.instance.Localize("$skill_" + type.ToString().ToLower());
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
}
