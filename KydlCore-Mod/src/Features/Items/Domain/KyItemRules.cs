// KyItemRules.cs - The rules of a KY-Items contribution id (spec 5, MIGRATION_DECISIONS B13): " : ", lowercase, where
// is the owni

using System;
using System.Linq;
using KydlCore.Core;

namespace KydlCore.Features.Items.Domain;

/// <summary>
///     The rules of a KY-Items contribution id (spec 5, MIGRATION_DECISIONS B13): " <modid>
///         :
///         <item>
///             ", lowercase, where <modid>
///                 is the owning mod's GUID after "com.kydldev." ("com.kydldev.SteveTheTroll" -> "stevethetroll"), e.g.
///                 "stevethetroll:slippers". Pure: tested in tests/Unit.
/// </summary>
internal static class KyItemRules
{
    internal const string GuidPrefix = "com.kydldev.";

    internal const string NoId = "no id",
        NoMod = "no owning mod GUID",
        NotUserMod = "the owner is not a KydlDev mod (com.kydldev.*)",
        BadShape = "the id must look like '<modid>:<item>'",
        BadChars = "the item part may only use a-z, 0-9, '_', '-' and '.'";

    /// True for "com.kydldev.*" GUIDs with a name after the prefix (case ignored).
    internal static bool IsUserGuid(string guid)
    {
        if (CoreLog.Due("KyItemRules.IsUserGuid", CoreLog.Brief))
        {
            CoreLog.Every("KyItemRules.IsUserGuid", CoreLog.Brief,
                $"KyItemRules.IsUserGuid(guid={CoreLog.Shown(guid)})");
        }

        {
            bool isUserGuid = guid != null && guid.Length > GuidPrefix.Length &&
                              guid.StartsWith(GuidPrefix, StringComparison.OrdinalIgnoreCase);
            if (CoreLog.Due("KyItemRules.IsUserGuid:20", CoreLog.Brief))
            {
                CoreLog.Every("KyItemRules.IsUserGuid:20", CoreLog.Brief,
                    $"KyItemRules.IsUserGuid: returns {CoreLog.Shown(isUserGuid)} (line 20)");
            }

            return isUserGuid;
        }
    }

    /// The id namespace of a mod: its GUID after the prefix, lowercase ("" for a GUID that is not the user's).
    internal static string ModId(string guid)
    {
        CoreLog.Every("KyItemRules.ModId:49", CoreLog.Brief, "KyItemRules.ModId returns");
        return IsUserGuid(guid) ? guid.Substring(GuidPrefix.Length).ToLowerInvariant() : "";
    }

    /// Expected outcome: Success with the id in lowercase; Rejected (with the reason) for a missing / foreign owner, a
    /// wrong shape, another mod's namespace or characters outside a-z 0-9 _ - . in the item part.
    internal static OperationResponse<string> ValidateId(string id, string modGuid)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyItemRules.ValidateId(id={CoreLog.Shown(id)}, modGuid={CoreLog.Shown(modGuid)})");
        }

        string why = Why(id, modGuid);
        OperationResponse<string> result = why == null
            ? OperationResponse<string>.Success(id.Trim().ToLowerInvariant())
            : OperationResponse<string>.Rejected(why);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyItemRules.ValidateId: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    // the first thing wrong with the id or the owning mod; null when both are fine
    private static string Why(string id, string modGuid)
    {
        string why;
        if (string.IsNullOrEmpty(id))
        {
            why = NoId;
        }
        else if (string.IsNullOrEmpty(modGuid))
        {
            why = NoMod;
        }
        else if (!IsUserGuid(modGuid))
        {
            why = NotUserMod;
        }
        else
        {
            why = WhyIdIsBad(id.Trim().ToLowerInvariant(), modGuid);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyItemRules.Why: {CoreLog.Shown(why)}");
        }

        return why;
    }

    // the id in lower case: its shape, its namespace (the owning mod) and its characters
    private static string WhyIdIsBad(string lower, string modGuid)
    {
        int colon = lower.IndexOf(':');
        string why = null;
        if (ShapeIsBad(lower, colon))
        {
            why = BadShape;
        }
        else
        {
            string ns = lower.Substring(0, colon), item = lower.Substring(colon + 1), expected = ModId(modGuid);
            if (ns != expected)
            {
                why = $"the id namespace '{ns}' is not the owning mod '{expected}'";
            }
            else if (item.Any(ch => !GoodChar(ch)))
            {
                why = BadChars;
            }
            else
            {
                // no other case needs anything here
            }
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyItemRules.WhyIdIsBad: {CoreLog.Shown(why)}");
        }

        return why;
    }

    private static bool ShapeIsBad(string lower, int colon)
    {
        CoreLog.Every("KyItemRules.ShapeIsBad:134", CoreLog.Brief, "KyItemRules.ShapeIsBad returns");
        return colon <= 0 || colon == lower.Length - 1 || lower.IndexOf(':', colon + 1) >= 0;
    }

    private static bool GoodChar(char ch)
    {
        CoreLog.Every("KyItemRules.GoodChar:139", CoreLog.Brief, "KyItemRules.GoodChar returns");
        return IsLowerOrDigit(ch) || IsNameSeparator(ch);
    }

    private static bool IsLowerOrDigit(char ch)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyItemRules.IsLowerOrDigit", CoreLog.Brief,
                $"KyItemRules.IsLowerOrDigit(ch={CoreLog.Shown(ch)})");
        }

        bool result = (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9');

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyItemRules.IsLowerOrDigit:returns", CoreLog.Brief,
                $"KyItemRules.IsLowerOrDigit: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static bool IsNameSeparator(char ch)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyItemRules.IsNameSeparator", CoreLog.Brief,
                $"KyItemRules.IsNameSeparator(ch={CoreLog.Shown(ch)})");
        }

        bool result = ch == '_' || ch == '-' || ch == '.';

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyItemRules.IsNameSeparator:returns", CoreLog.Brief,
                $"KyItemRules.IsNameSeparator: returns {CoreLog.Shown(result)}");
        }

        return result;
    }
}
