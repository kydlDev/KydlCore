// ConfigControlMap.Tags.cs - The first tag member called `name` (public or not, field or property) of type bool / bool?; null when no tag h

using System;
using System.Collections.Generic;
using System.Reflection;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

internal static partial class ConfigControlMap
{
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
                bool? flag = v;
                if (CoreLog.Due("ConfigControlMap.Flag:143", 2d))
                {
                    ModLog.Every("ConfigControlMap.Flag:143", 2d,
                        $"ConfigControlMap.Flag: returns {CoreLog.Shown(flag)} (line 143)");
                }

                return flag;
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
            bool? memberFlag = f.GetValue(tag) as bool?;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:154", 2d))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:154", 2d,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(memberFlag)} (line 154)");
            }

            return memberFlag;
        }

        PropertyInfo p = t.GetProperty(name, all);
        {
            bool? memberFlagResult =
                p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(tag, null) as bool? : null;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:156", 2d))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:156", 2d,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(memberFlagResult)} (line 156)");
            }

            return memberFlagResult;
        }
    }
}
