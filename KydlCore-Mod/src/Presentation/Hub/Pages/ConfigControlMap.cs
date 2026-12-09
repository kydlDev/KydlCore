using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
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
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
internal static class ConfigControlMap
{
    private const string BrowsableName = "Browsable",
        AdminOnlyName = "IsAdminOnly",
        ReadOnlyName = "ReadOnly",
        ColorTypeName = "UnityEngine.Color";

    private const string KeyCodeTypeName = "UnityEngine.KeyCode",
        ShortcutTypeName = "BepInEx.Configuration.KeyboardShortcut";

    /// <summary>
    ///     The control for a value type. `hasRange` = the entry has an AcceptableValueRange, `hasList` = an
    ///     AcceptableValueList.
    /// </summary>
    public static ControlKind Classify(Type valueType, bool hasRange, bool hasList)
    {
        if (CoreLog.Due("ConfigControlMap.Classify", 2d))
        {
            ModLog.Every("ConfigControlMap.Classify", 2d,
                $"ConfigControlMap.Classify(valueType={CoreLog.Shown(valueType)}, " +
                $"hasRange={CoreLog.Shown(hasRange)}, hasList={CoreLog.Shown(hasList)})");
        }

        ControlKind kind = KindOf(valueType, hasRange, hasList);
        if (CoreLog.Due("ConfigControlMap.Classify:kind", 2d))
        {
            ModLog.Every("ConfigControlMap.Classify:kind", 2d,
                $"ConfigControlMap.Classify: returns {CoreLog.Shown(kind)}");
        }

        return kind;
    }

    // before the enums a key is pressed, not picked from ~300 names
    private static ControlKind KindOf(Type t, bool hasRange, bool hasList)
    {
        ModLog.Every("ConfigControlMap.KindOf:90", 2d, "ConfigControlMap.KindOf");
        return t switch
        {
            null => ControlKind.Unsupported,
            _ when t == typeof(bool) => ControlKind.Toggle,
            _ when t.FullName == KeyCodeTypeName => ControlKind.Key,
            _ when t.FullName == ShortcutTypeName => ControlKind.Shortcut,
            _ when t.IsEnum => ControlKind.Dropdown,
            _ when t == typeof(string) => hasList ? ControlKind.Dropdown : ControlKind.Text,
            _ when t == typeof(long) => ControlKind.Number,
            _ when t == typeof(int) || t == typeof(float) || t == typeof(double) => hasRange
                ? ControlKind.Slider
                : ControlKind.Number,
            _ when t.FullName == ColorTypeName => ControlKind.Color,
            _ => ControlKind.Unsupported
        };
    }

    /// <summary>True for the number types of the page: int, long, float, double.</summary>
    public static bool IsNumber(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.IsNumber", 2d))
        {
            ModLog.Every("ConfigControlMap.IsNumber", 2d,
                $"ConfigControlMap.IsNumber(valueType={CoreLog.Shown(valueType)})");
        }

        {
            bool returnedAt64 = valueType == typeof(int) || valueType == typeof(long) || valueType == typeof(float) ||
                                valueType == typeof(double);
            if (CoreLog.Due("ConfigControlMap.IsNumber:64", 2d))
            {
                ModLog.Every("ConfigControlMap.IsNumber:64", 2d,
                    $"ConfigControlMap.IsNumber: returns {CoreLog.Shown(returnedAt64)} (line 64)");
            }

            return returnedAt64;
        }
    }

    /// <summary>
    ///     The text of a number as the page shows it: whole numbers plain, fractions with at most 2 decimals, always
    ///     with a dot.
    /// </summary>
    public static string Format(Type valueType, object value)
    {
        if (CoreLog.Due("ConfigControlMap.Format", 2d))
        {
            ModLog.Every("ConfigControlMap.Format", 2d,
                $"ConfigControlMap.Format(valueType={CoreLog.Shown(valueType)}, value={CoreLog.Shown(value)})");
        }

        if (value == null || !IsNumber(valueType))
        {
            string returnedAt71 = value == null ? "" : value.ToString();
            if (CoreLog.Due("ConfigControlMap.Format:71", 2d))
            {
                ModLog.Every("ConfigControlMap.Format:71", 2d,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(returnedAt71)} (line 71)");
            }

            return returnedAt71;
        }

        if (IsWhole(valueType))
        {
            string returnedAt72 = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (CoreLog.Due("ConfigControlMap.Format:72", 2d))
            {
                ModLog.Every("ConfigControlMap.Format:72", 2d,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(returnedAt72)} (line 72)");
            }

            return returnedAt72;
        } // not through double: a long keeps every digit

        {
            string returnedAt73 = Convert.ToDouble(value, CultureInfo.InvariantCulture)
                .ToString("0.##", CultureInfo.InvariantCulture);
            if (CoreLog.Due("ConfigControlMap.Format:73", 2d))
            {
                ModLog.Every("ConfigControlMap.Format:73", 2d,
                    $"ConfigControlMap.Format: returns {CoreLog.Shown(returnedAt73)} (line 73)");
            }

            return returnedAt73;
        }
    }

