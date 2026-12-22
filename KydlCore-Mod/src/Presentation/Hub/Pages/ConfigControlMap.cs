// ConfigControlMap.cs - The control the auto "Settings" page shows for one config entry

using System;
using System.Collections.Generic;
using System.Globalization;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>The control the auto "Settings" page shows for one config entry.</summary>
internal enum ControlKind
{
    /// <summary>A type the page cannot edit: shown as read-only text.</summary>
    Unsupported,

    /// <summary>bool: a pill switch.</summary>
    Toggle,

    /// <summary>int / float / double with an AcceptableValueRange: slider + number box.</summary>
    Slider,

    /// <summary>A number without a range (or a long): a text box that only accepts numbers.</summary>
    Number,

    /// <summary>string: a text box.</summary>
    Text,

    /// <summary>An enum (not KeyCode) or a string with an AcceptableValueList: a drop-down.</summary>
    Dropdown,

    /// <summary>UnityEngine.Color: the colour editor.</summary>
    Color,

    /// <summary>UnityEngine.KeyCode: a press-to-rebind button (one key).</summary>
    Key,

    /// <summary>
    ///     BepInEx KeyboardShortcut: a press-to-rebind button (a key with the Shift / Ctrl / Alt held with it).
    /// </summary>
    Shortcut
}

/// <summary>
///     Pure rules of the auto "Settings" page (PLAN T-033, D-023): which control a config entry gets, how number text
///     is read and shown, and how the BepInEx tags "Browsable = false" / "IsAdminOnly = true" are found. No Unity and
///     no BepInEx types, no logging (like WindowStack): the page (ConfigPage) does the drawing and the writing through
///     <c>ConfigEntryBase.BoxedValue</c>. Tags are read by member NAME, because the mods each ship their own
///     <c>ConfigurationManagerAttributes</c> class.
/// </summary>
internal static partial class ConfigControlMap
{
    private const string BrowsableName = "Browsable",
        AdminOnlyName = "IsAdminOnly",
        ReadOnlyName = "ReadOnly",
        ColorTypeName = "UnityEngine.Color";

    private const string KeyCodeTypeName = "UnityEngine.KeyCode",
        ShortcutTypeName = "BepInEx.Configuration.KeyboardShortcut";

    private static readonly Dictionary<Type, ControlKind> DirectKinds = new()
    {
        [typeof(bool)] = ControlKind.Toggle,
        [typeof(long)] = ControlKind.Number
    };

    private static readonly Type[] RangeTypes = { typeof(int), typeof(float), typeof(double) };

    private static readonly Dictionary<string, ControlKind> NamedKinds = new()
    {
        [KeyCodeTypeName] = ControlKind.Key,
        [ShortcutTypeName] = ControlKind.Shortcut,
        [ColorTypeName] = ControlKind.Color
    };

    /// <summary>
    ///     The control for a value type. `hasRange` = the entry has an AcceptableValueRange, `hasList` = an
    ///     AcceptableValueList.
    /// </summary>
    internal static ControlKind Classify(Type valueType, bool hasRange, bool hasList)
    {
        if (CoreLog.Due("ConfigControlMap.Classify", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Classify", CoreLog.Brief,
                $"ConfigControlMap.Classify(valueType={CoreLog.Shown(valueType)}, " +
                $"hasRange={CoreLog.Shown(hasRange)}, hasList={CoreLog.Shown(hasList)})");
        }

        ControlKind kind = KindOf(valueType, hasRange, hasList);
        if (CoreLog.Due("ConfigControlMap.Classify:kind", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Classify:kind", CoreLog.Brief,
                $"ConfigControlMap.Classify: returns {CoreLog.Shown(kind)}");
        }

        return kind;
    }

