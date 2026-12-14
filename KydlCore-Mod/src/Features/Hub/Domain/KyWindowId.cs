// KyWindowId.cs - The id of a window in the one (DESIGN 4, PLAN T-038): a mod's own short id plus its plugin GUID, so two mods c

using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>
///     The id of a window in the one <see cref="WindowStack" /> (DESIGN 4, PLAN T-038): a mod's own short id plus its
///     plugin GUID, so two mods can both have a window called "editor". The hub is the reserved id "hub" (it has no
///     GUID, so no mod can take it). Pure text logic, no logging.
/// </summary>
internal static class KyWindowId
{
    private const string LogKyWindowIdMake16 = "KyWindowId.Make:16";
    private const string LogKyWindowIdMakeReturnsNullLine = "KyWindowId.Make: returns null (line 16)";

    internal const string Hub = "hub";

    /// "guid:id", or null when the GUID or the id is null / empty / blank (the caller refuses the window and says why).
    internal static string Make(string modGuid, string id)
    {
        if (CoreLog.Due("KyWindowId.Make", CoreLog.Brief))
        {
            CoreLog.Every("KyWindowId.Make", CoreLog.Brief,
                $"KyWindowId.Make(modGuid={CoreLog.Shown(modGuid)}, id={CoreLog.Shown(id)})");
        }

        if (string.IsNullOrWhiteSpace(modGuid) || string.IsNullOrWhiteSpace(id))
        {
            if (CoreLog.Due("KyWindowId.Make:16", CoreLog.Brief))
            {
                CoreLog.Every(LogKyWindowIdMake16, CoreLog.Brief, LogKyWindowIdMakeReturnsNullLine);
            }

            return null;
        }

        {
            string make = $"{modGuid.Trim()}:{id.Trim()}";
            if (CoreLog.Due("KyWindowId.Make:17", CoreLog.Brief))
            {
                CoreLog.Every("KyWindowId.Make:17", CoreLog.Brief,
                    $"KyWindowId.Make: returns {CoreLog.Shown(make)} (line 17)");
            }

            return make;
        }
    }
}
