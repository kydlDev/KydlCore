// KeyCaptureRules.cs - What a press-to-rebind capture does with one frame of key presses

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>What a press-to-rebind capture does with one frame of key presses.</summary>
internal enum CaptureStep
{
    /// <summary>Nothing usable was pressed: keep waiting.</summary>
    Waiting,

    /// <summary>Escape: leave the setting as it was.</summary>
    Cancelled,

    /// <summary>A key was chosen (and, for a shortcut, the modifiers held with it).</summary>
    Done
}

/// <summary>
///     Pure rules of the press-to-rebind button of the auto Settings page (user 2026-10-30, D-075): which key a frame
///     of presses means, which of the held Shift / Ctrl / Alt keys join a shortcut, and how a key or shortcut is
///     written on the button. Only Unity's plain KeyCode enum, no engine calls, no logging (like ConfigControlMap): the
///     page and <c>KeyCapture</c> read the keyboard and write the entry.
/// </summary>
internal static class KeyCaptureRules
{
    private const string LogKeyCaptureRulesPickMainNone = "KeyCaptureRules.PickMain:none";
    private const string LogKeyCaptureRulesPickMainReturnsNone = "KeyCaptureRules.PickMain: returns None";
    private const string LogKeyCaptureRulesAddHeldModifiers146 = "KeyCaptureRules.AddHeldModifiers:146";
    private const string LogKeyCaptureRulesAddHeldModifiersReturns = "KeyCaptureRules.AddHeldModifiers returns";
    private const string LogKeyCaptureRulesKeyName63 = "KeyCaptureRules.KeyName:63";
    private const string LogKeyCaptureRulesKeyNameReturnsNoneLine = "KeyCaptureRules.KeyName: returns \"(none)\" (line 63)";
    private const string LogKeyCaptureRulesShortcutTextReturnsNoneLine = "KeyCaptureRules.ShortcutText: returns \"(none)\" (line 72)";