    private static ControlKind KindOfType(Type t, bool hasRange, bool hasList)
    {
        ControlKind kind;
        if (NamedKinds.TryGetValue(t.FullName ?? string.Empty, out ControlKind named))
        {
            kind = named;
        }
        else if (DirectKinds.TryGetValue(t, out ControlKind direct))
        {
            kind = direct;
        }
        else if (t.IsEnum)
        {
            kind = ControlKind.Dropdown;
        }
        else if (t == typeof(string))
        {
            kind = hasList ? ControlKind.Dropdown : ControlKind.Text;
        }
        else if (Array.IndexOf(RangeTypes, t) >= 0)
        {
            kind = hasRange ? ControlKind.Slider : ControlKind.Number;
        }
        else
        {
            kind = ControlKind.Unsupported;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.KindOfType", CoreLog.Brief,
                $"ConfigControlMap.KindOfType({t.Name}): returns {kind}");
        }

        return kind;
    }

    // before the enums a key is pressed, not picked from ~300 names
    private static ControlKind KindOf(Type t, bool hasRange, bool hasList)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.KindOf:90", CoreLog.Brief, "ConfigControlMap.KindOf");
        }

        return t == null ? ControlKind.Unsupported : KindOfType(t, hasRange, hasList);
    }

    /// <summary>True for the number types of the page: int, long, float, double.</summary>
    internal static bool IsNumber(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.IsNumber", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.IsNumber", CoreLog.Brief,
                $"ConfigControlMap.IsNumber(valueType={CoreLog.Shown(valueType)})");
        }

        {
            bool isNumber = valueType == typeof(int) || valueType == typeof(long) || valueType == typeof(float) ||
                            valueType == typeof(double);
            if (CoreLog.Due("ConfigControlMap.IsNumber:64", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.IsNumber:64", CoreLog.Brief,
                    $"ConfigControlMap.IsNumber: returns {CoreLog.Shown(isNumber)} (line 64)");
            }

            return isNumber;
        }
    }

    /// <summary>
    ///     The text of a number as the page shows it: whole numbers plain, fractions with at most 2 decimals, always
    ///     with a dot.
    /// </summary>
    internal static string Format(Type valueType, object value)
    {
        if (CoreLog.Due("ConfigControlMap.Format", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Format", CoreLog.Brief,
                $"ConfigControlMap.Format(valueType={CoreLog.Shown(valueType)}, value={CoreLog.Shown(value)})");
        }

        if (value == null || !IsNumber(valueType))
        {
            string formatResult = value == null ? "" : value.ToString();
            if (CoreLog.Due("ConfigControlMap.Format:71", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Format:71", CoreLog.Brief,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(formatResult)} (line 71)");
            }

            return formatResult;
        }

        if (IsWhole(valueType))
        {
            string toString = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (CoreLog.Due("ConfigControlMap.Format:72", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Format:72", CoreLog.Brief,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(toString)} (line 72)");
            }

            return toString;
        } // not through double: a long keeps every digit

        {
            string toDouble = Convert.ToDouble(value, CultureInfo.InvariantCulture)
                .ToString("0.##", CultureInfo.InvariantCulture);
            if (CoreLog.Due("ConfigControlMap.Format:73", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Format:73", CoreLog.Brief,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(toDouble)} (line 73)");
            }

            return toDouble;
        }
    }

    /// <summary>The number format for a slider of this type ("0" for whole numbers, else "0.##").</summary>
    internal static string SliderFormat(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.SliderFormat", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.SliderFormat", CoreLog.Brief,
                $"ConfigControlMap.SliderFormat(valueType={CoreLog.Shown(valueType)})");
        }

        {
            string sliderFormat = IsWhole(valueType) ? "0" : "0.##";
            if (CoreLog.Due("ConfigControlMap.SliderFormat:80", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.SliderFormat:80", CoreLog.Brief,
                    $"ConfigControlMap.SliderFormat: returns {CoreLog.Shown(sliderFormat)} (line 80)");
            }

            return sliderFormat;
        }
    }

    private static bool TryParseFinite(string s, out double d)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.TryParseFinite", CoreLog.Brief,
                $"ConfigControlMap.TryParseFinite(s={CoreLog.Shown(s)})");
        }

        bool result = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) &&
                      !double.IsInfinity(d);

        if (CoreLog.IsOn())
        {
            ModLog.Every("ConfigControlMap.TryParseFinite:returns", CoreLog.Brief,
                $"ConfigControlMap.TryParseFinite: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     Reads the text a player typed as a number of `valueType` (a dot or a comma as decimal sign, spaces around
    ///     ignored). Null when it is not a finite number of that type; a whole-number type rejects a fraction and a
    ///     value outside its range.
    /// </summary>
    internal static object Parse(Type valueType, string text)
    {
        if (CoreLog.Due("ConfigControlMap.Parse", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Parse", CoreLog.Brief,
                $"ConfigControlMap.Parse(valueType={CoreLog.Shown(valueType)}, text={CoreLog.Shown(text)})");
        }

        if (!IsNumber(valueType) || text == null)
        {
            if (CoreLog.Due("ConfigControlMap.Parse:90", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Parse:90", CoreLog.Brief,
                    "ConfigControlMap.Parse: returns null (line 90)");
            }

            return null;
        }

        string s = text.Trim().Replace(',', '.');
        if (IsWhole(valueType))
        {
            object parseWhole = ParseWhole(valueType, s);
            if (CoreLog.Due("ConfigControlMap.Parse:92", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Parse:92", CoreLog.Brief,
                    $"ConfigControlMap.Parse: returns {CoreLog.Shown(parseWhole)} (line 92)");
            }

            return parseWhole;
        }

        double d;
        if (!TryParseFinite(s, out d))
        {
            if (CoreLog.Due("ConfigControlMap.Parse:94", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Parse:94", CoreLog.Brief,
                    "ConfigControlMap.Parse: returns null (line 94)");
            }

            return null;
        }

        {
            object parseFloating = ParseFloating(valueType, d);
            if (CoreLog.Due("ConfigControlMap.Parse:95", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Parse:95", CoreLog.Brief,
                    $"ConfigControlMap.Parse: returns {CoreLog.Shown(parseFloating)} (line 95)");
            }

            return parseFloating;
        }
    }

    // a float that does not fit is no value (null); a double always is
    private static object ParseFloating(Type valueType, double d)
    {
        object result = d;
        if (valueType == typeof(float))
        {
            result = Math.Abs(d) > float.MaxValue ? null : (float)d;
        }

        if (CoreLog.Due("ConfigControlMap.ParseFloating", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.ParseFloating", CoreLog.Brief,
                $"ConfigControlMap.ParseFloating: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     `value` limited to min..max (the entry's range) and turned into `valueType`; whole-number types round to the
    ///     nearest integer.
    /// </summary>
    internal static object Clamp(Type valueType, double value, double min, double max)
    {
        if (CoreLog.Due("ConfigControlMap.Clamp", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Clamp", CoreLog.Brief,
                $"ConfigControlMap.Clamp(valueType={CoreLog.Shown(valueType)}, value={CoreLog.Shown(value)}, " +
                $"min={CoreLog.Shown(min)}, max={CoreLog.Shown(max)})");
        }

        double d = Math.Max(min, Math.Min(max, value));
        if (valueType == typeof(int))
        {
            int clamp = (int)Math.Round(d);
            if (CoreLog.Due("ConfigControlMap.Clamp:104", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Clamp:104", CoreLog.Brief,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(clamp)} (line 104)");
            }

            return clamp;
        }

        if (valueType == typeof(long))
        {
            long clampResult = (long)Math.Round(d);
            if (CoreLog.Due("ConfigControlMap.Clamp:105", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Clamp:105", CoreLog.Brief,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(clampResult)} (line 105)");
            }

            return clampResult;
        }

        if (valueType == typeof(float))
        {
            float clampValue = (float)d;
            if (CoreLog.Due("ConfigControlMap.Clamp:106", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Clamp:106", CoreLog.Brief,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(clampValue)} (line 106)");
            }

            return clampValue;
        }

        {
            double dResult = d;
            if (CoreLog.Due("ConfigControlMap.Clamp:107", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Clamp:107", CoreLog.Brief,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(dResult)} (line 107)");
            }

            return dResult;
        }
    }

    /// <summary>True when a tag says Browsable = false: the entry is not shown on the page.</summary>
    internal static bool IsHidden(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsHidden", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.IsHidden", CoreLog.Brief,
                $"ConfigControlMap.IsHidden(tags={CoreLog.Shown(tags)})");
        }

        {
            bool isHidden = Flag(tags, BrowsableName) == false;
            if (CoreLog.Due("ConfigControlMap.IsHidden:114", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.IsHidden:114", CoreLog.Brief,
                    $"ConfigControlMap.IsHidden: returns {CoreLog.Shown(isHidden)} (line 114)");
            }

            return isHidden;
        }
    }

    /// <summary>True when a tag says IsAdminOnly = true: only an admin (or the host) may change the entry.</summary>
    internal static bool IsAdminOnly(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsAdminOnly", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.IsAdminOnly", CoreLog.Brief,
                $"ConfigControlMap.IsAdminOnly(tags={CoreLog.Shown(tags)})");
        }

        {
            bool isAdminOnly = Flag(tags, AdminOnlyName) == true;
            if (CoreLog.Due("ConfigControlMap.IsAdminOnly:121", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.IsAdminOnly:121", CoreLog.Brief,
                    $"ConfigControlMap.IsAdminOnly: returns {CoreLog.Shown(isAdminOnly)} (line 121)");
            }

            return isAdminOnly;
        }
    }

    /// <summary>
    ///     True when a tag says ReadOnly = true. ServerSync (the library most server-synced mods carry) sets and keeps
    ///     this flag itself: true on a client that may not change the server's values, false for an admin, the host and
    ///     single player. So a synced entry is editable on the page exactly when ServerSync lets this player change it.
    /// </summary>
    internal static bool IsReadOnly(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsReadOnly", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.IsReadOnly", CoreLog.Brief,
                $"ConfigControlMap.IsReadOnly(tags={CoreLog.Shown(tags)})");
        }

        {
            bool isReadOnly = Flag(tags, ReadOnlyName) == true;
            if (CoreLog.Due("ConfigControlMap.IsReadOnly:132", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.IsReadOnly:132", CoreLog.Brief,
                    $"ConfigControlMap.IsReadOnly: returns {CoreLog.Shown(isReadOnly)} (line 132)");
            }

            return isReadOnly;
        }
    }

    private static bool IsWhole(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.IsWhole", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.IsWhole", CoreLog.Brief,
                $"ConfigControlMap.IsWhole(valueType={CoreLog.Shown(valueType)})");
        }

        {
            bool isWhole = valueType == typeof(int) || valueType == typeof(long);
            if (CoreLog.Due("ConfigControlMap.IsWhole:162", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.IsWhole:162", CoreLog.Brief,
                    $"ConfigControlMap.IsWhole: returns {CoreLog.Shown(isWhole)} (line 162)");
            }

            return isWhole;
        }
    }

    private static object ParseWhole(Type valueType, string s)
    {
        if (CoreLog.Due("ConfigControlMap.ParseWhole", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.ParseWhole", CoreLog.Brief,
                $"ConfigControlMap.ParseWhole(valueType={CoreLog.Shown(valueType)}, s={CoreLog.Shown(s)})");
        }

        long n;
        if (!long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n))
        {
            if (CoreLog.Due("ConfigControlMap.ParseWhole:169", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:169", CoreLog.Brief,
                    "ConfigControlMap.ParseWhole: returns null (line 169)");
            }

            return null;
        }

        if (valueType == typeof(long))
        {
            long parseWhole = n;
            if (CoreLog.Due("ConfigControlMap.ParseWhole:170", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:170", CoreLog.Brief,
                    $"ConfigControlMap.ParseWhole: returns {CoreLog.Shown(parseWhole)} (line 170)");
            }

            return parseWhole;
        }

        {
            object parseWholeResult = n < int.MinValue || n > int.MaxValue ? null : (int)n;
            if (CoreLog.Due("ConfigControlMap.ParseWhole:171", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:171", CoreLog.Brief,
                    $"ConfigControlMap.ParseWhole: returns {CoreLog.Shown(parseWholeResult)} (line 171)");
            }

            return parseWholeResult;
        }
    }
}
