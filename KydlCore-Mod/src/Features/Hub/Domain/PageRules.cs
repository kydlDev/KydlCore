// PageRules.cs - T-098: the game-free decision of the page host (unit-tested)

using System;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Domain;

/// <summary>T-098: the game-free decision of the page host (unit-tested).</summary>
internal static class PageRules
{
    private const string LogPageRulesNeedsRebuildReturnsTrueLine = "PageRules.NeedsRebuild: returns true (line 11)";
    private const string LogPageRulesNeedsRebuildReturnsTrueLine2 = "PageRules.NeedsRebuild: returns true (line 12)";

    /// <summary>
    ///     Whether the content on screen must be replaced: nothing shown yet, an empty State (always rebuild), or a
    ///     different State.
    /// </summary>
    internal static bool NeedsRebuild(string shown, string next)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"PageRules.NeedsRebuild(shown={CoreLog.Shown(shown)}, next={CoreLog.Shown(next)})");
        }

        if (shown == null)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose(LogPageRulesNeedsRebuildReturnsTrueLine);
            }

            return true;
        }

        if (string.IsNullOrEmpty(next))
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose(LogPageRulesNeedsRebuildReturnsTrueLine2);
            }

            return true;
        }

        {
            bool needsRebuild = !string.Equals(shown, next, StringComparison.Ordinal);
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose($"PageRules.NeedsRebuild: returns {CoreLog.Shown(needsRebuild)} (line 13)");
            }

            return needsRebuild;
        }
    }
}
