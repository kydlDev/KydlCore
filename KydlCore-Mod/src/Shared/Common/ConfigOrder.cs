// ConfigOrder.cs - SHARED (KydlCore 1.2.0, D-105: was a copy in 15 mods)

using BepInEx.Configuration;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.0, D-105: was a copy in 15 mods). Descriptions that carry the F1 configuration manager's
///     order tag (rule 36): <see cref="First" /> = top of its category ([General] Enable Mod), <see cref="Last" /> =
///     bottom. A HIGHER Order is shown HIGHER. The KY hub (F6) lists entries in bind order, so bind them in the same
///     order. Uses KydlCore's <see cref="ConfigurationManagerAttributes" /> (mods drop their own copy of that class).
/// </summary>
public static class ConfigOrder
{
    private const int LastOrderValue = -1000;

    /// <summary>The Order value of the first entry of a category.</summary>
    public static int FirstOrder { get; } = 1000;

    /// <summary>The Order value of the last entry of a category.</summary>
    public static int LastOrder { get; } = LastOrderValue;

    /// <summary>Same as the full overload; range take their default values (null).</summary>
    public static ConfigDescription First(string description)
    {
        ModLog.Verbose("ConfigOrder.First: overload without range (defaults used)");
        return First(description, null);
    }

    /// <summary>A description shown at the top of its category (optional value range).</summary>
    public static ConfigDescription First(string description, AcceptableValueBase range)
    {
        var d = new ConfigDescription(description, range, new ConfigurationManagerAttributes { Order = FirstOrder });
        ModLog.Verbose($"ConfigOrder.First: order {FirstOrder}, range={range != null}");
        return d;
    }

    /// <summary>Same as the full overload; range take their default values (null).</summary>
    public static ConfigDescription Last(string description)
    {
        ModLog.Verbose("ConfigOrder.Last: overload without range (defaults used)");
        return Last(description, null);
    }

    /// <summary>A description shown at the bottom of its category (optional value range).</summary>
    public static ConfigDescription Last(string description, AcceptableValueBase range)
    {
        var d = new ConfigDescription(description, range, new ConfigurationManagerAttributes { Order = LastOrder });
        ModLog.Verbose($"ConfigOrder.Last: order {LastOrder}, range={range != null}");
        return d;
    }
}
