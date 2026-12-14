// HubPad.cs - D-176 (user 2026-11-28: "the F6 key to be configured into a gamepad combo 

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Configuration;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     D-176 (user 2026-11-28: "the F6 key to be configured into a gamepad combo ... plus all the other stuff from the
///     panels to be usable through the
///     gamepad"): the GAME side of the hub's gamepad support. The [General] Hub Gamepad Combo opens / closes the hub;
///     while a KydlCore window is in front the D-pad / left stick move a gold focus ring over its controls
///     (<see cref="UiPad" /> marks them), A picks, left / right change sliders, B closes the open list or the front
///     window, LB / RB switch tabs, LT / RT switch mods, the right stick scrolls. The decisions (next control, next
///     tab, combo text, held repeat) are <see cref="PadRules" /> (unit tested); test hooks feed the same
///     <see cref="Command" />. Controller support has not been tested with a real controller.
/// </summary>
internal static partial class HubPad
{
    private const string LogHubPadShoulders = "HubPad.Shoulders";
    private const string LogHubPadShoulders2 = "HubPad.Shoulders()";
    private const string LogHubPadScope = "HubPad.Scope";
    private const string LogHubPadScope2 = "HubPad.Scope()";
    private const string LogHubPadFocusText354 = "HubPad.FocusText:354";
    private const string LogHubPadFocusTextReturns = "HubPad.FocusText returns";
    private const string LogHubPadBClosedTheOpen = "HubPad: B closed the open list";
    private const string LogHubPadBack383 = "HubPad.Back:383";
    private const string LogHubPadBackReturns = "HubPad.Back returns";
    private const string LogHubPadTabSwitchTheHub = "HubPad: tab switch - the hub is not in front";
    private const string LogHubPadModSwitchTheHub = "HubPad: mod switch - the hub is not in front";

    private const float
        RepeatDelay = 0.35f, RepeatInterval = 0.12f; // a held direction moves again after 0.35 s, then every 0.12 s

    private const float ScrollSpeed = 900f; // px per second at full right stick
    private const string DropdownName = "kydl-dropdown";

    private static readonly string[][] DirButtons =
    {
        new[] { "JoyDPadUp", "JoyLStickUp" }, new[] { "JoyDPadDown", "JoyLStickDown" },
        new[] { "JoyDPadLeft", "JoyLStickLeft" }, new[] { "JoyDPadRight", "JoyLStickRight" }
    };

    private static readonly float[] Held = new float[4];
    private static VisualElement _focus;
    private static Rect _lastBox; // where the focus was: after a page rebuild the nearest control there gets it

    private static bool
        // LT and LB were held together since both were last released: their releases do not switch tabs / mods
        _comboTouched;

    private static string _comboText;
    private static string[] _comboHeld = new string[0];
    private static string _comboPress;

    /// <summary>
    ///     Every frame (Plugin.Update, after the hub key): the combo, then the navigation of the front window. Returns
    ///     whether the gamepad drove the UI this frame.
    /// </summary>
    internal static bool Tick()
    {
        bool combo = CheckCombo();
        if (!KyWindows.Stack.AnyOpen || KeyCapture.Blocks)
        {
            Forget();
            {
                bool tick = combo;
                if (CoreLog.On)
                {
                    ModLog.Every("HubPad.Tick:41", CoreLog.Brief, $"HubPad.Tick: returns {tick} (line 41)");
                }

                return tick;
            }
        }

        float dt = Time.unscaledDeltaTime;
        bool used = Repeats(dt);
        if (ZInput.GetButtonDown("JoyButtonA"))
        {
            Command("a");
            used = true;
        }

        if (ZInput.GetButtonDown("JoyButtonB"))
        {
            Command("b");
            used = true;
        }

        used |= Shoulders();
        float stick = ZInput.GetJoyRightStickY();
        if (Math.Abs(stick) > 0.25f)
        {
            UiPad.Scroll(Scope(), _focus, -stick * ScrollSpeed * dt);
            used = true;
        } // stick up (positive) scrolls up

        bool pad = ZInput.IsGamepadActive();
        if (pad)
        {
            Revalidate();
        }

        UiPad.Ring(pad ? _focus : null);
        if (used && CoreLog.Due("HubPad.Tick", CoreLog.Brief))
        {
            ModLog.Every("HubPad.Tick", CoreLog.Brief, $"HubPad.Tick: gamepad used, focus {UiPad.Describe(_focus)}");
        }

        return used;
    }

    // the four directions: a held button repeats after a delay
    private static bool Repeats(float dt)
    {
        bool used = false;
        for (int i = 0; i < 4; i++)
        {
            float before = Held[i];
            Held[i] = Pressed(DirButtons[i]) ? before + Math.Max(dt, 0.0001f) : 0f;
            if (PadRules.RepeatFires(before, Held[i], RepeatDelay, RepeatInterval))
            {
                Command(((PadDir)i).ToString().ToLowerInvariant());
                used = true;
            }
        }

        if (CoreLog.Due("HubPad.Repeats", CoreLog.Brief))
        {
            ModLog.Every("HubPad.Repeats", CoreLog.Brief, $"HubPad.Repeats: returns {used}");
        }

        return used;
    }

    private static bool Pressed(string[] buttons)
    {
        if (CoreLog.On)
        {
            ModLog.Every("HubPad.Pressed", CoreLog.Brief, $"HubPad.Pressed(buttons={buttons})");
        }

        bool any = false;
        foreach (string b in buttons)
        {
            any |= ZInput.GetButton(b);
        }

        {
            bool pressed = any;
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.Pressed:67", CoreLog.Brief, $"HubPad.Pressed: returns {pressed} (line 67)");
            }

            return pressed;
        }
    }

    // LB / RB = tabs, LT / RT = mods, on RELEASE and only when LT + LB were not held together (that is the open combo)
    private static bool Shoulders()
    {
        if (CoreLog.On)
        {
            ModLog.Every(LogHubPadShoulders, CoreLog.Brief, LogHubPadShoulders2);
        }

        bool lt = ZInput.GetButton("JoyLTrigger"), lb = ZInput.GetButton("JoyLBumper");
        if (lt && lb)
        {
            _comboTouched = true;
        }

        bool used = false;
        if (!_comboTouched)
        {
            if (ZInput.GetButtonUp("JoyLBumper"))
            {
                Command("lb");
                used = true;
            } // the physical bumpers / triggers: the same in every controller layout

            if (ZInput.GetButtonUp("JoyRBumper"))
            {
                Command("rb");
                used = true;
            }

            if (ZInput.GetButtonUp("JoyLTrigger"))
            {
                Command("lt");
                used = true;
            }

            if (ZInput.GetButtonUp("JoyRTrigger"))
            {
                Command("rt");
                used = true;
            }
        }

        if (!lt && !lb)
        {
            _comboTouched = false;
        }

        {
            bool shoulders = used;
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.Shoulders:85", CoreLog.Brief, $"HubPad.Shoulders: returns {shoulders} (line 85)");
            }

            return shoulders;
        }
    }

    /// <summary>The open / close combo of [General] Hub Gamepad Combo. Returns whether it fired this frame.</summary>
    private static bool CheckCombo()
    {
        string text = ModSettings.HubPadCombo != null ? ModSettings.HubPadCombo.Value : PadRules.DefaultCombo;
        bool fired = !string.Equals(text, "None", StringComparison.OrdinalIgnoreCase) && !KeyCapture.Blocks &&
                     ComboPressed(text);
        if (!fired)
        {
            bool checkCombo = fired;
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.CheckCombo:93", CoreLog.Brief, $"HubPad.CheckCombo: returns {checkCombo} (line 93)");
            }

            return checkCombo;
        }

        _comboTouched = true;
        bool open = HubHost.Toggle("gamepad combo");
        ModLog.Info($"HubPad: gamepad combo {text} - hub {(open ? "opened" : "closed")}");
        return fired;
    }

    // the setting is read every frame (rule 17) but parsed only when it changed
    private static bool ComboPressed(string text)
    {
        if (!string.Equals(text, _comboText, StringComparison.Ordinal))
        {
            PadRules.TryParseCombo(text, out _comboHeld, out _comboPress);
            _comboText = text;
            ModLog.Verbose($"HubPad: combo '{text}' = hold {string.Join(" + ", _comboHeld)}, press {_comboPress}");
        }

        bool all = ZInput.GetButtonDown(_comboPress);
        foreach (string h in _comboHeld)
        {
            all &= ZInput.GetButton(h);
        }

        {
            bool comboPressed = all;
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.ComboPressed:115", CoreLog.Brief, $"HubPad.ComboPressed: returns {comboPressed} (line 115)");
            }

            return comboPressed;
        }
    }

    /// <summary>
    ///     Test hook kc.padCombo: the combo's action without the buttons. Returns whether the hub is open afterwards.
    /// </summary>
    internal static bool ComboForTests()
    {
        _comboTouched = true;
        bool open = HubHost.Toggle("gamepad combo (test hook)");
        ModLog.Info($"HubPad: combo (test hook) - hub {(open ? "opened" : "closed")}");
        return open;
    }

    // the open drop-down list (it lies over the window in UiKit.Root), else the front window
    private static VisualElement Scope()
    {
        if (CoreLog.On)
        {
            ModLog.Every(LogHubPadScope, CoreLog.Brief, LogHubPadScope2);
        }

        VisualElement root = UiKit.Root;
        VisualElement list = root?.Q(DropdownName);
        {
            VisualElement scopeResult = list ?? KyWindows.FrontElement();
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.Scope:133", CoreLog.Brief, $"HubPad.Scope: returns {scopeResult} (line 133)");
            }

            return scopeResult;
        }
    }

    /// <summary>
    ///     One gamepad command on the front window: up / down / left / right, a, b, lb / rb (tab), lt / rt (mod), rsup
    ///     / rsdown (scroll). Returns "&lt;cmd&gt;: focus &lt;control&gt;" (the test hooks compare it).
    /// </summary>
    internal static string Command(string cmd)
    {
        cmd = (cmd ?? "").Trim().ToLowerInvariant();
        VisualElement scope = Scope();
        if (scope == null)
        {
            ModLog.Verbose($"HubPad.Command({cmd}): no KydlCore window open");
            return $"{cmd}: no window";
        }

        Revalidate();
        switch (cmd)
        {
            case "up": Move(PadDir.Up); break;
            case "down": Move(PadDir.Down); break;
            case "left":
                if (!UiPad.CanAdjust(_focus) || !UiPad.Adjust(_focus, -1))
                {
                    Move(PadDir.Left);
                }

                break;
            case "right":
                if (!UiPad.CanAdjust(_focus) || !UiPad.Adjust(_focus, 1))
                {
                    Move(PadDir.Right);
                }

                break;
            case "a": UiPad.Submit(_focus); break;
            case "b": Back(scope); break;
            case "lb": StepTab(-1); break;
            case "rb": StepTab(1); break;
            case "lt": StepMod(-1); break;
            case "rt": StepMod(1); break;
            case "rsup": UiPad.Scroll(scope, _focus, -120f); break;
            case "rsdown": UiPad.Scroll(scope, _focus, 120f); break;
            default:
                ModLog.Warn(
                    $"HubPad.Command: unknown command '{cmd}' (up, down, left, right, a, b, lb, rb, lt, rt, rsup, " +
                    $"rsdown)");
                break;
        }

        Revalidate();
        UiPad.Ring(_focus);
        string result = $"{cmd}: focus {UiPad.Describe(_focus)}";
        ModLog.Verbose($"HubPad.Command: {result}");
        return result;
    }

    /// <summary>Test hook kc.padFocus: what the gamepad focus is on ("nothing" when no window is open).</summary>
    internal static string FocusText()
    {
        Revalidate();
        ModLog.Every(LogHubPadFocusText354, CoreLog.Brief, LogHubPadFocusTextReturns);
        return UiPad.Describe(_focus);
    }

    private static void Move(PadDir dir)
    {
        if (CoreLog.On)
        {
            ModLog.Every("HubPad.Move", CoreLog.Brief, $"HubPad.Move(dir={dir})");
        }

        List<VisualElement> targets = UiPad.Targets(Scope());
        var boxes = new List<PadBox>(targets.Count);
        foreach (VisualElement t in targets)
        {
            Rect r = t.worldBound;
            boxes.Add(new PadBox(r.x, r.y, r.width, r.height));
        }

        int next = PadRules.Next(boxes, targets.IndexOf(_focus), dir);
        SetFocus(next >= 0 ? targets[next] : null, dir.ToString());
    }

    private static void Back(VisualElement scope)
    {
        if (scope.name == DropdownName)
        {
            scope.RemoveFromHierarchy();
            ModLog.Verbose(LogHubPadBClosedTheOpen);
            _focus = null;
            ModLog.Every(LogHubPadBack383, CoreLog.Brief, LogHubPadBackReturns);
            return;
        }

        KyWindows.CloseTop("gamepad B");
        _focus = null;
    }

    private static void StepTab(int step)
    {
        string mod = KyHub.Model.SelectedMod;
        if (KyWindows.Stack.Top != KyWindowId.Hub || mod == null)
        {
            ModLog.Verbose(LogHubPadTabSwitchTheHub);
            return;
        }

        string tab = PadRules.Step(KyHub.Model.TabIds(mod), KyHub.Model.SelectedTab, step);
        bool changed = tab != null && KyHub.Model.SelectTab(tab);
        ModLog.Verbose($"HubPad: tab {(step < 0 ? "left" : "right")} -> '{tab}' (changed {changed})");
        if (changed)
        {
            _focus = null;
        }
    }

    private static void StepMod(int step)
    {
        if (KyWindows.Stack.Top != KyWindowId.Hub)
        {
            ModLog.Verbose(LogHubPadModSwitchTheHub);
            return;
        }

        string mod = PadRules.Step(KyHub.Model.ModGuids(), KyHub.Model.SelectedMod, step);
        bool changed = mod != null && KyHub.Model.SelectMod(mod);
        ModLog.Verbose($"HubPad: mod {(step < 0 ? "left" : "right")} -> '{mod}' (changed {changed})");
        if (changed)
        {
            _focus = null;
        }
    }
}
