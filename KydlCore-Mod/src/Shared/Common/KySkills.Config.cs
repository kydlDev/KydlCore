// KySkills.Config.cs - The settings of a mod skill (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's SkillManager)

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Core;
using KydlCore.ServerSync;

namespace KydlCore.Common;

/// <summary>
///     The settings of a mod skill (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's SkillManager). A mod calls
///     <see cref="Configure" /> after <c>Add</c>: the skill gets three settings in the mod's config file, decided by
///     the server - how fast it levels up, how strong its effect is and how much of it a death takes.
/// </summary>
public static partial class KySkills
{
    private const int DefaultLossPercent = 5;

    private static readonly Dictionary<Skills.SkillType, SkillSettings> Settings = new();

    // The game keeps the skill levels in a private dictionary; AccessTools reads it without a reflection call per use.
    private static readonly AccessTools.FieldRef<Skills, Dictionary<Skills.SkillType, Skills.Skill>> SkillData =
        AccessTools.FieldRefAccess<Skills, Dictionary<Skills.SkillType, Skills.Skill>>("m_skillData");

    /// <summary>Same as the full overload; defaultLossPercent take their default values (5).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Configure(ConfigFile config, ConfigSync sync, Skills.SkillType type, string section)
    {
        ModLog.Verbose("KySkills.Configure: overload without defaultLossPercent (defaults used)");
        return ConfigureCore(ModContexts.For(Assembly.GetCallingAssembly()), config, sync, type, section,
            DefaultLossPercent);
    }

    /// <summary>
    ///     Binds "Skill gain factor", "Skill effect factor" and "Skill loss" in section <paramref name="section" /> of
    ///     <paramref name="config" /> and applies them now and on every change; with a <paramref name="sync" /> the
    ///     server decides them. Expected outcome: true when the skill is one of the mod's skills and the settings are
    ///     bound.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Configure(ConfigFile config, ConfigSync sync, Skills.SkillType type, string section,
        int defaultLossPercent)
    {
        ModLog.Verbose("KySkills.Configure: capturing the calling mod");
        return ConfigureCore(ModContexts.For(Assembly.GetCallingAssembly()), config, sync, type, section,
            defaultLossPercent);
    }

    private static bool ConfigureCore(ModContext ctx, ConfigFile config, ConfigSync sync, Skills.SkillType type,
        string section, int defaultLossPercent)
    {
        bool known = config != null && Defs.ContainsKey(type) && !string.IsNullOrEmpty(section);
        if (known)
        {
            var settings = new SkillSettings { Loss = defaultLossPercent };
            Settings[type] = settings;
            Skills.SkillDef def = Defs[type];
            ConfigEntry<float> gain = Bind(config, sync, section, "Skill gain factor", def.m_increseStep,
                "How fast the skill levels up (1 = the mod's own speed).");
            ConfigEntry<float> effect = Bind(config, sync, section, "Skill effect factor", 1f,
                "How strong the skill's effect is (1 = the mod's own strength).");
            ConfigEntry<int> loss = KyNetwork.Share(sync, config.Bind(section, "Skill loss", defaultLossPercent,
                new ConfigDescription("How many percent of the skill level a death takes.",
                    new AcceptableValueRange<int>(0, 100))));
            def.m_increseStep = gain.Value;
            settings.Factor = effect.Value;
            settings.Loss = loss.Value;
            gain.SettingChanged += (_, _) => def.m_increseStep = gain.Value;
            effect.SettingChanged += (_, _) => settings.Factor = effect.Value;
            loss.SettingChanged += (_, _) => settings.Loss = loss.Value;
        }

        ModLog.Verbose(ctx,
            $"KySkills.Configure: {(int)type} section '{section}' - bound={known}, server decides={sync != null}");
        return known;
    }


    /// <summary>
    ///     The strength of a skill's effect set by <see cref="Configure" /> (1 when it has no settings). Expected
    ///     outcome: that factor; multiply the skill's own effect by it.
    /// </summary>
    public static float EffectFactor(Skills.SkillType type)
    {
        float factor = Settings.TryGetValue(type, out SkillSettings settings) ? settings.Factor : 1f;
        if (CoreLog.Due("KySkills.EffectFactor", CoreLog.Normal))
        {
            ModLog.Every("KySkills.EffectFactor", CoreLog.Normal, $"KySkills.EffectFactor: {(int)type} -> {factor}");
        }

        return factor;
    }

    /// <summary>
    ///     The death of a player: skills with settings lose their own percentage and the game's loss skips them.
    ///     Expected outcome: the skills taken out of the game's loss (to be put back by <see cref="EndDeathLoss" />).
    /// </summary>
    internal static Dictionary<Skills.SkillType, Skills.Skill> BeginDeathLoss(Skills skills)
    {
        var taken = new Dictionary<Skills.SkillType, Skills.Skill>();
        foreach (KeyValuePair<Skills.SkillType, SkillSettings> pair in Settings)
        {
            if (SkillData(skills).TryGetValue(pair.Key, out Skills.Skill skill))
            {
                skill.m_level = KySkillRules.LevelAfterLoss(skill.m_level, pair.Value.Loss);
                skill.m_accumulator = 0f;
                taken[pair.Key] = skill;
                SkillData(skills).Remove(pair.Key);
            }
        }

        ModLog.Verbose($"KySkills.BeginDeathLoss: {taken.Count} mod skill(s) took their own loss");
        return taken;
    }

    /// <summary>
    ///     Puts the skills taken by <see cref="BeginDeathLoss" /> back. Expected outcome: the number restored.
    /// </summary>
    internal static int EndDeathLoss(Skills skills, Dictionary<Skills.SkillType, Skills.Skill> taken)
    {
        int restored = 0;
        if (taken != null)
        {
            foreach (KeyValuePair<Skills.SkillType, Skills.Skill> pair in taken)
            {
                SkillData(skills)[pair.Key] = pair.Value;
                restored++;
            }
        }

        ModLog.Verbose($"KySkills.EndDeathLoss: {restored} skill(s) put back");
        return restored;
    }

    private static ConfigEntry<float> Bind(ConfigFile config, ConfigSync sync, string section, string key, float value,
        string description)
    {
        ConfigEntry<float> entry = config.Bind(section, key, value,
            new ConfigDescription(description, new AcceptableValueRange<float>(0.01f, 5f)));
        KyNetwork.Share(sync, entry);
        ModLog.Verbose($"KySkills.Bind: [{section}] {key} = {entry.Value}");
        return entry;
    }

    private sealed class SkillSettings
    {
        internal float Factor = 1f;
        internal int Loss = 5;
    }
}
