// KyStatusEffects.Config.cs - Texts, icon and settings of a status effect (KydlCore 1.3.0, user 2026-12-14; idea:
// AzumattDev's StatusEffectM

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using KydlCore.Core;
using KydlCore.ServerSync;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     Texts, icon and settings of a status effect (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's
///     StatusEffectManager).
/// </summary>
public static partial class KyStatusEffects
{
    /// <summary>Same as the full overload; icon take their default values (null).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Describe(StatusEffect effect, string englishName, string englishTooltip)
    {
        ModLog.Verbose("KyStatusEffects.Describe: overload without icon (defaults used)");
        return DescribeCore(ModContexts.For(Assembly.GetCallingAssembly()), effect, englishName, englishTooltip, null);
    }

    /// <summary>
    ///     Gives the effect its name and tooltip as translatable texts (the English text is the default; other
    ///     languages come from the mod's translation files, keys <c>kyse_&lt;effect&gt;_name</c> and <c>_tooltip</c>)
    ///     and its icon. Expected outcome: true when the effect was described.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Describe(StatusEffect effect, string englishName, string englishTooltip, Sprite icon)
    {
        ModLog.Verbose("KyStatusEffects.Describe: capturing the calling mod");
        return DescribeCore(ModContexts.For(Assembly.GetCallingAssembly()), effect, englishName, englishTooltip, icon);
    }

    private static bool DescribeCore(ModContext ctx, StatusEffect effect, string englishName, string englishTooltip,
        Sprite icon)
    {
        bool described = effect != null;
        if (described)
        {
            string nameKey = KyStatusEffectRules.TextKey(effect.name, "name");
            string tooltipKey = KyStatusEffectRules.TextKey(effect.name, "tooltip");
            Loc.Register(ctx, new Dictionary<string, string>
            {
                { nameKey, englishName ?? effect.name },
                { tooltipKey, englishTooltip ?? "" }
            });
            effect.m_name = Loc.Token(nameKey);
            effect.m_tooltip = Loc.Token(tooltipKey);
            if (icon != null)
            {
                effect.m_icon = icon;
            }
        }

        ModLog.Verbose(ctx,
            $"KyStatusEffects.Describe: '{(effect == null ? "<none>" : effect.name)}' described={described}, " +
            $"icon={icon != null}");
        return described;
    }


    /// <summary>
    ///     Binds one number setting per entry of <paramref name="settings" /> in section <paramref name="section" />
    ///     and applies it now and on every change; with a <paramref name="sync" /> the server decides it. Expected
    ///     outcome: the number of settings bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Configure(ConfigFile config, ConfigSync sync, string section, params KyEffectSetting[] settings)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        int bound = 0;
        if (config != null && settings != null)
        {
            foreach (KyEffectSetting setting in settings)
            {
                if (setting != null && setting.Apply != null && BindSetting(config, sync, section, setting))
                {
                    bound++;
                }
            }
        }

        ModLog.Verbose(ctx,
            $"KyStatusEffects.Configure: section '{section}' - {bound} setting(s) bound, server " +
            $"decides={sync != null}");
        return bound;
    }

    private static bool BindSetting(ConfigFile config, ConfigSync sync, string section, KyEffectSetting setting)
    {
        ConfigEntry<float> entry = config.Bind(section, setting.Key, setting.Default,
            new ConfigDescription(setting.Description, new AcceptableValueRange<float>(setting.Min, setting.Max)));
        KyNetwork.Share(sync, entry);
        setting.Apply(entry.Value);
        entry.SettingChanged += (_, _) => setting.Apply(entry.Value);
        ModLog.Verbose($"KyStatusEffects.BindSetting: [{section}] {setting.Key} = {entry.Value}");
        return true;
    }
}
