// KyNetworkRules.cs - pure decisions of KyNetwork: required-on-every-player levels, admin-only tags.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace KydlCore.Core;

/// <summary>
///     The pure decisions of KyNetwork (unit-tested): which level needs the mod on every player, which config tag means
///     admin-only.
/// </summary>
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
public static class KyNetworkRules
{
    private const string AdminOnlyField = "IsAdminOnly";

    /// <summary>
    ///     EveryoneMustHave = the server refuses a player without the mod. Expected outcome: true only for that level
    ///     (value 1).
    /// </summary>
    public static bool ModRequired(int level)
    {
        bool required = level == 1;
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KyNetworkRules.ModRequired: level={level} -> required={required}");
        }

        return required;
    }

    /// <summary>
    ///     Same for the enum of KydlCore.Common (an enum is passed as its number, so this file stays free of the game
    ///     side).
    /// </summary>
    public static bool ModRequired(Enum level)
    {
        int value = level == null ? 0 : Convert.ToInt32(level, CultureInfo.InvariantCulture);
        bool required = ModRequired(value);
        if (CoreLog.On)
        {
            CoreLog.Verbose($"KyNetworkRules.ModRequired: {level} ({value}) -> required={required}");
        }

        return required;
    }

    /// <summary>
    ///     True when one of the tags has a field or property IsAdminOnly = true (any class named
    ///     ConfigurationManagerAttributes: KydlCore's or a mod's own).
    /// </summary>
    public static bool IsAdminOnly(IEnumerable<object> tags)
    {
        bool admin = false;
        if (tags != null)
        {
            foreach (object tag in tags)
            {
                if (tag != null && ReadBool(tag, AdminOnlyField) == true)
                {
                    admin = true;
                    break;
                }
            }
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose(
                $"KyNetworkRules.IsAdminOnly: tags={(tags == null ? "<none>" : CoreLog.Shown(tags))} -> " +
                $"admin-only={admin}");
        }

        return admin;
    }

    private static bool? ReadBool(object tag, string name)
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo f = tag.GetType().GetField(name, Any);
        object v = f != null ? f.GetValue(tag) : tag.GetType().GetProperty(name, Any)?.GetValue(tag, null);
        bool? read = v is bool b ? b : null;
        if (CoreLog.On)
        {
            CoreLog.Verbose(
                $"KyNetworkRules.ReadBool: {tag.GetType().Name}.{name} " +
                $"= {(read.HasValue ? read.Value.ToString() : "<none>")}");
        }

        return read;
    }
}
