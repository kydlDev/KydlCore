// WindowStack.cs - Which Core windows are open and in which order (DESIGN 4, PLAN T-021)

using System;
using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     Which Core windows are open and in which order (DESIGN 4, PLAN T-021). Pure C#: no Unity, no game types, no
///     logging, so it is unit tested. The hub (id "hub") and every window opened through KyUi (T-032 / T-033) are
///     entries here; the Unity side only draws them in this order.
///     * Open pushes a window on top; opening one that is already open only brings it to the front (an id is in the
///     stack once).
///     * Clicking a window brings it to the front (BringToFront).
///     * Escape closes ONLY the top window (CloseTop); the ones below stay open.
///     * Close removes one window wherever it is.
///     * AnyOpenChanged fires on the two transitions "first window opened" (true) and "last window closed" (false),
///     never in between: the glue code holds / releases the one input lock with it, so the game takes no input while
///     any Core window is open. Ids are compared ordinally (case sensitive); null and "" are not valid ids. Main thread
///     only (it is UI code). An AnyOpenChanged handler runs AFTER the stack has changed; if it throws, the exception
///     goes to the caller of Open / Close / CloseTop and the stack keeps its new state.
/// </summary>
internal sealed class WindowStack
{
    private const string LogWindowStackIsOpen41 = "WindowStack.IsOpen:41";
    private const string LogWindowStackIsOpenReturns = "WindowStack.IsOpen returns";
    private const string LogWindowStackIds47 = "WindowStack.Ids:47";
    private const string LogWindowStackIdsReturns = "WindowStack.Ids returns";
    private const string LogWindowStackOpen49 = "WindowStack.Open:49";
    private const string LogWindowStackOpenReturnsFalseLine = "WindowStack.Open: returns false (line 49)";
    private const string LogWindowStackOpen54 = "WindowStack.Open:54";
    private const string LogWindowStackOpenReturnsTrueLine = "WindowStack.Open: returns true (line 54)";
    private const string LogWindowStackBringToFront61 = "WindowStack.BringToFront:61";
    private const string LogWindowStackBringToFrontReturnsFalseLine = "WindowStack.BringToFront: returns false (line 61)";
    private const string LogWindowStackBringToFront63 = "WindowStack.BringToFront:63";
    private const string LogWindowStackBringToFrontReturnsTrueLine = "WindowStack.BringToFront: returns true (line 63)";
    private const string LogWindowStackClose70 = "WindowStack.Close:70";
    private const string LogWindowStackCloseReturnsFalseLine = "WindowStack.Close: returns false (line 70)";
    private const string LogWindowStackClose74 = "WindowStack.Close:74";
    private const string LogWindowStackCloseReturnsTrueLine = "WindowStack.Close: returns true (line 74)";
    private const string LogWindowStackCloseTop = "WindowStack.CloseTop()";
    private const string LogWindowStackCloseTopReturnsNullLine = "WindowStack.CloseTop: returns null (line 81)";
    private const string LogWindowStackValid187 = "WindowStack.Valid:187";
    private const string LogWindowStackValidReturns = "WindowStack.Valid returns";

    private readonly List<string> _ids = new(); // bottom ... top

    /// <summary>Number of open windows.</summary>
    public int Count => _ids.Count;

    /// <summary>Is at least one window open (= the input lock must be held)?</summary>
    public bool AnyOpen => _ids.Count > 0;

    /// <summary>The id of the front window, or null when nothing is open.</summary>
    public string Top => _ids.Count == 0 ? null : _ids[_ids.Count - 1];

    /// <summary>Fires with true when the first window opens and with false when the last one closes.</summary>
    public event Action<bool> AnyOpenChanged;

    /// <summary>Is a window with this id open? (null / "" are never open.)</summary>
    public bool IsOpen(string id)
    {
        CoreLog.Every(LogWindowStackIsOpen41, CoreLog.Brief, LogWindowStackIsOpenReturns);
        return Valid(id) && _ids.Contains(id);
    }

