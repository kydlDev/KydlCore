// KyPatches.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in 8 mods)

using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in 8 mods). Switches a mod's game patches on and off. A patch that
///     fails (the game changed) writes one error that says what the player will miss, and the rest of the mod goes on.
/// </summary>
public static class KyPatches
{
    /// <summary>Same as the full overload, without saying what is missing when it fails.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ApplyAll(HarmonyLib.Harmony harmony)
    {
        Assembly mod = Assembly.GetCallingAssembly();
        ModLog.Verbose(ModContexts.For(mod), "KyPatches.ApplyAll: overload without consequence");
        return ApplyAll(harmony, mod, "");
    }

    /// <summary>
    ///     Applies every [HarmonyPatch] class of the calling mod. Expected outcome: true when no patch threw.
    /// </summary>
    /// <param name="harmony">The Harmony instance of the mod.</param>
    /// <param name="consequence">What the player misses when it fails, for the error line.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ApplyAll(HarmonyLib.Harmony harmony, string consequence)
    {
        Assembly mod = Assembly.GetCallingAssembly();
        ModLog.Verbose(ModContexts.For(mod), "KyPatches.ApplyAll: for the calling mod");
        return ApplyAll(harmony, mod, consequence);
    }

    private static bool ApplyAll(HarmonyLib.Harmony harmony, Assembly mod, string consequence)
    {
        ModContext ctx = ModContexts.For(mod);
        bool applied = false;
        try
        {
            harmony.PatchAll(mod);
            string[] names = harmony.GetPatchedMethods().Select(m => $"{m.DeclaringType?.Name}.{m.Name}").ToArray();
            applied = true;
            ModLog.Verbose(ctx, $"KyPatches.ApplyAll: {names.Length} game method(s): {string.Join(", ", names)}");
        }
        catch (HarmonyException e)
        {
            ModLog.Error(ctx, Failure("The game patches", consequence, e));
        }

        ModLog.Verbose(ctx, $"KyPatches.ApplyAll: returns {applied}");
        return applied;
    }

    /// <summary>Same as the full overload, with nothing to do when the patch fails.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Apply(HarmonyLib.Harmony harmony, Type patchClass, string consequence)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        ModLog.Verbose(ctx, "KyPatches.Apply: overload without onFailure");
        return Apply(ctx, harmony, patchClass, consequence, null);
    }

    /// <summary>
    ///     Applies one patch class. Expected outcome: true when it patched something; false (and an error in the log)
    ///     when it failed, after <paramref name="onFailure" /> ran.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Apply(HarmonyLib.Harmony harmony, Type patchClass, string consequence, Action onFailure)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        ModLog.Verbose(ctx, $"KyPatches.Apply: {patchClass.Name}");
        return Apply(ctx, harmony, patchClass, consequence, onFailure);
    }

    private static bool Apply(ModContext ctx, HarmonyLib.Harmony harmony, Type patchClass, string consequence,
        Action onFailure)
    {
        int patched = 0;
        try
        {
            patched = harmony.CreateClassProcessor(patchClass).Patch()?.Count ?? 0;
        }
        catch (HarmonyException e)
        {
            ModLog.Error(ctx, Failure($"Patch {patchClass.Name}", consequence, e));
        }
        catch (Exception e)
        {
            /* last resort: one patch must not stop the others */
            ModLog.Error(ctx, Failure($"Patch {patchClass.Name}", consequence, e));
        }

        if (patched == 0)
        {
            RunSafely(ctx, patchClass, onFailure);
        }

        ModLog.Verbose(ctx, $"KyPatches.Apply: {patchClass.Name} patched {patched} method(s)");
        return patched > 0;
    }

    private static void RunSafely(ModContext ctx, Type patchClass, Action onFailure)
    {
        try
        {
            onFailure?.Invoke();
            ModLog.Verbose(ctx, $"KyPatches.RunSafely: {patchClass.Name} had a way to react={onFailure != null}");
        }
        catch (Exception e)
        {
            /* last resort: reacting to one failure must not be a second one */
            ModLog.Warn(ctx, $"Patch {patchClass.Name}: reacting to the failure failed - {e.GetType().FullName}: " +
                             e.Message);
        }
    }

    /// <summary>
    ///     Takes every patch of this Harmony instance back. Expected outcome: true when that worked.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Remove(HarmonyLib.Harmony harmony)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool removed = false;
        try
        {
            harmony?.UnpatchSelf();
            removed = true;
        }
        catch (HarmonyException e)
        {
            ModLog.Warn(ctx, Failure("Taking the game patches back", "", e));
        }

        ModLog.Verbose(ctx, $"KyPatches.Remove: returns {removed}");
        return removed;
    }

    private static string Failure(string what, string consequence, Exception e)
    {
        string missing = string.IsNullOrEmpty(consequence) ? "" : $" - {consequence}";
        string failure = $"{what} failed{missing}. {e.GetType().FullName}: {e.Message}";
        ModLog.Verbose($"KyPatches.Failure: {failure}");
        return failure;
    }
}
