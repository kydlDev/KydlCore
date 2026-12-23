// KyConfigText.cs - SHARED (KydlCore 1.2.5, user 2026-12-14)

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.Presentation.Hub.Pages;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.5, user 2026-12-14). The texts of a mod's config entries in the player's language on the F6
///     settings page: section names, setting names, setting descriptions and the values of a drop-down. The config FILE
///     is never changed (keys and values stay English); only what the page shows is translated. A mod calls
///     <see cref="Register" /> once after its last Bind: the English texts are read from the real entries, put into the
///     mod's translation table (so they are in <c>config/&lt;Mod&gt;/translation/English.json</c> and a player
///     translates them like any other text of the mod) and the page looks them up by the keys below. A text with no
///     translation shows in English.
/// </summary>
public static class KyConfigText
{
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
    ///     Registers the titles of the hub tabs the calling mod adds with KyHub.AddTab (a tab that is a config section
    ///     such as General needs nothing: Register did it). The hub shows the title in the player's language, English
    ///     when there is no translation. Expected outcome: the number of titles registered.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int RegisterTabs(params string[] titles)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        int registered = RegisterTabs(ctx, titles);
        ModLog.Verbose(ctx, $"KyConfigText.RegisterTabs: {registered} for the calling mod");
        return registered;
    }

    /// <summary>Same, for a mod that is known already.</summary>
    internal static int RegisterTabs(ModContext ctx, params string[] titles)
    {
        string slug = ModSlug(ctx);
        var table = new Dictionary<string, string>();
        foreach (string title in titles ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(title))
            {
                table[KyConfigTextRules.TabKey(slug, title)] = title;
            }
        }

        if (table.Count > 0)
        {
            Loc.Register(ctx, table);
        }

        ModLog.Verbose(ctx, $"KyConfigText.RegisterTabs: returns {table.Count} tab title(s) for {ctx.Name}");
        return table.Count;
    }

    /// <summary>
    ///     The title of a hub tab in the player's language: the config section's text when the tab is a section
    ///     (General, DebugLog), else the tab title registered with RegisterTabs, else the English title. Expected
    ///     outcome: never null (the English title for no mod).
    /// </summary>
    internal static string TabTitle(ModContext ctx, string title)
    {
        if (ctx == null)
        {
            ModLog.Verbose($"KyConfigText.TabTitle: returns '{title}', no mod context");
            return title;
        }

        string slug = ModSlug(ctx);
        string text = Loc.TextFor(ctx, KyConfigTextRules.SectionKey(slug, title), title);
        if (text == title)
        {
            text = Loc.TextFor(ctx, KyConfigTextRules.TabKey(slug, title), title);
        }

        ModLog.Verbose(ctx, $"KyConfigText.TabTitle: returns '{text}' for '{title}'");
        return text;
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

            table[KyConfigTextRules.SectionKey(modSlug, def.Section)] = def.Section;
            table[KyConfigTextRules.NameKey(modSlug, def.Section, def.Key)] = def.Key;
            string description = entry.Description?.Description;
            if (!string.IsNullOrEmpty(description))
            {
                table[KyConfigTextRules.DescriptionKey(modSlug, def.Section, def.Key)] = description;
            }

            foreach (string value in ValuesOf(entry))
            {
                table[KyConfigTextRules.ValueKey(modSlug, def.Section, def.Key, value)] = value;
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
        else
        {
            // no other case needs anything here
        }

        ModLog.Verbose($"KyConfigText.ValuesOf: returns {values.Count} value(s) for {entry.Definition.Key}");
        return values;
    }

    /// <summary>Expected outcome: the mod's name as a key word.</summary>
    internal static string ModSlug(ModContext ctx)
    {
        string slug = KyConfigTextRules.Slug(ctx?.Name);
        ModLog.Verbose($"KyConfigText.ModSlug: returns '{slug}'");
        return slug;
    }
}
