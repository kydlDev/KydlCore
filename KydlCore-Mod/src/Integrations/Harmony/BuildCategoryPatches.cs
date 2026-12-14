// BuildCategoryPatches.cs - The game patches behind KyBuildCategory (custom Hammer categories, D-106)

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Integrations.Valheim;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     The game patches behind KyBuildCategory (custom Hammer categories, D-106). Always applied (D-181): they only add
///     what the game does not list yet, so they work next to any other mod that patches the same methods for its own
///     categories. Written against Valheim 1.0.21; the targets are in PatchTargetsTests (run game-api-diff after every
///     game update).
/// </summary>
internal static class BuildCategoryPatchInfo
{
    private const string LogBuildCategoryPatchesHm72 = "BuildCategoryPatches.Hm:72";
    private const string LogBuildCategoryPatchesHmReturns = "BuildCategoryPatches.Hm returns";

    /// <summary>
    ///     Applied by hand from Plugin.Awake (not [HarmonyPatch]): some targets are found at run time
    ///     (HudCategoryRefresh.Targets) and the Hud refresh runs after every other mod's patch on the same method
    ///     (Priority.Last), so it only adds tabs that are still missing. Expected outcome: the number of methods
    ///     patched.
    /// </summary>
    internal static int Install(HarmonyLib.Harmony harmony)
    {
        int done = 0;
        done += Patch(harmony, AccessTools.Method(typeof(Enum), nameof(Enum.GetValues)),
            typeof(EnumGetValuesCategories), post: true);
        done += Patch(harmony, AccessTools.Method(typeof(Enum), nameof(Enum.GetNames)), typeof(EnumGetNamesCategories),
            post: true);
        done += Patch(harmony, AccessTools.Method(typeof(PieceTable), nameof(PieceTable.UpdateAvailable)),
            typeof(PieceTableUpdateAvailableCategories), true, true, true);
        done += Patch(harmony,
            AccessTools.Method(typeof(ByUsagePieceList), nameof(ByUsagePieceList.UpdateAvailableTags)),
            typeof(ByUsageUpdateTags), post: true);
        done += Patch(harmony, AccessTools.Method(typeof(ByUsagePieceList), nameof(ByUsagePieceList.GetTagDisplayName)),
            typeof(ByUsageTagName), true);
        done += Patch(harmony,
            AccessTools.Method(typeof(ByUsagePieceList), nameof(ByUsagePieceList.GetAvailablePiecesWithTag)),
            typeof(ByUsagePiecesWithTag), post: true, trans: true);
        done += Patch(harmony, AccessTools.Method(typeof(ByUsagePieceList), "GetTagById"), typeof(ByUsageGetTagById),
            true);
        foreach (MethodBase m in HudCategoryRefresh.Targets())
        {
            done += Patch(harmony, m, typeof(HudCategoryRefresh), post: true);
        }

        ModLog.Verbose(
            $"BuildCategoryPatches: {done} game method(s) patched by KydlCore (cooperating with any other category " +
            $"mod, D-181)");
        return done;
    }

