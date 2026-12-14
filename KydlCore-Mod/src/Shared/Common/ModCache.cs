// ModCache.cs - Files a mod writes for itself that are not config (dumps, generated data, caches) go to BepInEx/cache/&lt;mod 

using System.IO;
using BepInEx;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     Files a mod writes for itself that are not config (dumps, generated data, caches) go to BepInEx/cache/&lt;mod
///     name
///     &gt;/ (user, 2026-10-27;
///     PROJECT_RULES 18). Never into BepInEx/config (that folder is for .cfg files the player edits) or next to the
///     DLL.
/// </summary>
public static class ModCache
{
    private const string LogModCacheFile41 = "ModCache.File:41";
    private const string LogModCacheFileReturns = "ModCache.File returns";

    /// Expected outcome: the full path of BepInEx/cache/&lt;modName&gt;/; the folder exists after the call.
    public static string Dir(string modName)
    {
        if (CoreLog.Due("ModCache.Dir", CoreLog.Brief))
        {
            ModLog.Every("ModCache.Dir", CoreLog.Brief, $"ModCache.Dir(modName={CoreLog.Shown(modName)})");
        }

        string dir = Path.Combine(Paths.CachePath, modName);
        Directory.CreateDirectory(dir);
        {
            string dirResult = dir;
            if (CoreLog.Due("ModCache.Dir:19", CoreLog.Brief))
            {
                ModLog.Every("ModCache.Dir:19", CoreLog.Brief, $"ModCache.Dir: returns {CoreLog.Shown(dirResult)} (line 19)");
            }

            return dirResult;
        }
    }

    /// Expected outcome: the full path of BepInEx/cache/&lt;modName&gt;/&lt;fileName&gt; (folder created, file not
    /// touched).
    public static string File(string modName, string fileName)
    {
        ModLog.Every(LogModCacheFile41, CoreLog.Brief, LogModCacheFileReturns);
        return Path.Combine(Dir(modName), fileName);
    }
}
