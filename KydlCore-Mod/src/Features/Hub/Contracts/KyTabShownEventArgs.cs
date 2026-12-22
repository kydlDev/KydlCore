// KyTabShownEventArgs.cs - the data of KyHub.TabShown: which mod's tab was shown (KydlCore 1.3.0)

using System;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     KydlCore 1.3.0. The data of <see cref="KyHub.TabShown" />. Expected outcome: the GUID of the mod and the id of
///     the tab that was shown.
/// </summary>
public sealed class KyTabShownEventArgs : EventArgs
{
    /// <summary>Makes the data of the event. Expected outcome: ModGuid and TabId are the given values.</summary>
    public KyTabShownEventArgs(string modGuid, string tabId)
    {
        ModGuid = modGuid;
        TabId = tabId;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyTabShownEventArgs: {modGuid} / {tabId}");
        }
    }

    /// <summary>The GUID of the mod the tab belongs to.</summary>
    public string ModGuid { get; }

    /// <summary>The id of the tab.</summary>
    public string TabId { get; }
}
