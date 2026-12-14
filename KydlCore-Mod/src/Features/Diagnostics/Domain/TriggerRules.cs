// TriggerRules.cs - Reads the log lines that start a flight recorder dump

using System;
using System.Text;
using System.Text.RegularExpressions;
using KydlCore.Core;

namespace KydlCore.Features.Diagnostics.Domain;

/// <summary>
///     Reads the log lines that start a flight recorder dump. DrakesTestLab has no event a mod can subscribe to
///     (TESTLAB-AUTHORING.md: it writes its report and its own log lines), so a test result is read from the lab's line
///     "Test &lt;Suite&gt;/&lt;test&gt;: Passed" or "Test &lt;Suite&gt;/&lt;test&gt;: Failed - &lt;why&gt;", and the
///     end of every test from "Test state reset.". Pure C#: no Unity, no game types, no logging, so it is unit tested.
/// </summary>
internal static class TriggerRules
{
    private const int Ch128 = 128;

    /// <summary>The BepInEx log source name of DrakesTestLab.</summary>
    internal const string LabSource = "DrakesTestLab";

    /// <summary>The lab's line after every test.</summary>
    internal const string LabReset = "Test state reset.";

    private static readonly Regex LabResult = new(@"^Test (?<test>\S.*?): (?<result>Passed|Failed)(?: - (?<why>.*))?$",
        RegexOptions.Singleline | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    /// <summary>
    ///     Is this the lab's "Test X: Passed / Failed" line? Gives the test name, whether it failed and the reason the
    ///     lab gave.
    /// </summary>
    internal static bool TryLabResult(string source, string text, out string test, out bool failed, out string why)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"TriggerRules.TryLabResult(source={CoreLog.Shown(source)}, text={CoreLog.Shown(text)})");
        }

        test = null;
        failed = false;
        why = null;
        if (source != LabSource || string.IsNullOrEmpty(text))
        {
            {
                bool tryLabResult = test != null;
                if (CoreLog.IsOn())
                {
                    CoreLog.Verbose($"TriggerRules.TryLabResult: returns {CoreLog.Shown(tryLabResult)} (line 34)");
                }

                return tryLabResult;
            }
        }

        Match m;
        try
        {
            m = LabResult.Match(text.Trim());
        }
        catch (RegexMatchTimeoutException e)
        {
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose($"TriggerRules.TryLabResult: the lab line timed out: {e.GetType().FullName}: {e.Message}");
            }

            {
                bool tryLabResultResult = test != null;
                if (CoreLog.IsOn())
                {
                    CoreLog.Verbose(
                        $"TriggerRules.TryLabResult: returns {CoreLog.Shown(tryLabResultResult)} (line 44)");
                }

                return tryLabResultResult;
            }
        }

        if (!m.Success)
        {
            {
                bool tryLabResultValue = test != null;
                if (CoreLog.IsOn())
                {
                    CoreLog.Verbose($"TriggerRules.TryLabResult: returns {CoreLog.Shown(tryLabResultValue)} (line 49)");
                }

                return tryLabResultValue;
            }
        }

        test = m.Groups["test"].Value;
        failed = m.Groups["result"].Value == "Failed";
        why = m.Groups["why"].Success ? m.Groups["why"].Value : "";
        {
            bool tryLabResult2 = test != null;
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose($"TriggerRules.TryLabResult: returns {CoreLog.Shown(tryLabResult2)} (line 55)");
            }

            return tryLabResult2;
        }
    }

    /// <summary>Is this the lab's line after every test ("Test state reset.")?</summary>
    internal static bool IsLabReset(string source, string text)
    {
        return source == LabSource && text != null && text.Trim() == LabReset;
    }

    private static bool AppendSlugPart(StringBuilder sb, char ch, bool dash)
    {
        bool nowDash = dash;
        if (char.IsLetterOrDigit(ch) && ch < Ch128)
        {
            sb.Append(char.ToLowerInvariant(ch));
            nowDash = false;
        }
        else if (!dash && sb.Length > 0)
        {
            sb.Append('-');
            nowDash = true;
        }
        else
        {
            // a repeated separator or a leading one adds nothing
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"TriggerRules.AppendSlugPart: '{ch}' -> dash {nowDash}");
        }

        return nowDash;
    }

    /// <summary>
    ///     A file-name part made from a reason: letters, digits and '-' only, at most <paramref name="max" />
    ///     characters, never empty.
    /// </summary>
    internal static string Slug(string reason, int max = 40)
    {
        if (CoreLog.Due("TriggerRules.Slug", CoreLog.Brief))
        {
            CoreLog.Every("TriggerRules.Slug", CoreLog.Brief,
                $"TriggerRules.Slug(reason={CoreLog.Shown(reason)}, max={CoreLog.Shown(max)})");
        }

        var sb = new StringBuilder();
        bool dash = false;
        foreach (char ch in reason ?? "")
        {
            dash = AppendSlugPart(sb, ch, dash);
            if (sb.Length >= max)
            {
                break;
            }
        }

        string slug = sb.ToString().Trim('-');
        {
            string slugResult = slug.Length == 0 ? "dump" : slug;
            if (CoreLog.Due("TriggerRules.Slug:88", CoreLog.Brief))
            {
                CoreLog.Every("TriggerRules.Slug:88", CoreLog.Brief,
                    $"TriggerRules.Slug: returns {CoreLog.Shown(slugResult)} (line 88)");
            }

            return slugResult;
        }
    }

    /// <summary>
    ///     The text cut to <paramref name="max" /> characters (with "..." when cut), first line only; never null.
    /// </summary>
    internal static string Short(string text, int max)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"TriggerRules.Short(text={CoreLog.Shown(text)}, max={CoreLog.Shown(max)})");
        }

        string first = (text ?? "").Split('\n')[0].TrimEnd('\r');
        {
            string shortResult = first.Length <= max ? first : $"{first.Substring(0, Math.Max(0, max))}...";
            if (CoreLog.IsOn())
            {
                CoreLog.Verbose($"TriggerRules.Short: returns {CoreLog.Shown(shortResult)} (line 96)");
            }

            return shortResult;
        }
    }
}
