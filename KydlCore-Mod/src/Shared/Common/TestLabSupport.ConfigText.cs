// TestLabSupport.ConfigText.cs - Test helper: does every shown setting of a mod have its texts in the mod's text table?

using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>Test helper: does every shown setting of a mod have its texts in the mod's text table?</summary>
public static partial class TestLabSupport
{
    private const int ShownMissing = 8;

    /// <summary>
    ///     How many texts (section, name, description, drop-down value) of the calling mod's shown settings are NOT in
    ///     its text table. Expected outcome: 0.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ConfigTextsMissing(ConfigFile config)
    {
        ModLog.Verbose("TestLabSupport.ConfigTextsMissing: for the calling mod");
        return ConfigTextsMissing(ModContexts.For(Assembly.GetCallingAssembly()), config);
    }

    /// <summary>How many texts the calling mod's shown settings have. Expected outcome: more than 0.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ConfigTextCount(ConfigFile config)
    {
        ModLog.Verbose("TestLabSupport.ConfigTextCount: for the calling mod");
        return ConfigTextCount(ModContexts.For(Assembly.GetCallingAssembly()), config);
    }

    /// <summary>
    ///     The text the player sees for a part of one of the calling mod's settings: kind = section, name or desc.
    ///     Expected outcome: that text; empty for an unknown setting.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string ConfigTextShown(ConfigFile config, string section, string key, string kind)
    {
        ModLog.Verbose("TestLabSupport.ConfigTextShown: for the calling mod");
        return ConfigTextShown(ModContexts.For(Assembly.GetCallingAssembly()), config, section, key, kind);
    }

    internal static int ConfigTextsMissing(ModContext ctx, ConfigFile config)
    {
        string[] missing = KyConfigText.Table(config, KyConfigText.ModSlug(ctx)).Keys
            .Where(key => !ctx.English.ContainsKey(key)).ToArray();
        ModLog.Verbose(ctx, "TestLabSupport.ConfigTextsMissing: " + missing.Length + " missing: " +
                            string.Join(", ", missing.Take(ShownMissing)));
        return missing.Length;
    }

    internal static int ConfigTextCount(ModContext ctx, ConfigFile config)
    {
        int count = KyConfigText.Table(config, KyConfigText.ModSlug(ctx)).Count;
        ModLog.Verbose(ctx, "TestLabSupport.ConfigTextCount: returns " + count);
        return count;
    }

    internal static string ConfigTextShown(ModContext ctx, ConfigFile config, string section, string key, string kind)
    {
        string slug = KyConfigText.ModSlug(ctx);
        var definition = new ConfigDefinition(section, key);
        string shown = "";
        if (config.Keys.Contains(definition))
        {
            shown = kind switch
            {
                "section" => Loc.TextFor(ctx, KyConfigTextRules.SectionKey(slug, section), section),
                "name" => Loc.TextFor(ctx, KyConfigTextRules.NameKey(slug, section, key), key),
                _ => Loc.TextFor(ctx, KyConfigTextRules.DescriptionKey(slug, section, key),
                    config[definition].Description?.Description ?? "")
            };
        }

        ModLog.Verbose(ctx, $"TestLabSupport.ConfigTextShown: {kind} of {section}/{key} = '{shown}'");
        return shown;
    }
}
