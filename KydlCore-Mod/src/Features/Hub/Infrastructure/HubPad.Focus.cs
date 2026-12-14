// HubPad.Focus.cs - the hub pad  focus

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Domain;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Infrastructure;

internal static partial class HubPad
{
    private const string LogHubPadRevalidate = "HubPad.Revalidate";
    private const string LogHubPadRevalidate2 = "HubPad.Revalidate()";
    private const string LogHubPadRevalidate213 = "HubPad.Revalidate:213";
    private const string LogHubPadRevalidateReturnsLine213 = "HubPad.Revalidate: returns (line 213)";
    private const string LogHubPadRevalidate215 = "HubPad.Revalidate:215";
    private const string LogHubPadRevalidateReturnsLine215 = "HubPad.Revalidate: returns (line 215)";
    private const string LogHubPadRevalidate216 = "HubPad.Revalidate:216";
    private const string LogHubPadRevalidateReturnsLine216 = "HubPad.Revalidate: returns (line 216)";
    private const string LogHubPadForget246 = "HubPad.Forget:246";
    private const string LogHubPadForgetReturnsLine246 = "HubPad.Forget: returns (line 246)";
    private const string LogHubPadNoKydlCoreWindowOpen = "HubPad: no KydlCore window open - gamepad focus cleared";

    // the focus must be a control on screen in the front window; else the one nearest to where it was (a rebuilt page),
    // else the first
    private static void Revalidate()
    {
        if (CoreLog.On)
        {
            ModLog.Every(LogHubPadRevalidate, CoreLog.Brief, LogHubPadRevalidate2);
        }

        VisualElement scope = Scope();
        if (scope == null)
        {
            Forget();
            {
                if (CoreLog.On)
                {
                    ModLog.Every(LogHubPadRevalidate213, CoreLog.Brief, LogHubPadRevalidateReturnsLine213);
                }

                return;
            }
        }

        List<VisualElement> targets = UiPad.Targets(scope);
        if (_focus != null && targets.Contains(_focus))
        {
            _lastBox = _focus.worldBound;
            {
                if (CoreLog.On)
                {
                    ModLog.Every(LogHubPadRevalidate215, CoreLog.Brief, LogHubPadRevalidateReturnsLine215);
                }

                return;
            }
        }

        if (targets.Count == 0)
        {
            _focus = null;
            {
                if (CoreLog.On)
                {
                    ModLog.Every(LogHubPadRevalidate216, CoreLog.Brief, LogHubPadRevalidateReturnsLine216);
                }

                return;
            }
        }

        var boxes = new List<PadBox>(targets.Count);
        foreach (VisualElement t in targets)
        {
            Rect r = t.worldBound;
            boxes.Add(new PadBox(r.x, r.y, r.width, r.height));
        }

        int pick = _lastBox.width > 0f ? Nearest(boxes, _lastBox) : PadRules.First(boxes);
        SetFocus(targets[pick], _lastBox.width > 0f ? "nearest to the last place" : "first control");
    }

    private static int Nearest(List<PadBox> boxes, Rect at)
    {
        if (CoreLog.On)
        {
            ModLog.Every("HubPad.Nearest", CoreLog.Brief, $"HubPad.Nearest(boxes={boxes}, at={at})");
        }

        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < boxes.Count; i++)
        {
            float dx = boxes[i].CenterX - at.center.x, dy = boxes[i].CenterY - at.center.y, d = dx * dx + dy * dy;
            if (d < bestD)
            {
                bestD = d;
                best = i;
            }
        }

        {
            int nearestResult = best;
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.Nearest:233", CoreLog.Brief, $"HubPad.Nearest: returns {nearestResult} (line 233)");
            }

            return nearestResult;
        }
    }

    private static void SetFocus(VisualElement target, string why)
    {
        if (target == _focus)
        {
            if (CoreLog.On)
            {
                ModLog.Every("HubPad.SetFocus:238", CoreLog.Brief,
                    $"HubPad.SetFocus: returns (line 238) - inputs (target={target}, why={why})");
            }

            return;
        }

        _focus = target;
        if (target != null)
        {
            UiPad.Reveal(target);
            _lastBox = target.worldBound;
        }

        ModLog.Verbose($"HubPad: focus -> {UiPad.Describe(target)} ({why})");
    }

    private static void Forget()
    {
        if (_focus == null && _lastBox.width <= 0f)
        {
            if (CoreLog.On)
            {
                ModLog.Every(LogHubPadForget246, CoreLog.Brief, LogHubPadForgetReturnsLine246);
            }

            return;
        }

        _focus = null;
        _lastBox = default;
        for (int i = 0; i < 4; i++)
        {
            Held[i] = 0f;
        }

        UiPad.Ring(null);
        ModLog.Verbose(LogHubPadNoKydlCoreWindowOpen);
    }
}