    /// <summary>The number format for a slider of this type ("0" for whole numbers, else "0.##").</summary>
    public static string SliderFormat(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.SliderFormat", 2d))
        {
            ModLog.Every("ConfigControlMap.SliderFormat", 2d,
                $"ConfigControlMap.SliderFormat(valueType={CoreLog.Shown(valueType)})");
        }

        {
            string returnedAt80 = IsWhole(valueType) ? "0" : "0.##";
            if (CoreLog.Due("ConfigControlMap.SliderFormat:80", 2d))
            {
                ModLog.Every("ConfigControlMap.SliderFormat:80", 2d,
                    $"ConfigControlMap.SliderFormat: returns {CoreLog.Shown(returnedAt80)} (line 80)");
            }

            return returnedAt80;
        }
    }

    /// <summary>
    ///     Reads the text a player typed as a number of `valueType` (a dot or a comma as decimal sign, spaces around
    ///     ignored). Null when it is not a finite number of that type; a whole-number type rejects a fraction and a
    ///     value outside its range.
    /// </summary>
    public static object Parse(Type valueType, string text)
    {
        if (CoreLog.Due("ConfigControlMap.Parse", 2d))
        {
            ModLog.Every("ConfigControlMap.Parse", 2d,
                $"ConfigControlMap.Parse(valueType={CoreLog.Shown(valueType)}, text={CoreLog.Shown(text)})");
        }

        if (!IsNumber(valueType) || text == null)
        {
            if (CoreLog.Due("ConfigControlMap.Parse:90", 2d))
            {
                ModLog.Every("ConfigControlMap.Parse:90", 2d, "ConfigControlMap.Parse: returns null (line 90)");
            }

            return null;
        }

        string s = text.Trim().Replace(',', '.');
        if (IsWhole(valueType))
        {
            object returnedAt92 = ParseWhole(valueType, s);
            if (CoreLog.Due("ConfigControlMap.Parse:92", 2d))
            {
                ModLog.Every("ConfigControlMap.Parse:92", 2d,
                    $"ConfigControlMap.Parse: returns {CoreLog.Shown(returnedAt92)} (line 92)");
            }

            return returnedAt92;
        }

        double d;
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || double.IsNaN(d) ||
            double.IsInfinity(d))
        {
            if (CoreLog.Due("ConfigControlMap.Parse:94", 2d))
            {
                ModLog.Every("ConfigControlMap.Parse:94", 2d, "ConfigControlMap.Parse: returns null (line 94)");
            }

            return null;
        }

