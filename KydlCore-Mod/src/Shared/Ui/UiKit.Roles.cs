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

        switch (role)
        {
            case TextRole.Section:
            case TextRole.SectionMuted:
            {
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(SectionSize)} (line 224)");
                }

                return SectionSize;
            }
            case TextRole.Name:
            {
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(NameSize)} (line 225)");
                }

                return NameSize;
            }
            case TextRole.Button:
            {
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(ButtonSize)} (line 226)");
                }

                return ButtonSize;
            }
            case TextRole.Small:
            case TextRole.SmallNote:
            {
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(SmallSize)} (line 227)");
                }

                return SmallSize;
            }
            case TextRole.Chip:
            {
                const int chipSize = ChipSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(chipSize)} (line 228)");
                }

                return chipSize;
            }
            default:
            {
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(FontSize)} (line 229)");
                }

                return FontSize;
            }
        }
    }

    /// <summary>The text colour of a role.</summary>
    public static Color ColorOf(TextRole role)
    {
        if (UiLog.On)
        {
            UiLog.Verbose($"UiKit.ColorOf(role={UiLog.Shown(role)})");
        }

        switch (role)
        {
            case TextRole.Name:
            {
                Color nameColor = NameColor;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(nameColor)} (line 239)");
                }

                return nameColor;
            }
            case TextRole.Value:
            case TextRole.Section:
            {
                Color valueColor = ValueColor;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(valueColor)} (line 240)");
                }

                return valueColor;
            }
            case TextRole.Note:
            case TextRole.SmallNote:
            case TextRole.SectionMuted:
            {
                Color textDim = TextDim;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(textDim)} (line 241)");
                }

                return textDim;
            }
            case TextRole.Good:
            {
                Color good = Good;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(good)} (line 242)");
                }

                return good;
            }
            case TextRole.Bad:
            {
                Color bad = Bad;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(bad)} (line 243)");
                }

                return bad;
            }
            default:
            {
                Color colorOf = Text;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(colorOf)} (line 244)");
                }

                return colorOf;
            }
        }
    }
}
