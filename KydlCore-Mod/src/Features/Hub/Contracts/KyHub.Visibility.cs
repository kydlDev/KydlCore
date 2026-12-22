// KyHub.Visibility.cs - Who sees a settings tab of a mod in the hub (split from KyHub)

using System;
using System.Collections.Generic;
using KydlCore.Common;

namespace KydlCore.Features.Hub.Contracts;

public static partial class KyHub
{
    private static readonly Dictionary<string, Func<bool>> GroupVisibility = new();

    /// <summary>
    ///     Says who sees one settings tab (a category of a mod's config): while visible answers false the tab is left
    ///     out of the hub, for example an "Admin" category for admins only. Asked each time the hub opens; null shows
    ///     the tab again. Returns false for a blank GUID or tab name.
    /// </summary>
    public static bool SetGroupVisible(string modGuid, string group, Func<bool> visible)
    {
        bool kept = !string.IsNullOrEmpty(modGuid) && !string.IsNullOrEmpty(group);
        if (kept && visible == null)
        {
            GroupVisibility.Remove(Key(modGuid, group));
        }
        else if (kept)
        {
            GroupVisibility[Key(modGuid, group)] = visible;
        }
        else
        {
            // no GUID or tab name: nothing to keep, the caller gets false
        }

        ModLog.Verbose($"KyHub.SetGroupVisible: {modGuid} / {group}, rule {visible != null}, returns {kept}");
        return kept;
    }

    /// <summary>False only while the tab's own rule says so.</summary>
    internal static bool GroupVisible(string modGuid, string group)
    {
        bool visible;
        try
        {
            visible = !GroupVisibility.TryGetValue(Key(modGuid, group), out Func<bool> rule) || rule();
        }
        catch (Exception e)
        {
            // one mod's broken rule must not keep the hub from opening for the others; the tab stays hidden
            visible = false;
            ModLog.Warn(
                $"KyHub.GroupVisible: the rule of {modGuid} / {group} failed ({e.GetType().Name}: {e.Message})");
        }

        ModLog.Verbose($"KyHub.GroupVisible: {modGuid} / {group}, returns {visible}");
        return visible;
    }
}