    /// <summary>The open ids from the back to the front (a copy: changing it changes nothing).</summary>
    public string[] Ids()
    {
        CoreLog.Every(LogWindowStackIds47, CoreLog.Brief, LogWindowStackIdsReturns);
        return _ids.ToArray();
    }

    /// <summary>
    ///     Opens a window on top, or brings it to the front when it is already open. Returns true when the window is
    ///     the front window afterwards, false (and nothing changes) for an invalid id.
    /// </summary>
    public bool Open(string id)
    {
        if (CoreLog.Due("WindowStack.Open", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.Open", CoreLog.Brief, $"WindowStack.Open(id={CoreLog.Shown(id)})");
        }

        if (!Valid(id))
        {
            if (CoreLog.Due("WindowStack.Open:49", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackOpen49, CoreLog.Brief, LogWindowStackOpenReturnsFalseLine);
            }

            return false;
        }

        bool wasOpen = AnyOpen;
        _ids.Remove(id);
        _ids.Add(id);
        Notify(wasOpen);
        {
            if (CoreLog.Due("WindowStack.Open:54", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackOpen54, CoreLog.Brief, LogWindowStackOpenReturnsTrueLine);
            }

            return true;
        }
    }

    /// <summary>
    ///     A click on a window: brings an open window to the front. Returns false for a window that is not open.
    /// </summary>
    public bool BringToFront(string id)
    {
        if (CoreLog.Due("WindowStack.BringToFront", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.BringToFront", CoreLog.Brief, $"WindowStack.BringToFront(id={CoreLog.Shown(id)})");
        }

        if (!IsOpen(id))
        {
            if (CoreLog.Due("WindowStack.BringToFront:61", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackBringToFront61, CoreLog.Brief, LogWindowStackBringToFrontReturnsFalseLine);
            }

            return false;
        }

        if (_ids[_ids.Count - 1] != id)
        {
            _ids.Remove(id);
            _ids.Add(id);
        }

        {
            if (CoreLog.Due("WindowStack.BringToFront:63", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackBringToFront63, CoreLog.Brief, LogWindowStackBringToFrontReturnsTrueLine);
            }

            return true;
        }
    }

    /// <summary>Closes one window wherever it is. Returns false for a window that is not open.</summary>
    public bool Close(string id)
    {
        if (CoreLog.Due("WindowStack.Close", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.Close", CoreLog.Brief, $"WindowStack.Close(id={CoreLog.Shown(id)})");
        }

        if (!IsOpen(id))
        {
            if (CoreLog.Due("WindowStack.Close:70", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackClose70, CoreLog.Brief, LogWindowStackCloseReturnsFalseLine);
            }

            return false;
        }

        bool wasOpen = AnyOpen;
        _ids.Remove(id);
        Notify(wasOpen);
        {
            if (CoreLog.Due("WindowStack.Close:74", CoreLog.Brief))
            {
                CoreLog.Every(LogWindowStackClose74, CoreLog.Brief, LogWindowStackCloseReturnsTrueLine);
            }

            return true;
        }
    }

    /// <summary>
    ///     Escape: closes only the front window and returns its id, or returns null when nothing is open.
    /// </summary>
    public string CloseTop()
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose(LogWindowStackCloseTop);
        }

        if (_ids.Count == 0)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose(LogWindowStackCloseTopReturnsNullLine);
            }

            return null;
        }

        string top = _ids[_ids.Count - 1];
        Close(top);
        {
            string closeTop = top;
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose($"WindowStack.CloseTop: returns {CoreLog.Shown(closeTop)} (line 84)");
            }

            return closeTop;
        }
    }

    private static bool Valid(string id)
    {
        CoreLog.Every(LogWindowStackValid187, CoreLog.Brief, LogWindowStackValidReturns);
        return !string.IsNullOrEmpty(id);
    }

    private void Notify(bool wasOpen)
    {
        if (CoreLog.Due("WindowStack.Notify", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.Notify", CoreLog.Brief, $"WindowStack.Notify(wasOpen={CoreLog.Shown(wasOpen)})");
        }

        bool now = AnyOpen;
        if (now != wasOpen && AnyOpenChanged != null)
        {
            AnyOpenChanged(now);
        }
    }
}
