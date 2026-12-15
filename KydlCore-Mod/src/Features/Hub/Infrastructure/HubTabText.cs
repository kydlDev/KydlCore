// HubTabText.cs - the hub's tab names in the player's language

using BepInEx;
using BepInEx.Bootstrap;
using KydlCore.Common;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The title of a hub row-2 tab in the player's language (the model keeps the English title: it orders and finds
///     the tabs by it). HubFeature gives <see cref="Label" /> to every hub window.
/// </summary>
internal static class HubTabText
{
    /// <summary>
    ///     A config section's text (General, DebugLog), a title the mod registered with KyConfigText.RegisterTabs, else
    ///     the English title. Expected outcome: never null (the English title for an unknown mod).
    /// </summary>
    internal static string Label(string mod, string english)
    {
        string shown = english;
        if (Chainloader.PluginInfos.TryGetValue(mod ?? "", out PluginInfo info) && info.Instance != null)
        {
            shown = KyConfigText.TabTitle(ModContexts.For(info.Instance.GetType().Assembly), english);
        }

        ModLog.Verbose($"HubTabText.Label: returns '{shown}' for '{english}' of {mod}");
        return shown;
    }
}
