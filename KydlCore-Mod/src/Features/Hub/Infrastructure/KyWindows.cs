// KyWindows.cs - The GAME side of the window order (PLAN T-038): the ONE of the hub and every window, the input lock that goes 

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Domain;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The GAME side of the window order (PLAN T-038): the ONE <see cref="WindowStack" /> of the hub and every
///     <see cref="KyUi" /> window, the input lock that goes with it (first window opens = lock held, last one closes =
///     released), a click that brings a window to the front, and Escape that closes only the front one. The order logic
///     itself is the pure, tested WindowStack; the ids are built by KyWindowId.
/// </summary>
internal static class KyWindows
{
    private const string LogKyWindowsEnsureWired29 = "KyWindows.EnsureWired:29";
    private const string LogKyWindowsEnsureWiredReturnsLine29 = "KyWindows.EnsureWired: returns (line 29)";
    private const string LogKyWindowsRemove65 = "KyWindows.Remove:65";
    private const string LogKyWindowsRemoveReturnsFalseLine = "KyWindows.Remove: returns false (line 65)";
    private const string LogKyWindowsFront80 = "KyWindows.Front:80";
    private const string LogKyWindowsFrontReturnsFalseLine = "KyWindows.Front: returns false (line 80)";
    private const string LogKyWindowsTick = "KyWindows.Tick";
    private const string LogKyWindowsTick2 = "KyWindows.Tick()";
    private const string LogKyWindowsTick89 = "KyWindows.Tick:89";
    private const string LogKyWindowsTickReturnsFalseLine = "KyWindows.Tick: returns false (line 89)";
    private const string LogKyWindowsTick90 = "KyWindows.Tick:90";
    private const string LogKyWindowsTickReturnsFalseLine2 = "KyWindows.Tick: returns false (line 90)";

    private const string LockName = "KydlCore.Windows";

    internal static readonly WindowStack Stack = new();
    private static readonly Dictionary<string, KyWindow> Windows = new();
    private static bool _wired;

    /// <summary>
    ///     The first window opening takes the one input lock, the last one closing gives it back. Called before any
    ///     window opens.
    /// </summary>
    internal static void EnsureWired()
    {
        if (_wired)
        {
            if (CoreLog.Due("KyWindows.EnsureWired:29", CoreLog.Brief))
            {
                ModLog.Every(LogKyWindowsEnsureWired29, CoreLog.Brief, LogKyWindowsEnsureWiredReturnsLine29);
            }

            return;
        }

        _wired = true;
        Stack.AnyOpenChanged += open =>
        {
            if (open)
            {
                UiInputLock.Hold(LockName);
            }
            else
            {
                UiInputLock.Release(LockName);
            }

            ModLog.Verbose($"KyWindows: any window open {open}, input lock {(open ? "held" : "released")}");
        };
    }

    internal static KyWindow Add(string modGuid, string id, VisualElement window, Action onClosed)
    {
        string full = KyWindowId.Make(modGuid, id);
        if (full == null || window == null)
        {
            ModLog.Warn(
                $"KyUi.Open: refused (guid '{modGuid}', id '{id}', window {(window == null ? "null" : "given")})");
            return null;
        }

        VisualElement root = UiKit.Root;
        if (root == null)
        {
            ModLog.Warn($"KyUi.Open: the UI is not available yet, '{full}' not opened");
            return null;
        }

        EnsureWired();
        if (Windows.ContainsKey(full))
        {
            Remove(full, "replaced by a new window with the same id");
        }

        var w = new KyWindow(modGuid.Trim(), id.Trim(), full, window, onClosed);
        window.RegisterCallback<PointerDownEvent>(e => Front(full), TrickleDown.TrickleDown);
        root.Add(window);
        Windows[full] = w;
        Stack.Open(full);
        ModLog.Verbose($"KyWindows: opened '{full}' ({Stack.Count} window(s) open)");
        return w;
    }

    /// <summary>
    ///     Closes a mod window: element off the root, out of the stack (the lock goes with the last one), then the
    ///     mod's `onClosed`.
    /// </summary>
    internal static bool Remove(string full, string why)
    {
        KyWindow w;
        if (full == null || !Windows.TryGetValue(full, out w))
        {
            if (CoreLog.Due("KyWindows.Remove:65", CoreLog.Brief))
            {
                ModLog.Every(LogKyWindowsRemove65, CoreLog.Brief, LogKyWindowsRemoveReturnsFalseLine);
            }

            return false;
        }

        Windows.Remove(full);
        try
        {
            w.Element.RemoveFromHierarchy();
        }
        catch (Exception e)
        {
            ModLog.Warn(
                $"KyWindows: removing '{full}' from the UI failed ({e.GetType().FullName}): {e.Message} - the window " +
                $"is dropped from the stack anyway");
        }

        Stack.Close(full);
        ModLog.Verbose($"KyWindows: closed '{full}' ({why}), {Stack.Count} window(s) left");
        try
        {
            if (w.OnClosed != null)
            {
                w.OnClosed();
            }
        }
        catch (Exception e)
        {
            ModLog.Error($"KyWindows: onClosed of '{full}' failed: {e}");
        }

        return !Windows.ContainsKey(full);
    }

