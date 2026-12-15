// LocalizationHooks.cs - KydlCore: test hooks for the F6 page and hub tab text in the player's language

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Infrastructure;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Hooks that check KydlCore's own config and tab texts: every shown config entry and every tab has its text in the
///     mod's table (English.json), and a translation added to the game's localization is what the hub shows.
/// </summary>
internal static class LocalizationHooks
{
    private static ModContext Ctx => ModContexts.For(typeof(Plugin).Assembly);

    /// <summary>
    ///     How many config texts (section, setting name, description, drop-down value) of KydlCore's own config are NOT
    ///     in its text table (0 = all there).
    /// </summary>
    [TestHook("kc.cfgTextMissing")]
    private static int CfgTextMissing()
    {
        ModContext ctx = Ctx;
        int missing = 0;
        foreach (string key in KyConfigText.Table(Plugin.Instance.Config, KyConfigText.ModSlug(ctx)).Keys)
        {
            if (!ctx.English.ContainsKey(key))
            {
                missing++;
            }
        }

        return missing;
    }

    /// <summary>
    ///     True when KydlCore's own config has at least `min` texts in its table (the table is not empty).
    /// </summary>
    [TestHook("kc.cfgTextCountAtLeast")]
    private static bool CfgTextCountAtLeast(int min)
    {
        return KyConfigText.Table(Plugin.Instance.Config, KyConfigText.ModSlug(Ctx)).Count >= min;
    }

    /// <summary>
    ///     The text of a config entry's part as shown now: kind = section, name, desc. Empty for an unknown entry.
    /// </summary>
    [TestHook("kc.cfgTextShown")]
    private static string CfgTextShown(string section, string key, string kind)
    {
        ModContext ctx = Ctx;
        string slug = KyConfigText.ModSlug(ctx);
        var def = new ConfigDefinition(section, key);
        if (!Plugin.Instance.Config.Keys.Contains(def))
        {
            return "";
        }

        ConfigEntryBase entry = Plugin.Instance.Config[def];

        if (kind == "section")
        {
            return Loc.TextFor(ctx, KyConfigTextRules.SectionKey(slug, section), section);
        }

        if (kind == "name")
        {
            return Loc.TextFor(ctx, KyConfigTextRules.NameKey(slug, section, key), key);
        }

        return Loc.TextFor(ctx, KyConfigTextRules.DescriptionKey(slug, section, key),
            entry.Description?.Description ?? "");
    }

    /// <summary>
    ///     The title a hub row-2 tab of a mod shows now (the English title when there is no translation).
    /// </summary>
    [TestHook("kc.tabLabel")]
    private static string TabLabel(string mod, string title)
    {
        return HubTabText.Label(mod, title);
    }

    /// <summary>Puts a translation of a key into the game's own localization (what a language file does).</summary>
    [TestHook("kc.cfgTextWord")]
    private static bool CfgTextWord(string key, string text)
    {
        // the same way a mod's table reaches the game (GameText): the game's own Localization.AddWord
        int added = Loc.GameSink?.Invoke(new Dictionary<string, string> { { key, text } }) ?? 0;
        return added > 0;
    }

    /// <summary>The key of a part of KydlCore's text: kind = section, name, desc, tab.</summary>
    [TestHook("kc.cfgTextKey")]
    private static string CfgTextKey(string kind, string section, string key)
    {
        string slug = KyConfigText.ModSlug(Ctx);
        switch (kind)
        {
            case "section": return KyConfigTextRules.SectionKey(slug, section);
            case "name": return KyConfigTextRules.NameKey(slug, section, key);
            case "tab": return KyConfigTextRules.TabKey(slug, section);
            default: return KyConfigTextRules.DescriptionKey(slug, section, key);
        }
    }
}