    private static int Patch(HarmonyLib.Harmony harmony, MethodBase target, Type patches, bool pre = false,
        bool post = false, bool trans = false)
    {
        if (target == null)
        {
            ModLog.Warn(
                $"BuildCategoryPatches: a target of {patches.Name} is missing (game update?) - the KY-Items tab may " +
                $"not show");
            return 0;
        }

        // Priority.Last (D-181): after any other mod's patch on the same method, so the list / tab code sees what the
        // others already added
        HarmonyMethod Hm(string name)
        {
            ModLog.Every(LogBuildCategoryPatchesHm72, CoreLog.Brief, LogBuildCategoryPatchesHmReturns);
            return new HarmonyMethod(AccessTools.Method(patches, name)) { priority = Priority.Last };
        }

        harmony.Patch(target, pre ? Hm("Prefix") : null, post ? Hm("Postfix") : null, trans ? Hm("Transpiler") : null);
        if (CoreLog.On)
        {
            ModLog.Verbose($"BuildCategoryPatches.Patch: {target.DeclaringType?.Name}.{target.Name} <- {patches.Name}");
        }

        return 1;
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class EnumGetValuesCategories
{
    private static void Postfix(Type enumType, ref Array __result)
    {
        if (CoreLog.Due("EnumGetValuesCategories", CoreLog.Normal))
        {
            ModLog.Every("EnumGetValuesCategories", CoreLog.Normal,
                $"EnumGetValuesCategories: {enumType?.Name} ({__result?.Length} values)");
        }

        if (enumType == typeof(Piece.PieceCategory))
        {
            __result = KyBuildCategory.WithOwnValues(__result);
        }
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class EnumGetNamesCategories
{
    private static void Postfix(Type enumType, ref string[] __result)
    {
        if (CoreLog.Due("EnumGetNamesCategories", CoreLog.Normal))
        {
            ModLog.Every("EnumGetNamesCategories", CoreLog.Normal,
                $"EnumGetNamesCategories: {enumType?.Name} ({__result?.Length} names)");
        }

        if (enumType == typeof(Piece.PieceCategory))
        {
            __result = KyBuildCategory.WithOwnNames(__result);
        }
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class PieceTableUpdateAvailableCategories
{
    private static void Prefix(PieceTable __instance)
    {
        int added = KyBuildCategory.ExpandAvailable(__instance);
        if (CoreLog.Due("PieceTableUpdateAvailableCategories.Prefix", CoreLog.Normal))
        {
            ModLog.Every("PieceTableUpdateAvailableCategories.Prefix", CoreLog.Normal,
                $"PieceTableUpdateAvailableCategories: {__instance?.name} - {added} list(s) added");
        }
    }

    private static void Postfix(PieceTable __instance)
    {
        int size = KyBuildCategory.ResizeSelection(__instance);
        if (CoreLog.Due("PieceTableUpdateAvailableCategories.Postfix", CoreLog.Normal))
        {
            ModLog.Every("PieceTableUpdateAvailableCategories.Postfix", CoreLog.Normal,
                $"PieceTableUpdateAvailableCategories: {__instance?.name} - selection size {size}");
        }
    }

    /// The game sizes its category lists with the constant PieceCategory.Max: replaced by KyBuildCategory.MaxCategory()
    /// (vanilla + custom).
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        int vanillaMax = Enum.TryParse("Max", out Piece.PieceCategory max) ? (int)max : 9;
        MethodInfo ours = AccessTools.Method(typeof(KyBuildCategory), nameof(KyBuildCategory.MaxCategory));
        int replaced = 0;
        foreach (CodeInstruction ci in instructions)
        {
            if ((ci.opcode == OpCodes.Call && ci.operand is MethodInfo m && m.Name.Contains("MaxCategory")) ||
                ci.LoadsConstant(vanillaMax))
            {
                replaced++;
                yield return new CodeInstruction(OpCodes.Call, ours).MoveLabelsFrom(ci);
            }
            else
            {
                yield return ci;
            }
        }

        ModLog.Verbose(
            $"PieceTableUpdateAvailableCategories: {replaced} use(s) of the category maximum {vanillaMax} replaced");
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class ByUsageUpdateTags
{
    private static void Postfix(ByUsagePieceList __instance, PieceTable pieceTable)
    {
        int added = KyBuildCategory.AddUsageTags(__instance, pieceTable);
        if (CoreLog.Due("ByUsageUpdateTags", CoreLog.Normal))
        {
            ModLog.Every("ByUsageUpdateTags", CoreLog.Normal, $"ByUsageUpdateTags: {added} custom tag(s) for {pieceTable?.name}");
        }
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class ByUsageTagName
{
    private static bool Prefix(ByUsagePieceList __instance, int index, ref string __result)
    {
        string name = KyBuildCategory.TagName(__instance, index);
        bool runGame = name == null;
        if (!runGame)
        {
            __result = name;
        }

        if (CoreLog.Due("ByUsageTagName.Prefix", CoreLog.Normal))
        {
            ModLog.Every("ByUsageTagName.Prefix", CoreLog.Normal,
                $"ByUsageTagName: index {index} -> {name ?? "<the game's name>"}, game runs={runGame}");
        }

        return runGame;
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class ByUsagePiecesWithTag
{
    private static void Postfix(ByUsagePieceList __instance, int tagId, PieceTable pieceTable, IList<Piece> resultOut)
    {
        int added = KyBuildCategory.PiecesWithTag(__instance, tagId, pieceTable, resultOut);
        if (CoreLog.Due("ByUsagePiecesWithTag.Postfix", CoreLog.Normal))
        {
            ModLog.Every("ByUsagePiecesWithTag.Postfix", CoreLog.Normal,
                $"ByUsagePiecesWithTag: tag {tagId} - {added} custom piece(s), {resultOut?.Count} total");
        }
    }

    /// The game reads its usage-tag array with the tag id; a custom id is past its end: GetTagById is replaced by a
    /// bounds-checked copy.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo theirs = AccessTools.Method(typeof(ByUsagePieceList), "GetTagById");
        MethodInfo ours = AccessTools.Method(typeof(KyBuildCategory), nameof(KyBuildCategory.SafeGetTagById));
        int replaced = 0;
        foreach (CodeInstruction ci in instructions)
        {
            if (theirs != null && ci.Calls(theirs))
            {
                ci.opcode = OpCodes.Call;
                ci.operand = ours;
                replaced++;
            }

            yield return ci;
        }

        ModLog.Verbose($"ByUsagePiecesWithTag: {replaced} GetTagById call(s) made bounds-safe");
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class ByUsageGetTagById
{
    private static bool Prefix(ByUsagePieceList __instance, int id, ref Piece.UsageTagFlags __result)
    {
        bool runGame = !KyBuildCategory.IsCustomTagId(__instance, id);
        if (!runGame)
        {
            __result = (Piece.UsageTagFlags)(-1);
        }

        if (CoreLog.Due("ByUsageGetTagById.Prefix", CoreLog.Normal))
        {
            ModLog.Every("ByUsageGetTagById.Prefix", CoreLog.Normal, $"ByUsageGetTagById: id {id} - game runs={runGame}");
        }

        return runGame;
    }
}

[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
internal static class HudCategoryRefresh
{
    internal static IEnumerable<MethodBase> Targets()
    {
        ModLog.Verbose(
            $"HudCategoryRefresh: targets Hud.Awake, Hud.UpdateBuild, Player.SetPlaceMode (custom " +
            $"categories={KyBuildCategory.MaxCategory()})");
        yield return AccessTools.Method(typeof(Hud), "Awake");
        yield return AccessTools.Method(typeof(Hud), "UpdateBuild");
        yield return AccessTools.Method(typeof(Player), "SetPlaceMode");
    }

    private static void Postfix(MethodBase __originalMethod)
    {
        if (CoreLog.Due("HudCategoryRefresh.Postfix", CoreLog.Normal))
        {
            ModLog.Every("HudCategoryRefresh.Postfix", CoreLog.Normal,
                $"HudCategoryRefresh: after {__originalMethod.DeclaringType?.Name}.{__originalMethod.Name}");
        }

        if (__originalMethod.Name == "UpdateBuild")
        {
            KyBuildCategory.RefreshIfNeeded();
        }
        else
        {
            KyBuildCategory.Refresh();
        }
    }
}