    /// <summary>
    ///     A click on a window (or KyWindow.BringToFront): in front of the others, in the stack and on screen.
    /// </summary>
    internal static bool Front(string full)
    {
        KyWindow w;
        if (full == null || !Windows.TryGetValue(full, out w))
        {
            if (CoreLog.Due("KyWindows.Front:80", CoreLog.Brief))
            {
                ModLog.Every(LogKyWindowsFront80, CoreLog.Brief, LogKyWindowsFrontReturnsFalseLine);
            }

            return false;
        }

        if (Stack.Top != full)
        {
            Stack.BringToFront(full);
            w.Element.BringToFront();
            ModLog.Verbose($"KyWindows: '{full}' brought to the front");
        }

        return Stack.Top == full;
    }

    /// <summary>
    ///     Every frame (Plugin.Update): Escape closes ONLY the front window (the hub or a mod's). Returns whether a
    ///     window was closed.
    /// </summary>
    internal static bool Tick()
    {
        if (CoreLog.Due("KyWindows.Tick", CoreLog.Brief))
        {
            ModLog.Every(LogKyWindowsTick, CoreLog.Brief, LogKyWindowsTick2);
        }

        if (KeyCapture.Blocks)
        {
            if (CoreLog.Due("KyWindows.Tick:89", CoreLog.Brief))
            {
                ModLog.Every(LogKyWindowsTick89, CoreLog.Brief, LogKyWindowsTickReturnsFalseLine);
            }

            return false;
        } // Escape that cancels a key capture does not also close the window

        if (!Stack.AnyOpen || !ZInput.GetKeyDown(KeyCode.Escape))
        {
            if (CoreLog.Due("KyWindows.Tick:90", CoreLog.Brief))
            {
                ModLog.Every(LogKyWindowsTick90, CoreLog.Brief, LogKyWindowsTickReturnsFalseLine2);
            }

            return false;
        }

        bool closed = CloseTop("Escape");
        if (CoreLog.Due("KyWindows.Tick:91", CoreLog.Brief))
        {
            ModLog.Every("KyWindows.Tick:91", CoreLog.Brief, $"KyWindows.Tick: returns {closed} (line 91)");
        }

        return closed;
    }

    /// <summary>
    ///     Closes ONLY the front window (Escape, or B on a gamepad, D-176). Returns whether one was closed.
    /// </summary>
    internal static bool CloseTop(string why)
    {
        string top = Stack.Top;
        if (top == null)
        {
            ModLog.Verbose($"KyWindows.CloseTop({why}): no window open");
            return top != null;
        }

        if (top == KyWindowId.Hub)
        {
            HubHost.Close(why);
        }
        else
        {
            Remove(top, why);
        }

        bool closed = Stack.Top != top;
        ModLog.Verbose($"KyWindows.CloseTop({why}): '{top}' closed {closed}, {Stack.Count} window(s) left");
        return closed;
    }

    /// <summary>
    ///     D-176: the element of the front window (the hub or a mod's KyUi window); null when none is open.
    /// </summary>
    internal static VisualElement FrontElement()
    {
        string top = Stack.Top;
        KyWindow w = null;
        bool known = top != null && top != KyWindowId.Hub && Windows.TryGetValue(top, out w);
        VisualElement own = known ? w.Element : null;
        VisualElement front = top == KyWindowId.Hub ? HubHost.ViewRoot : own;
        if (CoreLog.Due("KyWindows.FrontElement", CoreLog.Normal))
        {
            ModLog.Every("KyWindows.FrontElement", CoreLog.Normal,
                $"KyWindows.FrontElement: top '{top ?? "<none>"}' -> {(front != null ? front.name : "<none>")}");
        }

        return front;
    }

    /// <summary>
    ///     Plugin shutdown: close every mod window (their `onClosed` run) so no chest stays locked and no input stays
    ///     blocked.
    /// </summary>
    internal static int CloseAll(string why)
    {
        if (CoreLog.Due("KyWindows.CloseAll", CoreLog.Brief))
        {
            ModLog.Every("KyWindows.CloseAll", CoreLog.Brief, $"KyWindows.CloseAll(why={CoreLog.Shown(why)})");
        }

        var ids = new List<string>(Windows.Keys);
        foreach (string id in ids)
        {
            Remove(id, why);
        }

        {
            int count = ids.Count;
            if (CoreLog.Due("KyWindows.CloseAll:103", CoreLog.Brief))
            {
                ModLog.Every("KyWindows.CloseAll:103", CoreLog.Brief,
                    $"KyWindows.CloseAll: returns {CoreLog.Shown(count)} (line 103)");
            }

            return count;
        }
    }
}
