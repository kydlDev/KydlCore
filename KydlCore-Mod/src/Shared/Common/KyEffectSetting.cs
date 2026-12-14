// KyEffectSetting.cs - One number of a status effect that the server decides (KyStatusEffects.Configure): its name in
// the config file

using System;

namespace KydlCore.Common;

/// <summary>
///     One number of a status effect that the server decides (KyStatusEffects.Configure): its name in the config file,
///     the default, the range and what to do with the value. Example: duration - <c>
///         new KyEffectSetting("Duration", 60f, 1f, 600f, "How long it lasts (seconds).", v =&gt; effect.m_ttl = v)
///     </c>
///     .
/// </summary>
public sealed class KyEffectSetting
{
    /// <summary>All parts in one call.</summary>
    public KyEffectSetting(string key, float defaultValue, float min, float max, string description,
        Action<float> apply)
    {
        Key = key;
        Default = defaultValue;
        Min = min;
        Max = max;
        Description = description ?? "";
        Apply = apply;
    }

    /// <summary>The setting's name in the config file.</summary>
    public string Key { get; set; }

    /// <summary>The value when the config file has none.</summary>
    public float Default { get; set; }

    /// <summary>The lowest value the file accepts.</summary>
    public float Min { get; set; }

    /// <summary>The highest value the file accepts.</summary>
    public float Max { get; set; }

    /// <summary>What the setting does (shown in the settings page).</summary>
    public string Description { get; set; } = "";

    /// <summary>Puts a value on the effect; called now and on every change.</summary>
    public Action<float> Apply { get; set; }
}
