// Tunable.cs - SHARED

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>
///     SHARED. A DEV-ONLY setting: NOT in the player's config file. It has a fixed value chosen by the user; the code
///     reads it like a config entry (`.Value`, `SettingChanged`). The user's own tools mod KydlTools ( <workspace>
///         \KydlTools, never published, F7 menu) finds EVERY static Tunable field of every loaded com.kydldev.* mod by
///         reflection, gives it a tab and a KydlTools config entry, and pushes changes in. Nothing is saved by the mod
///         itself: without KydlTools every start uses the fixed value. Rule (user, 2026-10-21): the player config only
///         holds what a player should change; everything else is a Tunable. KydlTools matches the type by its name
///         ("Tunable`1") and the property names below: do not rename them.
/// </summary>
public sealed class Tunable<T>
{
    private readonly ModContext _ctx; // the mod that declared this setting: its debug lines carry that mod's name
    private T _value;

    /// <summary>Same as the full constructor; description is empty.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public Tunable(string section, string name, T value)
        : this(ModContexts.For(Assembly.GetCallingAssembly()), section, name, value, string.Empty)
    {
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public Tunable(string section, string name, T value, string description)
        : this(ModContexts.For(Assembly.GetCallingAssembly()), section, name, value, description)
    {
    }

    private Tunable(ModContext ctx, string section, string name, T value, string description)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("Tunable.Tunable:30", CoreLog.Brief, "Tunable.Tunable");
        }

        _ctx = ctx;
        Section = section;
        Name = name;
        Description = description ?? "";
        Default = value;
        _value = value;
    }

    /// With an allowed range [min, max] (added 2026-10-22 for WhipItUp; additive: the 4-argument constructor is
    /// unchanged).
    [MethodImpl(MethodImplOptions.NoInlining)]
    public Tunable(string section, string name, T value, T min, T max)
        : this(ModContexts.For(Assembly.GetCallingAssembly()), section, name, value, min, max, string.Empty)
    {
    }

    /// <summary>With an allowed range [min, max] and a description.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public Tunable(string section, string name, T value, T min, T max, string description)
        : this(ModContexts.For(Assembly.GetCallingAssembly()), section, name, value, min, max, description)
    {
    }

    private Tunable(ModContext ctx, string section, string name, T value, T min, T max, string description)
        : this(ctx, section, name, value, description)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Verbose(
                $"Tunable.Tunable(section={CoreLog.Shown(section)}, name={CoreLog.Shown(name)}, " +
                $"value={CoreLog.Shown(value)}, min={CoreLog.Shown(min)}, max={CoreLog.Shown(max)}, " +
                $"description={CoreLog.Shown(description)})");
        }

        // Stryker disable once Equality : swapping equal values changes nothing
        if (Comparer<T>.Default.Compare(min, max) > 0)
        {
            T t = min;
            min = max;
            max = t;
        }

        Min = min;
        Max = max;
        Default = Clamp(value);
        _value = Default;
    }

    public string Name { get; }
    public string Section { get; }
    public string Description { get; }
    public T Default { get; }

    /// Set from another mod's config (an add-on sets its base mod's value): KydlTools leaves it alone.
    public bool External { get; private set; }

    /// Optional allowed range (both set or both unset; T must be IComparable). KydlTools shows it as an
    /// AcceptableValueRange (slider, out-of-range values refused); Value clamps into it. Null = no range (all older
    /// mods).
    public object Min { get; }

    public object Max { get; }

    public T Value
    {
        get => _value;
        set
        {
            T clamped = Clamp(value);
            // Stryker disable once all : only decides whether a debug line is written (the logger itself is tested in
            // ModLogTests)
            if (!Equals(clamped, value))
            {
                ModLog.Verbose(_ctx, $"Tunable: {Section}.{Name} = {value} is outside {Min}..{Max}, using {clamped}");
            }

            value = clamped;
            if (Equals(_value, value))
            {
                return;
            }

            T was = _value;
            _value = value;
            ModLog.Verbose(_ctx, $"Tunable: {Section}.{Name} = {value} (was {was}, fixed value {Default})");
            SettingChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private T Clamp(T v)
    {
        if (CoreLog.Due("Tunable.Clamp", CoreLog.Brief))
        {
            ModLog.Every("Tunable.Clamp", CoreLog.Brief, $"Tunable.Clamp(v={CoreLog.Shown(v)})");
        }

        // Stryker disable once Logical : Min and Max are always both set or both unset (constructors)
        if (Min == null || Max == null)
        {
            T clamp = v;
            if (CoreLog.Due("Tunable.Clamp:62", CoreLog.Brief))
            {
                ModLog.Every("Tunable.Clamp:62", CoreLog.Brief,
                    $"Tunable.Clamp: returns {CoreLog.Shown(clamp)} (line 62)");
            }

            return clamp;
        }

        Comparer<T> c = Comparer<T>.Default;
        // Stryker disable Equality : at v == Min / Max returning the bound IS returning v
        if (c.Compare(v, (T)Min) < 0)
        {
            var clampResult = (T)Min;
            if (CoreLog.Due("Tunable.Clamp:65", CoreLog.Brief))
            {
                ModLog.Every("Tunable.Clamp:65", CoreLog.Brief,
                    $"Tunable.Clamp: returns {CoreLog.Shown(clampResult)} (line 65)");
            }

            return clampResult;
        }

        if (c.Compare(v, (T)Max) > 0)
        {
            var clampValue = (T)Max;
            if (CoreLog.Due("Tunable.Clamp:66", CoreLog.Brief))
            {
                ModLog.Every("Tunable.Clamp:66", CoreLog.Brief,
                    $"Tunable.Clamp: returns {CoreLog.Shown(clampValue)} (line 66)");
            }

            return clampValue;
        }

        // Stryker restore Equality
        {
            T vResult = v;
            if (CoreLog.Due("Tunable.Clamp:68", CoreLog.Brief))
            {
                ModLog.Every("Tunable.Clamp:68", CoreLog.Brief,
                    $"Tunable.Clamp: returns {CoreLog.Shown(vResult)} (line 68)");
            }

            return vResult;
        }
    }

    /// Marks the value as set from another mod's config (External). Returns this Tunable.
    public Tunable<T> SetFromConfigOf(string mod)
    {
        External = true;
        ModLog.Verbose(_ctx, $"Tunable: {Section}.{Name} is set from the config of {mod}");
        return this;
    }

    /// Back to the fixed value. Expected outcome: the value in use equals the fixed value.
    public bool Reset()
    {
        Value = Default;

        if (CoreLog.IsOn())
        {
            ModLog.Every("Tunable.Reset:175", CoreLog.Brief, "Tunable.Reset returns");
        }

        return Equals(_value, Default);
    }

    public event EventHandler SettingChanged;

    public override string ToString()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("Tunable.ToString:182", CoreLog.Brief, "Tunable.ToString returns");
        }

        return $"{Section}.{Name} = {_value}";
    }
}
