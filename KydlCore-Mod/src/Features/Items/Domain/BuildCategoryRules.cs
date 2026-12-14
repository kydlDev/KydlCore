// BuildCategoryRules.cs - D-181 (user 2026-12-01: KydlCore names no third-party library and must still never clash with another mod that

using System.Collections.Generic;
using KydlCore.Core;

namespace KydlCore.Features.Items.Domain;

/// <summary>
///     D-181 (user 2026-12-01: KydlCore names no third-party library and must still never clash with another mod that
///     adds Hammer build categories): the game-free numbers behind KyBuildCategory, unit tested. Every rule reads the
///     category numbers the game lists NOW (Enum.GetValues of PieceCategory, which every category mod extends), so
///     KydlCore and any other such mod agree without knowing each other: a new number is above all listed ones, the
///     array size covers the highest listed one, and a value or name already listed is never added twice. The game's
///     "All" marker (100 in Valheim 1.0.21) is not a real category: it is skipped by every rule.
/// </summary>
internal static class BuildCategoryRules
{
    private const string LogBuildCategoryRulesCount132 = "BuildCategoryRules.Count:132";
    private const string LogBuildCategoryRulesCountReturns = "BuildCategoryRules.Count returns";

    /// <summary>
    ///     The number for a new category: one above the highest listed number (not "All"); "All" itself is jumped over.
    /// </summary>
    internal static int NextNumber(IReadOnlyList<int> listed, int all)
    {
        int next = Highest(listed, all) + 1;
        if (next == all)
        {
            next++;
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"BuildCategoryRules.NextNumber: {Count(listed)} listed, all={all} -> {next}");
        }

        return next;
    }

    /// <summary>
    ///     How many category slots the game's per-category arrays need: the highest listed number (not "All") + 1.
    /// </summary>
    internal static int Slots(IReadOnlyList<int> listed, int all)
    {
        int slots = Highest(listed, all) + 1;
        if (CoreLog.Due("BuildCategoryRules.Slots", CoreLog.Normal))
        {
            CoreLog.Every("BuildCategoryRules.Slots", CoreLog.Normal,
                $"BuildCategoryRules.Slots: {Count(listed)} listed, all={all} -> {slots}");
        }

        return slots;
    }

    /// <summary>
    ///     The numbers of <paramref name="own" /> the list does not hold yet, in their order (adding twice changes
    ///     nothing).
    /// </summary>
    internal static List<int> MissingValues(IReadOnlyList<int> listed, IReadOnlyList<int> own)
    {
        var present = new HashSet<int>(listed ?? new int[0]);
        var missing = new List<int>();
        if (own != null)
        {
            foreach (int v in own)
            {
                if (present.Add(v))
                {
                    missing.Add(v);
                }
            }
        }

        if (CoreLog.Due("BuildCategoryRules.MissingValues", CoreLog.Normal))
        {
            CoreLog.Every("BuildCategoryRules.MissingValues", CoreLog.Normal,
                $"BuildCategoryRules.MissingValues: {Count(own)} own, {missing.Count} missing");
        }

        return missing;
    }

    /// <summary>
    ///     The names of <paramref name="own" /> the list does not hold yet (exact, case-sensitive like Enum.GetNames),
    ///     in their order.
    /// </summary>
    internal static List<string> MissingNames(IReadOnlyList<string> listed, IReadOnlyList<string> own)
    {
        var present = new HashSet<string>(listed ?? new string[0]);
        var missing = new List<string>();
        if (own != null)
        {
            foreach (string n in own)
            {
                if (n != null && present.Add(n))
                {
                    missing.Add(n);
                }
            }
        }

        if (CoreLog.Due("BuildCategoryRules.MissingNames", CoreLog.Normal))
        {
            CoreLog.Every("BuildCategoryRules.MissingNames", CoreLog.Normal,
                $"BuildCategoryRules.MissingNames: {(own == null ? 0 : own.Count)} own, {missing.Count} missing");
        }

        return missing;
    }

    /// <summary>The highest listed number that is not "All"; -1 for an empty list.</summary>
    private static int Highest(IReadOnlyList<int> listed, int all)
    {
        int highest = -1;
        if (listed != null)
        {
            foreach (int v in listed)
            {
                if (v != all && v > highest)
                {
                    highest = v;
                }
            }
        }

        if (CoreLog.Due("BuildCategoryRules.Highest", CoreLog.Normal))
        {
            CoreLog.Every("BuildCategoryRules.Highest", CoreLog.Normal,
                $"BuildCategoryRules.Highest: {Count(listed)} listed, all={all} -> {highest}");
        }

        return highest;
    }

    private static int Count(IReadOnlyList<int> list)
    {
        CoreLog.Every(LogBuildCategoryRulesCount132, CoreLog.Brief, LogBuildCategoryRulesCountReturns);
        return list == null ? 0 : list.Count;
    }
}
