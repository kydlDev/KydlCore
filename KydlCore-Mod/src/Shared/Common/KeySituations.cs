// KeySituations.cs - Where a key acts that a mod reads itself (not through a KyKey).

using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>Where a key acts that a mod reads itself (<see cref="KyKey" />.DeclareContext).</summary>
internal static class KeySituations
{
    private static readonly Dictionary<ConfigEntryBase, string> Declared = new();

    /// <summary>Remembers the situation of a key setting. Expected outcome: nothing changes for no setting.</summary>
    internal static void Declare(ConfigEntryBase setting, string situation)
    {
        if (setting != null)
        {
            lock (Declared)
            {
                Declared[setting] = string.IsNullOrWhiteSpace(situation) ? null : situation.Trim();
            }
        }

        ModLog.Verbose($"KeySituations.Declare: {setting?.Definition.Key ?? "no setting"} acts in " +
                       $"{situation ?? "every situation"}");
    }

    /// <summary>The declared situation. Expected outcome: null = everywhere, or never declared.</summary>
    internal static string Of(ConfigEntryBase setting)
    {
        string situation = null;
        if (setting != null)
        {
            lock (Declared)
            {
                Declared.TryGetValue(setting, out situation);
            }
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeySituations.Of", CoreLog.Brief, $"KeySituations.Of: returns {situation ?? "everywhere"}");
        }

        return situation;
    }
}