    /// <summary>Shift, Control and Alt (left or right) are the modifiers of a shortcut.</summary>
    public static bool IsModifier(KeyCode key)
    {
        if (CoreLog.Due("KeyCaptureRules.IsModifier", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.IsModifier", CoreLog.Brief, $"KeyCaptureRules.IsModifier(key={CoreLog.Shown(key)})");
        }

        return key == KeyCode.LeftShift || key == KeyCode.RightShift || key == KeyCode.LeftControl ||
               key == KeyCode.RightControl ||
               key == KeyCode.LeftAlt || key == KeyCode.RightAlt;
    }

    /// <summary>
    ///     Decides one frame. `pressed` = the keys that went down in this frame, `held` = the modifier keys down right
    ///     now. Escape cancels. The left mouse button is the click on the button itself and never counts. For a
    ///     shortcut (`withModifiers`) a modifier alone is not a choice, the capture waits for the key it modifies and
    ///     takes the held modifiers with it; for a single key every key counts, a modifier too.
    /// </summary>
    public static CaptureStep Decide(IList<KeyCode> pressed, IList<KeyCode> held, bool withModifiers, out KeyCode main,
        out List<KeyCode> modifiers)
    {
        if (CoreLog.Due("KeyCaptureRules.Decide", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.Decide", CoreLog.Brief,
                $"KeyCaptureRules.Decide(pressed={CoreLog.Shown(pressed)}, held={CoreLog.Shown(held)}, " +
                $"withModifiers={CoreLog.Shown(withModifiers)})");
        }

        main = KeyCode.None;
        modifiers = new List<KeyCode>();
        if (pressed == null)
        {
            CaptureStep waitingResult = CaptureStep.Waiting;
            if (CoreLog.Due("KeyCaptureRules.Decide:44", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.Decide:44", CoreLog.Brief,
                    $"KeyCaptureRules.Decide: returns {CoreLog.Shown(waitingResult)} (line 44)");
            }

            return waitingResult;
        }

        if (pressed.Contains(KeyCode.Escape))
        {
            CaptureStep cancelled = CaptureStep.Cancelled;
            if (CoreLog.Due("KeyCaptureRules.Decide:45", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.Decide:45", CoreLog.Brief,
                    $"KeyCaptureRules.Decide: returns {CoreLog.Shown(cancelled)} (line 45)");
            }

            return cancelled;
        }

        main = PickMain(pressed, held, withModifiers, modifiers);
        {
            CaptureStep result = main != KeyCode.None ? CaptureStep.Done : CaptureStep.Waiting;
            if (CoreLog.Due("KeyCaptureRules.Decide:56", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.Decide:56", CoreLog.Brief,
                    $"KeyCaptureRules.Decide: returns {CoreLog.Shown(result)} (line 56)");
            }

            return result;
        }
    }

    // the first key that counts (Escape is decided before); the held modifiers join it. KeyCode.None = keep waiting
    private static KeyCode PickMain(IList<KeyCode> pressed, IList<KeyCode> held, bool withModifiers,
        List<KeyCode> modifiers)
    {
        if (CoreLog.Due("KeyCaptureRules.PickMain", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.PickMain", CoreLog.Brief,
                $"KeyCaptureRules.PickMain(pressed={CoreLog.Shown(pressed)}, " +
                $"withModifiers={CoreLog.Shown(withModifiers)})");
        }

        foreach (KeyCode key in pressed)
        {
            if (key == KeyCode.None || key == KeyCode.Mouse0)
            {
                continue;
            }

            if (withModifiers && IsModifier(key))
            {
                continue;
            }

            AddHeldModifiers(held, key, withModifiers, modifiers);
            if (CoreLog.Due("KeyCaptureRules.PickMain:key", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.PickMain:key", CoreLog.Brief, $"KeyCaptureRules.PickMain: returns {key}");
            }

            return key;
        }

        if (CoreLog.Due("KeyCaptureRules.PickMain:none", CoreLog.Brief))
        {
            ModLog.Every(LogKeyCaptureRulesPickMainNone, CoreLog.Brief, LogKeyCaptureRulesPickMainReturnsNone);
        }

        return KeyCode.None;
    }

    private static void AddHeldModifiers(IList<KeyCode> held, KeyCode key, bool withModifiers, List<KeyCode> modifiers)
    {
        if (CoreLog.Due("KeyCaptureRules.AddHeldModifiers", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.AddHeldModifiers", CoreLog.Brief, $"KeyCaptureRules.AddHeldModifiers(key={key})");
        }

        if (!withModifiers || held == null)
        {
            ModLog.Every(LogKeyCaptureRulesAddHeldModifiers146, CoreLog.Brief, LogKeyCaptureRulesAddHeldModifiersReturns);
            return;
        }

        foreach (KeyCode m in held)
        {
            if (m != key && IsModifier(m) && !modifiers.Contains(m))
            {
                modifiers.Add(m);
            }
        }
    }

    /// <summary>
    ///     A key as the button shows it: the digit row as 0..9, nothing as "(none)", every other key by its name.
    /// </summary>
    public static string KeyName(KeyCode key)
    {
        if (CoreLog.Due("KeyCaptureRules.KeyName", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.KeyName", CoreLog.Brief, $"KeyCaptureRules.KeyName(key={CoreLog.Shown(key)})");
        }

        if (key == KeyCode.None)
        {
            if (CoreLog.Due("KeyCaptureRules.KeyName:63", CoreLog.Brief))
            {
                ModLog.Every(LogKeyCaptureRulesKeyName63, CoreLog.Brief, LogKeyCaptureRulesKeyNameReturnsNoneLine);
            }

            return "(none)";
        }

        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
        {
            string keyName = ((int)key - (int)KeyCode.Alpha0).ToString();
            if (CoreLog.Due("KeyCaptureRules.KeyName:64", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.KeyName:64", CoreLog.Brief,
                    $"KeyCaptureRules.KeyName: returns {CoreLog.Shown(keyName)} (line 64)");
            }

            return keyName;
        }

        {
            string toString = key.ToString();
            if (CoreLog.Due("KeyCaptureRules.KeyName:65", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.KeyName:65", CoreLog.Brief,
                    $"KeyCaptureRules.KeyName: returns {CoreLog.Shown(toString)} (line 65)");
            }

            return toString;
        }
    }

    /// <summary>
    ///     A shortcut as the button shows it: the modifiers, then the key, joined with " + " ("LeftControl + K").
    /// </summary>
    public static string ShortcutText(KeyCode main, IList<KeyCode> modifiers)
    {
        if (CoreLog.Due("KeyCaptureRules.ShortcutText", CoreLog.Brief))
        {
            ModLog.Every("KeyCaptureRules.ShortcutText", CoreLog.Brief,
                $"KeyCaptureRules.ShortcutText(main={CoreLog.Shown(main)}, modifiers={CoreLog.Shown(modifiers)})");
        }

        if (main == KeyCode.None)
        {
            if (CoreLog.Due("KeyCaptureRules.ShortcutText:72", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.ShortcutText:72", CoreLog.Brief,
                    LogKeyCaptureRulesShortcutTextReturnsNoneLine);
            }

            return "(none)";
        }

        var parts = new List<string>();
        if (modifiers != null)
        {
            foreach (KeyCode m in modifiers)
            {
                parts.Add(KeyName(m));
            }
        }

        parts.Add(KeyName(main));
        {
            string shortcutText = string.Join(" + ", parts.ToArray());
            if (CoreLog.Due("KeyCaptureRules.ShortcutText:76", CoreLog.Brief))
            {
                ModLog.Every("KeyCaptureRules.ShortcutText:76", CoreLog.Brief,
                    $"KeyCaptureRules.ShortcutText: returns {CoreLog.Shown(shortcutText)} (line 76)");
            }

            return shortcutText;
        }
    }
}
