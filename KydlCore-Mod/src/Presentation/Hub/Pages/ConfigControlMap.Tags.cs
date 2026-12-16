// ConfigControlMap.Tags.cs - The first tag member called `name` (public or not, field or property) of type bool /
// bool?; null when no tag h

using System;
using System.Collections.Generic;
using System.Reflection;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

internal static partial class ConfigControlMap
{
    private const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                             BindingFlags.FlattenHierarchy;

    /// <summary>
    ///     The first tag member called `name` (public or not, field or property) of type bool / bool?; null when no tag
    ///     has one or it is null.
    /// </summary>
    private static bool? Flag(IEnumerable<object> tags, string name)
    {
        if (CoreLog.Due("ConfigControlMap.Flag", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.Flag", CoreLog.Brief,
                $"ConfigControlMap.Flag(tags={CoreLog.Shown(tags)}, name={CoreLog.Shown(name)})");
        }

        if (tags == null)
        {
            if (CoreLog.Due("ConfigControlMap.Flag:139", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Flag:139", CoreLog.Brief,
                    "ConfigControlMap.Flag: returns null (line 139)");
            }

            return null;
        }

        foreach (object tag in tags)
        {
            bool? v = tag == null ? null : MemberFlag(tag, name);
            if (v.HasValue)
            {
                bool? flag = v;
                if (CoreLog.Due("ConfigControlMap.Flag:143", CoreLog.Brief))
                {
                    ModLog.Every("ConfigControlMap.Flag:143", CoreLog.Brief,
                        $"ConfigControlMap.Flag: returns {CoreLog.Shown(flag)} (line 143)");
                }

                return flag;
            }
        }

        {
            if (CoreLog.Due("ConfigControlMap.Flag:145", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.Flag:145", CoreLog.Brief,
                    "ConfigControlMap.Flag: returns null (line 145)");
            }

            return null;
        }
    }

    private static bool? MemberFlag(object tag, string name)
    {
        if (CoreLog.Due("ConfigControlMap.MemberFlag", CoreLog.Brief))
        {
            ModLog.Every("ConfigControlMap.MemberFlag", CoreLog.Brief,
                $"ConfigControlMap.MemberFlag(tag={CoreLog.Shown(tag)}, name={CoreLog.Shown(name)})");
        }

        Type t = tag.GetType();
        // plain reflection, not AccessTools: AccessTools writes a HarmonyX warning for every member that is missing,
        // and most tags (the mods' own attribute classes, KydlCore's synced entries) lack most of these names
        FieldInfo f = t.GetField(name, MemberFlags);
        if (f != null)
        {
            bool? memberFlag = f.GetValue(tag) as bool?;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:154", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:154", CoreLog.Brief,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(memberFlag)} (line 154)");
            }

            return memberFlag;
        }

        PropertyInfo p = t.GetProperty(name, MemberFlags);
        {
            bool? memberFlagResult =
                p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(tag, null) as bool? : null;
            if (CoreLog.Due("ConfigControlMap.MemberFlag:156", CoreLog.Brief))
            {
                ModLog.Every("ConfigControlMap.MemberFlag:156", CoreLog.Brief,
                    $"ConfigControlMap.MemberFlag: returns {CoreLog.Shown(memberFlagResult)} (line 156)");
            }

            return memberFlagResult;
        }
    }
}
