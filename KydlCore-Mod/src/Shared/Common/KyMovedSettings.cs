// KyMovedSettings.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in 18 mods)

using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in 18 mods). A setting that moved or was renamed keeps the value the
///     player had (PROJECT_RULES 36): the old line is still in the file while the new entry is bound. Use the old value
///     as the default of the new entry
///     (<c>config.Bind("General", "Enable Mod", KyMovedSettings.Old(config, true, "General", "EnableAll"), ...)</c>)
///     and call ConfigTools.DropRemoved after the last Bind.
/// </summary>
public static class KyMovedSettings
{
    /// <summary>
    ///     The value of the first of these old places that is still in the file and can be read. Expected outcome: that
    ///     value, <paramref name="fallback" /> when there is none.
    /// </summary>
    /// <param name="config">The mod's config file.</param>
    /// <param name="fallback">The default of the setting.</param>
    /// <param name="sectionAndKey">The old places: section, key, section, key ...</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Old(ConfigFile config, bool fallback, params string[] sectionAndKey)
    {
        string text = First(config, sectionAndKey, t => bool.TryParse(t, out bool _));
        bool old = text == null ? fallback : bool.Parse(text);
        ModLog.Verbose(ModContexts.For(Assembly.GetCallingAssembly()),
            $"KyMovedSettings.Old: {Places(sectionAndKey)} -> {old} (found '{text ?? "<none>"}')");
        return old;
    }

    /// <summary>Same for a number; without limits.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static float Old(ConfigFile config, float fallback, params string[] sectionAndKey)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        float old = Number(config, fallback, float.MinValue, float.MaxValue, sectionAndKey);
        ModLog.Verbose(ctx, $"KyMovedSettings.Old: {Places(sectionAndKey)} -> {old}");
        return old;
    }

    /// <summary>Same for a number; an old value outside the limits is passed over.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static float Old(ConfigFile config, float fallback, float min, float max, params string[] sectionAndKey)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        float old = Number(config, fallback, min, max, sectionAndKey);
        ModLog.Verbose(ctx, $"KyMovedSettings.Old: {Places(sectionAndKey)} -> {old} (allowed {min} to {max})");
        return old;
    }

    /// <summary>The old text of a setting, as it is in the file. Expected outcome: null when it is not there.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string OldText(ConfigFile config, string section, string key)
    {
        string text = First(config, new[] { section, key }, _ => true);
        ModLog.Verbose(ModContexts.For(Assembly.GetCallingAssembly()),
            $"KyMovedSettings.OldText: [{section}] {key} -> '{text ?? "<none>"}'");
        return text;
    }

    /// <summary>
    ///     Gives an entry that is already bound the value of its old place, unless the player has changed the new entry
    ///     himself. Expected outcome: true when the value was taken over.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Move(ConfigFile config, string oldSection, string oldKey, ConfigEntryBase entry)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        string text = First(config, new[] { oldSection, oldKey }, _ => true);
        bool moved = false;
        if (text != null && Equals(entry.BoxedValue, entry.DefaultValue))
        {
            // SetSerializedValue writes its own warning and keeps the value when the text cannot be read
            entry.SetSerializedValue(text);
            moved = true;
            ModLog.Info(ctx,
                $"Config: [{oldSection}] {oldKey} = {text} kept as [{entry.Definition.Section}] " +
                $"{entry.Definition.Key}");
        }

        ModLog.Verbose(ctx, $"KyMovedSettings.Move: [{oldSection}] {oldKey} returns {moved}");
        return moved;
    }

    /// <summary>
    ///     The lines of the file that no entry is bound to (yet), by <see cref="ConfigDefinition" />. Expected outcome:
    ///     null when this BepInEx does not have them.
    /// </summary>
    public static IDictionary Orphans(ConfigFile config)
    {
        // the property is not public in every BepInEx build
        var orphans = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(config,
            null) as IDictionary;
        ModLog.Verbose($"KyMovedSettings.Orphans: " +
                       $"{(orphans == null ? "not in this BepInEx" : $"{orphans.Count} line(s)")}");
        return orphans;
    }

    private static float Number(ConfigFile config, float fallback, float min, float max, string[] sectionAndKey)
    {
        string text = First(config, sectionAndKey, t => KyMovedSettingRules.IsNumberIn(t, min, max));
        float number = text == null
            ? fallback
            : float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        ModLog.Verbose($"KyMovedSettings.Number: returns {number}");
        return number;
    }

    private static string First(ConfigFile config, string[] sectionAndKey, Func<string, bool> readable)
    {
        IDictionary orphans = Orphans(config);
        string first = orphans == null
            ? null
            : KyMovedSettingRules.First(sectionAndKey,
                (section, key) => orphans[new ConfigDefinition(section, key)] as string, readable);
        ModLog.Verbose($"KyMovedSettings.First: returns '{first ?? "<none>"}'");
        return first;
    }

    private static string Places(string[] sectionAndKey)
    {
        string places = string.Join("/", sectionAndKey);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"KyMovedSettings.Places: returns {places}");
        }

        return places;
    }
}
