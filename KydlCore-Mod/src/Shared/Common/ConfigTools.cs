// ConfigTools.cs - SHARED helpers around the player's BepInEx config (lessons from DrainTarPit): * CommaFix: "3,5"
// typed by hand

using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED helpers around the player's BepInEx config (lessons from DrainTarPit):
///     * CommaFix: "3,5" typed by hand (European habit) was read by BepInEx as 35. Capture the file before the first
///     Bind, Apply after the last.
///     * DropRemoved: entries that are no longer bound (removed / moved to a Tunable) are dropped, so the file only
///     lists what a player can change.
///     * Watcher: BepInEx does not watch the .cfg file; edits on disk are reloaded live (SettingChanged fires for every
///     changed entry). Rule (user): config descriptions never mention older versions, old names or old values.
/// </summary>
public static class ConfigTools
{
    private static readonly Regex Section = new(@"^\s*\[(?<s>[^\]]+)\]\s*$");
    private static readonly Regex CommaNumber = new(@"^\s*(?<k>[^=#]+?)\s*=\s*(?<v>-?\d+,\d+)\s*$");

    /// The config file's lines as they were before binding (empty when there is no file yet or it cannot be read). Call
    /// BEFORE the first Bind.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string[] Capture(ConfigFile c)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        try
        {
            {
                string[] capture =
                    c != null && !string.IsNullOrEmpty(c.ConfigFilePath) && File.Exists(c.ConfigFilePath)
                        ? File.ReadAllLines(c.ConfigFilePath)
                        : Array.Empty<string>();
                if (CoreLog.IsOn())
                {
                    ModLog.Verbose($"ConfigTools.Capture: returns {CoreLog.Shown(capture)} (line 31)");
                }

                return capture;
            }
        }
        catch (IOException e)
        {
            ModLog.Warn(ctx, $"Config comma check skipped (file not readable): {e.Message}");
            return Array.Empty<string>();
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn(ctx, $"Config comma check skipped (no access): {e.Message}");
            return Array.Empty<string>();
        }
    }

    /// Call AFTER every Bind. Returns the number of float / double entries whose comma was read as the decimal point.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int ApplyCommaFix(ConfigFile c, string[] lines)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        int fixedCount = 0;
        if (c == null || lines == null)
        {
            ModLog.Verbose(ctx, "ConfigTools: no saved config lines, comma check not needed");
            return fixedCount;
        }

        string section = "";
        foreach (string line in lines)
        {
            Match sm = Section.Match(line);
            if (sm.Success)
            {
                section = sm.Groups["s"].Value.Trim();
                continue;
            }

            Match m = CommaNumber.Match(line);
            if (!m.Success)
            {
                continue;
            }

            fixedCount += FixOne(c, section, m, ctx);
        }

        ModLog.Verbose(ctx, $"ConfigTools: comma check done, {fixedCount} value(s) corrected");
        return fixedCount;
    }

    // one saved line that reads like a number with a comma: 1 when the entry was corrected, else 0
    private static int FixOne(ConfigFile c, string section, Match m, ModContext ctx)
    {
        var def = new ConfigDefinition(section, m.Groups["k"].Value);
        ConfigEntryBase entry = c.ContainsKey(def) ? c[def] : null;
        bool floating = entry != null && (entry.SettingType == typeof(float) || entry.SettingType == typeof(double));
        double meant = 0;
        int fixedNow = 0;
        if (floating && double.TryParse(m.Groups["v"].Value.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out meant))
        {
            object was = entry.BoxedValue;
            entry.BoxedValue = entry.SettingType == typeof(float) ? (object)(float)meant : meant;
            fixedNow = 1;
            ModLog.Warn(ctx, "Config [" + section + "] " + def.Key + " = " + m.Groups["v"].Value +
                             ": a comma is read as the decimal point -> " +
                             Convert.ToString(entry.BoxedValue, CultureInfo.InvariantCulture) + " (BepInEx had read " +
                             Convert.ToString(was, CultureInfo.InvariantCulture) +
                             "). Please use a dot in the config file.");
        }

        ModLog.Verbose(ctx, $"ConfigTools.FixOne: [{section}] {def.Key} -> {fixedNow}");
        return fixedNow;
    }

    /// Entries that are not bound any more are dropped from the file. Returns the number of dropped entries.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int DropRemoved(ConfigFile c)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        int dropped = 0;
        try
        {
            // the property is not public in every BepInEx build
            PropertyInfo orphans = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
            IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
            if (dict != null)
            {
                dropped = dict.Count;
                dict.Clear();
            }
            else
            {
                ModLog.Verbose(ctx,
                    "ConfigTools: OrphanedEntries not found in this BepInEx, old entries stay in the file");
            }

            c.Save();
            if (dropped > 0)
            {
                ModLog.Info(ctx,
                    $"Config: {dropped} entry(ies) that are no longer settings were removed from the file");
            }
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn(ctx, $"Config: old entries could not be removed: {e.InnerException?.Message}");
        }
        catch (IOException e)
        {
            ModLog.Warn(ctx, $"Config: the file could not be saved after removing old entries: {e.Message}");
        }

        return dropped;
    }
}
