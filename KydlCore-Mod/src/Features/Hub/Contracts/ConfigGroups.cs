// ConfigGroups.cs - How the config sections of a mod become row-2 tabs of the KY hub (user, 2026-11-16: every category gets its ow

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     How the config sections of a mod become row-2 tabs of the KY hub (user, 2026-11-16: every category gets its own
///     tab, for every mod;
///     sections that belong together are one tab). A group is named by the part of the section name before " - ":
///     "Staff of Protection - Appearance", "Staff of Protection - Yourself" and "Staff of Protection - Player: Bjorn"
///     are the tab "Staff of Protection"; a section without " - " is its own tab. Order: "General" first, "DebugLog"
///     last, the others as the mod made them. Pure: no Unity / BepInEx types.
/// </summary>
internal static class ConfigGroups
{
    private const string LogGroupMove76 = "Group.Move:76";
    private const string LogGroupMoveReturnsLine76 = "Group.Move: returns (line 76)";

    internal const string Separator = " - ", First = "General", Last = "DebugLog";

    /// <summary>
    ///     The tab a section belongs to. Expected outcome: the text before the first " - ", or the whole name when
    ///     there is none (or nothing before it).
    /// </summary>
    internal static string NameOf(string section)
    {
        if (CoreLog.Due("Group.NameOf", CoreLog.Brief))
        {
            ModLog.Every("Group.NameOf", CoreLog.Brief, $"Group.NameOf(section={CoreLog.Shown(section)})");
        }

        if (string.IsNullOrEmpty(section))
        {
            string nameOf = section;
            if (CoreLog.Due("Group.NameOf:30", CoreLog.Brief))
            {
                ModLog.Every("Group.NameOf:30", CoreLog.Brief, $"Group.NameOf: returns {CoreLog.Shown(nameOf)} (line 30)");
            }

            return nameOf;
        }

        int cut = section.IndexOf(Separator, StringComparison.Ordinal);
        {
            string nameOfResult = cut > 0 ? section.Substring(0, cut) : section;
            if (CoreLog.Due("Group.NameOf:32", CoreLog.Brief))
            {
                ModLog.Every("Group.NameOf:32", CoreLog.Brief, $"Group.NameOf: returns {CoreLog.Shown(nameOfResult)} (line 32)");
            }

            return nameOfResult;
        }
    }

    /// <summary>
    ///     The tabs for the sections of a mod. Expected outcome: one group per name, each section once, "General" first
    ///     and
    ///     "DebugLog" last;
    ///     blank section names are left out; an empty list for no sections.
    /// </summary>
    internal static List<Group> Of(IEnumerable<string> sections)
    {
        if (CoreLog.Due("Group.Of", CoreLog.Brief))
        {
            ModLog.Every("Group.Of", CoreLog.Brief, $"Group.Of(sections={CoreLog.Shown(sections)})");
        }

        var groups = new List<Group>();
        if (sections == null)
        {
            List<Group> ofResult = groups;
            if (CoreLog.Due("Group.Of:43", CoreLog.Brief))
            {
                ModLog.Every("Group.Of:43", CoreLog.Brief, $"Group.Of: returns {CoreLog.Shown(ofResult)} (line 43)");
            }

            return ofResult;
        }

        foreach (string section in sections)
        {
            if (string.IsNullOrEmpty(section))
            {
                continue;
            }

            string name = NameOf(section);
            Group group = groups.Find(g => g.Name == name);
            if (group == null)
            {
                group = new Group(name);
                groups.Add(group);
            }

            if (!group.Sections.Contains(section))
            {
                group.Sections.Add(section);
            }
        }

        Move(groups, First, 0);
        Move(groups, Last, groups.Count - 1);
        {
            List<Group> groupsResult = groups;
            if (CoreLog.Due("Group.Of:55", CoreLog.Brief))
            {
                ModLog.Every("Group.Of:55", CoreLog.Brief, $"Group.Of: returns {CoreLog.Shown(groupsResult)} (line 55)");
            }

            return groupsResult;
        }
    }

    /// <summary>
    ///     The sections a tab draws as plain entries when a mod's own panel replaces some of them
    ///     (KyHub.SetGroupPanel). Expected outcome: the given sections in their order without the ones `replaced` says
    ///     yes to; all of them when `replaced` is null; an empty list for no sections.
    /// </summary>
    internal static List<string> Shown(IEnumerable<string> sections, Func<string, bool> replaced)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"Group.Shown(sections={CoreLog.Shown(sections)}, replaced={CoreLog.Shown(replaced)})");
        }

        var shown = new List<string>();
        if (sections == null)
        {
            List<string> shownResult = shown;
            if (CoreLog.On)
            {
                ModLog.Verbose($"Group.Shown: returns {CoreLog.Shown(shownResult)} (line 66)");
            }

            return shownResult;
        }

        foreach (string section in sections)
        {
            if (replaced == null || !replaced(section))
            {
                shown.Add(section);
            }
        }

        {
            List<string> shownValue = shown;
            if (CoreLog.On)
            {
                ModLog.Verbose($"Group.Shown: returns {CoreLog.Shown(shownValue)} (line 69)");
            }

            return shownValue;
        }
    }

    private static void Move(List<Group> groups, string name, int to)
    {
        if (CoreLog.Due("Group.Move", CoreLog.Brief))
        {
            ModLog.Every("Group.Move", CoreLog.Brief,
                $"Group.Move(groups={CoreLog.Shown(groups)}, name={CoreLog.Shown(name)}, to={CoreLog.Shown(to)})");
        }

        Group group = groups.Find(g => g.Name == name);
        if (group == null)
        {
            if (CoreLog.Due("Group.Move:76", CoreLog.Brief))
            {
                ModLog.Every(LogGroupMove76, CoreLog.Brief, LogGroupMoveReturnsLine76);
            }

            return;
        }

        groups.Remove(group);
        groups.Insert(Math.Min(to, groups.Count), group);
    }

    /// <summary>One tab: its name and the config sections it shows (in the mod's order).</summary>
    internal sealed class Group
    {
        private const string LogConfigGroupsGroup183 = "ConfigGroups.Group:183";
        private const string LogConfigGroupsGroup = "ConfigGroups.Group";

        internal Group(string name)
        {
            ModLog.Every(LogConfigGroupsGroup183, CoreLog.Brief, LogConfigGroupsGroup);
            Name = name;
        }

        internal string Name { get; }
        internal List<string> Sections { get; } = new();
    }
}
