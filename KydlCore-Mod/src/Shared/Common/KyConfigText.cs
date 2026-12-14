using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.Presentation.Hub.Pages;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.5, user 2026-12-14). The texts of a mod's config entries in the player's language on the
///     F6 settings page: section names, setting names, setting descriptions and the values of a drop-down. The config
///     FILE is never changed (keys and values stay English); only what the page shows is translated. A mod calls
///     <see cref="Register" /> once after its last Bind: the English texts are read from the real entries, put into
///     the mod's translation table (so they are in <c>config/&lt;Mod&gt;/translation/English.json</c> and a player
///     translates them like any other text of the mod) and the page looks them up by the keys below. A text with no
///     translation shows in English.
/// </summary>
public static class KyConfigText
{
    private const string Prefix = "cfg_";
    private const string DescriptionSuffix = "_desc";
    private const string ValueMark = "_v_";
    private const string PartSeparator = "__";

    /// <summary>
    ///     Reads the English texts of every shown entry of <paramref name="file" /> and registers them for the calling
    ///     mod. Call after the last Bind (and again after a later one: the tables merge). Expected outcome: the number
    ///     of texts registered (0 for no file).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Register(ConfigFile file)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        Dictionary<string, string> table = Table(file, ModSlug(ctx));
        if (table.Count > 0)
        {
            Loc.Register(ctx, table);
        }

        ModLog.Verbose(ctx, $"KyConfigText.Register: returns {table.Count} config text(s) for {ctx.Name}");
        return table.Count;
    }

    /// <summary>
    ///     The English table of a config file: key to English text. Hidden entries (Browsable = false) are left out.
    ///     Expected outcome: an empty table for no file.
    /// </summary>
    internal static Dictionary<string, string> Table(ConfigFile file, string modSlug)
    {
        var table = new Dictionary<string, string>();
        if (file == null)
        {
            ModLog.Verbose("KyConfigText.Table: returns 0 text(s), no config file");
            return table;
        }

        foreach (ConfigDefinition def in file.Keys)
        {
            ConfigEntryBase entry = file[def];
            if (ConfigControlMap.IsHidden(entry.Description?.Tags))
            {
                continue;
            }

            table[SectionKey(modSlug, def.Section)] = def.Section;
            table[NameKey(modSlug, def.Section, def.Key)] = def.Key;
            string description = entry.Description?.Description;
            if (!string.IsNullOrEmpty(description))
            {
                table[DescriptionKey(modSlug, def.Section, def.Key)] = description;
            }

            foreach (string value in ValuesOf(entry))
            {
                table[ValueKey(modSlug, def.Section, def.Key, value)] = value;
            }
        }

        ModLog.Verbose($"KyConfigText.Table: returns {table.Count} text(s) for {modSlug}");
        return table;
    }

    /// <summary>Expected outcome: the values a drop-down of this entry offers (enum names or a value list).</summary>
    internal static IList<string> ValuesOf(ConfigEntryBase entry)
    {
        IList<string> values = Array.Empty<string>();
        if (entry.SettingType.IsEnum)
        {
            values = Enum.GetNames(entry.SettingType);
        }
        else if (entry.Description?.AcceptableValues is AcceptableValueList<string> list)
        {
            values = list.AcceptableValues;
        }

        ModLog.Verbose($"KyConfigText.ValuesOf: returns {values.Count} value(s) for {entry.Definition.Key}");
        return values;
    }

    /// <summary>
    ///     A word for a translation key: lower case letters and digits, every other run of characters one '_'.
    ///     Expected outcome: "Enable Mod" gives "enable_mod" (empty for null).
    /// </summary>
    internal static string Slug(string text)
    {
        var sb = new StringBuilder();
        foreach (char c in text ?? "")
        {
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
            {
                sb.Append(c);
            }
            else if (c >= 'A' && c <= 'Z')
            {
                sb.Append((char)(c + ('a' - 'A')));
            }
            else if (sb.Length > 0 && sb[sb.Length - 1] != '_')
            {
                sb.Append('_');
            }
        }

        string slug = sb.ToString().TrimEnd('_');
        ModLog.Verbose($"KyConfigText.Slug: returns '{slug}' for '{text}'");
        return slug;
    }

    /// <summary>Expected outcome: the mod's name as a key word.</summary>
    internal static string ModSlug(ModContext ctx)
    {
        string slug = Slug(ctx?.Name);
        ModLog.Verbose($"KyConfigText.ModSlug: returns '{slug}'");
        return slug;
    }

    /// <summary>Expected outcome: the key of a section's name, e.g. cfg_mymod_general.</summary>
    internal static string SectionKey(string modSlug, string section)
    {
        string key = Prefix + modSlug + "_" + Slug(section);
        ModLog.Verbose($"KyConfigText.SectionKey: returns {key}");
        return key;
    }

    /// <summary>Expected outcome: the key of a setting's name, e.g. cfg_mymod_general__enable_mod.</summary>
    internal static string NameKey(string modSlug, string section, string key)
    {
        string nameKey = SectionKey(modSlug, section) + PartSeparator + Slug(key);
        ModLog.Verbose($"KyConfigText.NameKey: returns {nameKey}");
        return nameKey;
    }

    /// <summary>Expected outcome: the key of a setting's description (the name key plus _desc).</summary>
    internal static string DescriptionKey(string modSlug, string section, string key)
    {
        string descriptionKey = NameKey(modSlug, section, key) + DescriptionSuffix;
        ModLog.Verbose($"KyConfigText.DescriptionKey: returns {descriptionKey}");
        return descriptionKey;
    }

    /// <summary>Expected outcome: the key of one value of a drop-down (the name key plus _v_ and the value).</summary>
    internal static string ValueKey(string modSlug, string section, string key, string value)
    {
        string valueKey = NameKey(modSlug, section, key) + ValueMark + Slug(value);
        ModLog.Verbose($"KyConfigText.ValueKey: returns {valueKey}");
        return valueKey;
    }
}