        {
            object returnedAt95 = ParseFloating(valueType, d);
            if (CoreLog.Due("ConfigControlMap.Parse:95", 2d))
            {
                ModLog.Every("ConfigControlMap.Parse:95", 2d,
                    $"ConfigControlMap.Parse: returns {CoreLog.Shown(returnedAt95)} (line 95)");
            }

            return returnedAt95;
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

        if (CoreLog.Due("ConfigControlMap.ParseFloating", 2d))
        {
            ModLog.Every("ConfigControlMap.ParseFloating", 2d,
                $"ConfigControlMap.ParseFloating: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    /// <summary>
    ///     `value` limited to min..max (the entry's range) and turned into `valueType`; whole-number types round to the
    ///     nearest integer.
    /// </summary>
    public static object Clamp(Type valueType, double value, double min, double max)
    {
        if (CoreLog.Due("ConfigControlMap.Clamp", 2d))
        {
            ModLog.Every("ConfigControlMap.Clamp", 2d,
                $"ConfigControlMap.Clamp(valueType={CoreLog.Shown(valueType)}, value={CoreLog.Shown(value)}, " +
                $"min={CoreLog.Shown(min)}, max={CoreLog.Shown(max)})");
        }

        double d = Math.Max(min, Math.Min(max, value));
        if (valueType == typeof(int))
        {
            int returnedAt104 = (int)Math.Round(d);
            if (CoreLog.Due("ConfigControlMap.Clamp:104", 2d))
            {
                ModLog.Every("ConfigControlMap.Clamp:104", 2d,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(returnedAt104)} (line 104)");
            }

            return returnedAt104;
        }

        if (valueType == typeof(long))
        {
            long returnedAt105 = (long)Math.Round(d);
            if (CoreLog.Due("ConfigControlMap.Clamp:105", 2d))
            {
                ModLog.Every("ConfigControlMap.Clamp:105", 2d,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(returnedAt105)} (line 105)");
            }

            return returnedAt105;
        }

        if (valueType == typeof(float))
        {
            float returnedAt106 = (float)d;
            if (CoreLog.Due("ConfigControlMap.Clamp:106", 2d))
            {
                ModLog.Every("ConfigControlMap.Clamp:106", 2d,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(returnedAt106)} (line 106)");
            }

            return returnedAt106;
        }

        {
            double returnedAt107 = d;
            if (CoreLog.Due("ConfigControlMap.Clamp:107", 2d))
            {
                ModLog.Every("ConfigControlMap.Clamp:107", 2d,
                    $"ConfigControlMap.Clamp: returns {CoreLog.Shown(returnedAt107)} (line 107)");
            }

            return returnedAt107;
        }
    }

    /// <summary>True when a tag says Browsable = false: the entry is not shown on the page.</summary>
    public static bool IsHidden(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsHidden", 2d))
        {
            ModLog.Every("ConfigControlMap.IsHidden", 2d, $"ConfigControlMap.IsHidden(tags={CoreLog.Shown(tags)})");
        }

        {
            bool returnedAt114 = Flag(tags, BrowsableName) == false;
            if (CoreLog.Due("ConfigControlMap.IsHidden:114", 2d))
            {
                ModLog.Every("ConfigControlMap.IsHidden:114", 2d,
                    $"ConfigControlMap.IsHidden: returns {CoreLog.Shown(returnedAt114)} (line 114)");
            }

            return returnedAt114;
        }
    }

    /// <summary>True when a tag says IsAdminOnly = true: only an admin (or the host) may change the entry.</summary>
    public static bool IsAdminOnly(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsAdminOnly", 2d))
        {
            ModLog.Every("ConfigControlMap.IsAdminOnly", 2d,
                $"ConfigControlMap.IsAdminOnly(tags={CoreLog.Shown(tags)})");
        }

        {
            bool returnedAt121 = Flag(tags, AdminOnlyName) == true;
            if (CoreLog.Due("ConfigControlMap.IsAdminOnly:121", 2d))
            {
                ModLog.Every("ConfigControlMap.IsAdminOnly:121", 2d,
                    $"ConfigControlMap.IsAdminOnly: returns {CoreLog.Shown(returnedAt121)} (line 121)");
            }

            return returnedAt121;
        }
    }

    /// <summary>
    ///     True when a tag says ReadOnly = true. ServerSync (the library most server-synced mods carry) sets and keeps
    ///     this flag itself: true on a client that may not change the server's values, false for an admin, the host and
    ///     single player. So a synced entry is editable on the page exactly when ServerSync lets this player change it.
    /// </summary>
    public static bool IsReadOnly(IEnumerable<object> tags)
    {
        if (CoreLog.Due("ConfigControlMap.IsReadOnly", 2d))
        {
            ModLog.Every("ConfigControlMap.IsReadOnly", 2d, $"ConfigControlMap.IsReadOnly(tags={CoreLog.Shown(tags)})");
        }

        {
            bool returnedAt132 = Flag(tags, ReadOnlyName) == true;
            if (CoreLog.Due("ConfigControlMap.IsReadOnly:132", 2d))
            {
                ModLog.Every("ConfigControlMap.IsReadOnly:132", 2d,
                    $"ConfigControlMap.IsReadOnly: returns {CoreLog.Shown(returnedAt132)} (line 132)");
            }

            return returnedAt132;
        }
    }

    /// <summary>
    ///     The first tag member called `name` (public or not, field or property) of type bool / bool?; null when no tag
    ///     has one or it is null.
    /// </summary>
    private static bool? Flag(IEnumerable<object> tags, string name)
    {
        if (CoreLog.Due("ConfigControlMap.Flag", 2d))
        {
            ModLog.Every("ConfigControlMap.Flag", 2d,
                $"ConfigControlMap.Flag(tags={CoreLog.Shown(tags)}, name={CoreLog.Shown(name)})");
        }

        if (tags == null)
        {
            if (CoreLog.Due("ConfigControlMap.Flag:139", 2d))
            {
                ModLog.Every("ConfigControlMap.Flag:139", 2d, "ConfigControlMap.Flag: returns null (line 139)");
            }

            return null;
        }

        foreach (object tag in tags)
        {
            bool? v = tag == null ? null : MemberFlag(tag, name);
            if (v.HasValue)
            {
                bool? returnedAt143 = v;
                if (CoreLog.Due("ConfigControlMap.Flag:143", 2d))
                {
                    ModLog.Every("ConfigControlMap.Flag:143", 2d,
                        $"ConfigControlMap.Flag: returns {CoreLog.Shown(returnedAt143)} (line 143)");
                }

                return returnedAt143;
            }
        }

        {
            if (CoreLog.Due("ConfigControlMap.Flag:145", 2d))
            {
                ModLog.Every("ConfigControlMap.Flag:145", 2d, "ConfigControlMap.Flag: returns null (line 145)");
            }

            return null;
        }
    }

    private static bool? MemberFlag(object tag, string name)
    {
        if (CoreLog.Due("ConfigControlMap.MemberFlag", 2d))
        {
            ModLog.Every("ConfigControlMap.MemberFlag", 2d,
                $"ConfigControlMap.MemberFlag(tag={CoreLog.Shown(tag)}, name={CoreLog.Shown(name)})");
        }

        const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type t = tag.GetType();
        FieldInfo f = t.GetField(name, all);
        if (f != null)
        {
            bool? returnedAt154 = f.GetValue(tag) as bool?;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:154", 2d))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:154", 2d,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(returnedAt154)} (line 154)");
            }

            return returnedAt154;
        }

        PropertyInfo p = t.GetProperty(name, all);
        {
            bool? returnedAt156 =
                p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(tag, null) as bool? : null;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:156", 2d))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:156", 2d,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(returnedAt156)} (line 156)");
            }

            return returnedAt156;
        }
    }

    private static bool IsWhole(Type valueType)
    {
        if (CoreLog.Due("ConfigControlMap.IsWhole", 2d))
        {
            ModLog.Every("ConfigControlMap.IsWhole", 2d,
                $"ConfigControlMap.IsWhole(valueType={CoreLog.Shown(valueType)})");
        }

        {
            bool returnedAt162 = valueType == typeof(int) || valueType == typeof(long);
            if (CoreLog.Due("ConfigControlMap.IsWhole:162", 2d))
            {
                ModLog.Every("ConfigControlMap.IsWhole:162", 2d,
                    $"ConfigControlMap.IsWhole: returns {CoreLog.Shown(returnedAt162)} (line 162)");
            }

            return returnedAt162;
        }
    }

    private static object ParseWhole(Type valueType, string s)
    {
        if (CoreLog.Due("ConfigControlMap.ParseWhole", 2d))
        {
            ModLog.Every("ConfigControlMap.ParseWhole", 2d,
                $"ConfigControlMap.ParseWhole(valueType={CoreLog.Shown(valueType)}, s={CoreLog.Shown(s)})");
        }

        long n;
        if (!long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n))
        {
            if (CoreLog.Due("ConfigControlMap.ParseWhole:169", 2d))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:169", 2d,
                    "ConfigControlMap.ParseWhole: returns null (line 169)");
            }

            return null;
        }

        if (valueType == typeof(long))
        {
            long returnedAt170 = n;
            if (CoreLog.Due("ConfigControlMap.ParseWhole:170", 2d))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:170", 2d,
                    $"ConfigControlMap.ParseWhole: returns {CoreLog.Shown(returnedAt170)} (line 170)");
            }

            return returnedAt170;
        }

        {
            object returnedAt171 = n < int.MinValue || n > int.MaxValue ? null : (int)n;
            if (CoreLog.Due("ConfigControlMap.ParseWhole:171", 2d))
            {
                ModLog.Every("ConfigControlMap.ParseWhole:171", 2d,
                    $"ConfigControlMap.ParseWhole: returns {CoreLog.Shown(returnedAt171)} (line 171)");
            }

            return returnedAt171;
        }
    }
}
