// KyConfigTextRules.cs - pure part of KyConfigText: the translation keys of a config file's texts.

using System.Text;

namespace KydlCore.Core;

/// <summary>
///     The pure part of KyConfigText (unit-tested). A translation key of a config text is built from the mod's name,
///     the section and the setting - letters and digits in lower case, every other run of characters one underscore -
///     so Valheim reads it as a <c>$word</c> and a translation file can hold it.
/// </summary>
public static class KyConfigTextRules
{
    /// <summary>The start of every key.</summary>
    public static string Prefix { get; } = "cfg_";

    /// <summary>The end of a description's key.</summary>
    public static string DescriptionSuffix { get; } = "_desc";

    /// <summary>The middle of a drop-down value's key.</summary>
    public static string ValueMark { get; } = "_v_";

    /// <summary>Between the section part and the setting part of a key.</summary>
    public static string PartSeparator { get; } = "__";

    private static bool IsLowerOrDigit(char c)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyConfigTextRules.IsLowerOrDigit", CoreLog.Brief,
                $"KyConfigTextRules.IsLowerOrDigit(c={CoreLog.Shown(c)})");
        }

        bool result = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyConfigTextRules.IsLowerOrDigit:returns", CoreLog.Brief,
                $"KyConfigTextRules.IsLowerOrDigit: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static bool IsUpper(char c)
    {
        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyConfigTextRules.IsUpper", CoreLog.Brief,
                $"KyConfigTextRules.IsUpper(c={CoreLog.Shown(c)})");
        }

        bool result = c >= 'A' && c <= 'Z';

        if (CoreLog.IsOn())
        {
            CoreLog.Every("KyConfigTextRules.IsUpper:returns", CoreLog.Brief,
                $"KyConfigTextRules.IsUpper: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     A word for a translation key. Expected outcome: "Enable Mod" gives "enable_mod" (empty for null or only
    ///     punctuation).
    /// </summary>
    public static string Slug(string text)
    {
        var sb = new StringBuilder();
        foreach (char c in text ?? "")
        {
            if (IsLowerOrDigit(c))
            {
                sb.Append(c);
            }
            else if (IsUpper(c))
            {
                sb.Append((char)(c + ('a' - 'A')));
            }
            else if (sb.Length > 0 && sb[sb.Length - 1] != '_')
            {
                sb.Append('_');
            }
            else
            {
                // no other case needs anything here
            }
        }

        string slug = sb.ToString().TrimEnd('_');
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.Slug: '{text}' -> '{slug}'");
        }

        return slug;
    }

    /// <summary>Expected outcome: the key of a section's name, e.g. cfg_mymod_general.</summary>
    public static string SectionKey(string modSlug, string section)
    {
        string key = Prefix + modSlug + "_" + Slug(section);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.SectionKey: '{modSlug}' / '{section}' -> {key}");
        }

        return key;
    }

    /// <summary>
    ///     Expected outcome: the key of a hub tab's title, e.g. cfg_tab_mymod_settings. A tab that is also a config
    ///     section (General, DebugLog) uses the section's key instead.
    /// </summary>
    public static string TabKey(string modSlug, string title)
    {
        string key = Prefix + "tab_" + modSlug + "_" + Slug(title);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.TabKey: '{modSlug}' / '{title}' -> {key}");
        }

        return key;
    }

    /// <summary>Expected outcome: the key of a setting's name, e.g. cfg_mymod_general__enable_mod.</summary>
    public static string NameKey(string modSlug, string section, string key)
    {
        string nameKey = SectionKey(modSlug, section) + PartSeparator + Slug(key);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.NameKey: '{section}' / '{key}' -> {nameKey}");
        }

        return nameKey;
    }

    /// <summary>Expected outcome: the key of a setting's description (the name key plus _desc).</summary>
    public static string DescriptionKey(string modSlug, string section, string key)
    {
        string descriptionKey = NameKey(modSlug, section, key) + DescriptionSuffix;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.DescriptionKey: '{section}' / '{key}' -> {descriptionKey}");
        }

        return descriptionKey;
    }

    /// <summary>Expected outcome: the key of one value of a drop-down (the name key plus _v_ and the value).</summary>
    public static string ValueKey(string modSlug, string section, string key, string value)
    {
        string valueKey = NameKey(modSlug, section, key) + ValueMark + Slug(value);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyConfigTextRules.ValueKey: '{section}' / '{key}' / '{value}' -> {valueKey}");
        }

        return valueKey;
    }
}
