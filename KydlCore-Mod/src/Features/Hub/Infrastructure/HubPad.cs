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
    private const float Stick0_25 = 0.25f;
    private const int I4 = 4;
    private const float Dt0_0001 = 0.0001f;
    private const float _focus120 = 120f;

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

    // the gamepad commands the hub understands (HubPad.Command)
    private static readonly Dictionary<string, Action<VisualElement>> Commands = new()
    {
        ["up"] = _ => Move(PadDir.Up),
        ["down"] = _ => Move(PadDir.Down),
        ["left"] = _ => MoveOrAdjust(-1, PadDir.Left),
        ["right"] = _ => MoveOrAdjust(1, PadDir.Right),
        ["a"] = _ => UiPad.Submit(_focus),
        ["b"] = Back,
        ["lb"] = _ => StepTab(-1),
        ["rb"] = _ => StepTab(1),
        ["lt"] = _ => StepMod(-1),
        ["rt"] = _ => StepMod(1),
        ["rsup"] = scope => UiPad.Scroll(scope, _focus, -_focus120),
        ["rsdown"] = scope => UiPad.Scroll(scope, _focus, _focus120)
    };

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
                if (CoreLog.IsOn())
                {
                    ModLog.Every("HubPad.Tick:41", CoreLog.Brief, $"HubPad.Tick: returns {tick} (line 41)");
                }

                return tick;
            }
        }

        float dt = Time.unscaledDeltaTime;
        bool used = Repeats(dt);
        used |= PressedCommand("JoyButtonA", "a");
        used |= PressedCommand("JoyButtonB", "b");
        used |= Shoulders();
        float stick = ZInput.GetJoyRightStickY();
        if (Math.Abs(stick) > Stick0_25)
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
        for (int i = 0; i < I4; i++)
        {
            float before = Held[i];
            Held[i] = Pressed(DirButtons[i]) ? before + Math.Max(dt, Dt0_0001) : 0f;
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
        if (CoreLog.IsOn())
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("HubPad.Pressed:67", CoreLog.Brief, $"HubPad.Pressed: returns {pressed} (line 67)");
            }

            return pressed;
        }
    }

    // runs the command when the game button went down this frame
    private static bool PressedCommand(string button, string cmd)
    {
        bool pressed = ZInput.GetButtonDown(button);
        if (pressed)
        {
            Command(cmd);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.PressedCommand", CoreLog.Brief, $"HubPad.PressedCommand({button}): returns {pressed}");
        }

        return pressed;
    }

    // runs the command when the game button was released this frame
    private static bool ReleasedCommand(string button, string cmd)
    {
        bool released = ZInput.GetButtonUp(button);
        if (released)
        {
            Command(cmd);
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.ReleasedCommand", CoreLog.Brief,
                $"HubPad.ReleasedCommand({button}): returns {released}");
        }

        return released;
    }

    // LB / RB = tabs, LT / RT = mods, on RELEASE and only when LT + LB were not held together (that is the open combo)
    private static bool Shoulders()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.Shoulders", CoreLog.Brief, "HubPad.Shoulders()");
        }

        bool lt = ZInput.GetButton("JoyLTrigger"), lb = ZInput.GetButton("JoyLBumper");
        if (lt && lb)
        {
            _comboTouched = true;
        }

        bool used = false;
        if (!_comboTouched)
        {
            // the physical bumpers / triggers: the same in every controller layout
            used |= ReleasedCommand("JoyLBumper", "lb");
            used |= ReleasedCommand("JoyRBumper", "rb");
            used |= ReleasedCommand("JoyLTrigger", "lt");
            used |= ReleasedCommand("JoyRTrigger", "rt");
        }

        if (!lt && !lb)
        {
            _comboTouched = false;
        }

        {
            bool shoulders = used;
            if (CoreLog.IsOn())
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("HubPad.CheckCombo:93", CoreLog.Brief,
                    $"HubPad.CheckCombo: returns {checkCombo} (line 93)");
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
            if (CoreLog.IsOn())
            {
                ModLog.Every("HubPad.ComboPressed:115", CoreLog.Brief,
                    $"HubPad.ComboPressed: returns {comboPressed} (line 115)");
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
        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.Scope", CoreLog.Brief, "HubPad.Scope()");
        }

        VisualElement root = UiKit.Root;
        VisualElement list = root?.Q(DropdownName);
        {
            VisualElement scopeResult = list ?? KyWindows.FrontElement();
            if (CoreLog.IsOn())
            {
                ModLog.Every("HubPad.Scope:133", CoreLog.Brief, $"HubPad.Scope: returns {scopeResult} (line 133)");
            }

            return scopeResult;
        }
    }

    private static void MoveOrAdjust(int step, PadDir dir)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.MoveOrAdjust", CoreLog.Brief, $"HubPad.MoveOrAdjust(step={step}, dir={dir})");
        }

        if (!UiPad.CanAdjust(_focus) || !UiPad.Adjust(_focus, step))
        {
            Move(dir);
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
        if (Commands.TryGetValue(cmd, out Action<VisualElement> run))
        {
            run(scope);
        }
        else
        {
            ModLog.Warn(
                $"HubPad.Command: unknown command '{cmd}' (up, down, left, right, a, b, lb, rb, lt, rt, rsup, " +
                $"rsdown)");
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

        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.FocusText:354", CoreLog.Brief, "HubPad.FocusText returns");
        }

        return UiPad.Describe(_focus);
    }

    private static void Move(PadDir dir)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("HubPad.Move", CoreLog.Brief, $"HubPad.Move(dir={dir})");
        }

        IList<VisualElement> targets = UiPad.Targets(Scope());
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
            ModLog.Verbose("HubPad: B closed the open list");
            _focus = null;

            if (CoreLog.IsOn())
            {
                ModLog.Every("HubPad.Back:383", CoreLog.Brief, "HubPad.Back returns");
            }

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
            ModLog.Verbose("HubPad: tab switch - the hub is not in front");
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
            ModLog.Verbose("HubPad: mod switch - the hub is not in front");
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
