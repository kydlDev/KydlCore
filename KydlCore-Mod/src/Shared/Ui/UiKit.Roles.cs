// UiKit.Roles.cs - The text size of a role, in px at the 1080p reference

using UnityEngine;

namespace KydlCore.Ui;

public static partial class UiKit
{
    /// <summary>The text size of a role, in px at the 1080p reference.</summary>
    public static int SizeOf(TextRole role)
    {
        if (UiLog.On)
        {
            UiLog.Verbose($"UiKit.SizeOf(role={UiLog.Shown(role)})");
        }

        int size = SizeOfRole(role);
        if (UiLog.On)
        {
            UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(size)}");
        }

        return size;
    }

    private static int SizeOfRole(TextRole role)
        => role is TextRole.Section or TextRole.SectionMuted ? SectionSize
            : role == TextRole.Name ? NameSize
            : role == TextRole.Button ? ButtonSize
            : role is TextRole.Small or TextRole.SmallNote ? SmallSize
            : role == TextRole.Chip ? ChipSize
            : FontSize;

    /// <summary>The text colour of a role.</summary>
    public static Color ColorOf(TextRole role)
    {
        if (UiLog.On)
        {
            UiLog.Verbose($"UiKit.ColorOf(role={UiLog.Shown(role)})");
        }

        Color color = ColorOfRole(role);
        if (UiLog.On)
        {
            UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(color)}");
        }

        return color;
    }

    private static Color ColorOfRole(TextRole role)
        => role == TextRole.Name ? NameColor
            : role is TextRole.Value or TextRole.Section ? ValueColor
            : role is TextRole.Note or TextRole.SmallNote or TextRole.SectionMuted ? TextDim
            : role == TextRole.Good ? Good
            : role == TextRole.Bad ? Bad
            : Text;
}
