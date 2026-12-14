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
    private readonly List<string> _ids = new(); // bottom ... top

    /// <summary>Number of open windows.</summary>
    internal int Count => _ids.Count;

    /// <summary>Is at least one window open (= the input lock must be held)?</summary>
    internal bool AnyOpen => _ids.Count > 0;

    /// <summary>The id of the front window, or null when nothing is open.</summary>
    internal string Top => _ids.Count == 0 ? null : _ids[_ids.Count - 1];

    /// <summary>Fires with true when the first window opens and with false when the last one closes.</summary>
    internal event EventHandler<KyValueEventArgs<bool>> AnyOpenChanged;

    /// <summary>Is a window with this id open? (null / "" are never open.)</summary>
    internal bool IsOpen(string id)
    {
        CoreLog.Every("WindowStack.IsOpen:41", CoreLog.Brief, "WindowStack.IsOpen returns");
        return Valid(id) && _ids.Contains(id);
    }

    /// <summary>The open ids from the back to the front (a copy: changing it changes nothing).</summary>
    internal string[] Ids()
    {
        CoreLog.Every("WindowStack.Ids:47", CoreLog.Brief, "WindowStack.Ids returns");
        return _ids.ToArray();
    }

    /// <summary>
    ///     Opens a window on top, or brings it to the front when it is already open. Returns true when the window is
    ///     the front window afterwards, false (and nothing changes) for an invalid id.
    /// </summary>
    internal bool Open(string id)
    {
        if (CoreLog.Due("WindowStack.Open", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.Open", CoreLog.Brief, $"WindowStack.Open(id={CoreLog.Shown(id)})");
        }

        if (!Valid(id))
        {
            if (CoreLog.Due("WindowStack.Open:49", CoreLog.Brief))
            {
                CoreLog.Every("WindowStack.Open:49", CoreLog.Brief, "WindowStack.Open: returns false (line 49)");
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
                CoreLog.Every("WindowStack.Open:54", CoreLog.Brief, "WindowStack.Open: returns true (line 54)");
            }

            return true;
        }
    }

    /// <summary>
    ///     A click on a window: brings an open window to the front. Returns false for a window that is not open.
    /// </summary>
    internal bool BringToFront(string id)
    {
        if (CoreLog.Due("WindowStack.BringToFront", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.BringToFront", CoreLog.Brief,
                $"WindowStack.BringToFront(id={CoreLog.Shown(id)})");
        }

        if (!IsOpen(id))
        {
            if (CoreLog.Due("WindowStack.BringToFront:61", CoreLog.Brief))
            {
                CoreLog.Every("WindowStack.BringToFront:61", CoreLog.Brief,
                    "WindowStack.BringToFront: returns false (line 61)");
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
                CoreLog.Every("WindowStack.BringToFront:63", CoreLog.Brief,
                    "WindowStack.BringToFront: returns true (line 63)");
            }

            return true;
        }
    }

    /// <summary>Closes one window wherever it is. Returns false for a window that is not open.</summary>
    internal bool Close(string id)
    {
        if (CoreLog.Due("WindowStack.Close", CoreLog.Brief))
        {
            CoreLog.Every("WindowStack.Close", CoreLog.Brief, $"WindowStack.Close(id={CoreLog.Shown(id)})");
        }

        if (!IsOpen(id))
        {
            if (CoreLog.Due("WindowStack.Close:70", CoreLog.Brief))
            {
                CoreLog.Every("WindowStack.Close:70", CoreLog.Brief, "WindowStack.Close: returns false (line 70)");
            }

            return false;
        }

        bool wasOpen = AnyOpen;
        _ids.Remove(id);
        Notify(wasOpen);
        {
            if (CoreLog.Due("WindowStack.Close:74", CoreLog.Brief))
            {
                CoreLog.Every("WindowStack.Close:74", CoreLog.Brief, "WindowStack.Close: returns true (line 74)");
            }

            return true;
        }
    }

    /// <summary>
    ///     Escape: closes only the front window and returns its id, or returns null when nothing is open.
    /// </summary>
    internal string CloseTop()
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose("WindowStack.CloseTop()");
        }

        if (_ids.Count == 0)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose("WindowStack.CloseTop: returns null (line 81)");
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
        CoreLog.Every("WindowStack.Valid:187", CoreLog.Brief, "WindowStack.Valid returns");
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
            AnyOpenChanged(this, new KyValueEventArgs<bool>(now));
        }
    }
}
