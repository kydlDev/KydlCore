// ConfigManagerRefresh.cs - SHARED: makes the F1 configuration manager (BepInEx ConfigurationManager, the Valheim
// build, shudnal's) list a

using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED: makes the F1 configuration manager (BepInEx ConfigurationManager, the Valheim build, shudnal's) list a
///     setting that was bound or removed while its window is open. The manager keeps its own copy of every plugin's
///     entries and rebuilds it only when it is opened, so a setting added at runtime stays invisible until the window
///     is closed and opened again. Call <see cref="Rebuild" /> from the main thread, on a frame of your own (Update),
///     NOT from inside the manager's OnGUI. The F6 hub page already refreshes itself.
/// </summary>
public static class ConfigManagerRefresh
{
    private static readonly string[] Guids =
        { "com.bepis.bepinex.configurationmanager", "_shudnal.ConfigurationManager" };

    /// <summary>The plugin GUIDs of the managers this helper knows.</summary>
    public static string[] KnownGuids()
    {
        ModLog.Verbose($"ConfigManagerRefresh.KnownGuids: {Guids.Length} guid(s)");
        return (string[])Guids.Clone();
    }

    /// <summary>
    ///     Asks the installed configuration manager to rebuild its list. Expected outcome: true when a manager was
    ///     found and rebuilt; false when none is installed or it failed (a warning names the reason).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Rebuild()
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(ctx,
                $"ConfigManagerRefresh.Rebuild(): looking among {Guids.Length} known GUID(s), " +
                $"{Chainloader.PluginInfos.Count} plugin(s) loaded");
        }

        foreach (string guid in Guids)
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(guid, out info) || info.Instance == null)
            {
                continue;
            }

            bool ok = Invoke(ctx, guid, info.Instance);
            {
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose(ctx, $"ConfigManagerRefresh.Rebuild: returns {ok} ({guid})");
                }

                return ok;
            }
        }

        {
            if (CoreLog.IsOn())
            {
                ModLog.Verbose(ctx,
                    $"ConfigManagerRefresh.Rebuild: returns false (line 38) - no configuration manager among " +
                    $"{Chainloader.PluginInfos.Count} plugin(s)");
            }

            return false;
        }
    }

    private static bool Invoke(ModContext ctx, string guid, object manager)
    {
        MethodInfo build = AccessTools.Method(manager.GetType(), "BuildSettingList");
        if (build == null)
        {
            ModLog.Warn(ctx, $"ConfigManagerRefresh: {guid} has no BuildSettingList method, its list is not refreshed");
            return false;
        }

        try
        {
            build.Invoke(manager, null);
            {
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose(ctx, $"ConfigManagerRefresh.Invoke: returns true ({guid} list rebuilt)");
                }

                return true;
            }
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn(ctx,
                $"ConfigManagerRefresh: {guid} BuildSettingList failed ({e.InnerException?.GetType().Name}: " +
                $"{e.InnerException?.Message}), its list is not refreshed");
            return false;
        }
    }
}
