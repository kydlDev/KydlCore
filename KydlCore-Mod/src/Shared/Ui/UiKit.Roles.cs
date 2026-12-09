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
                int returnedAt224 = SectionSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt224)} (line 224)");
                }

                return returnedAt224;
            }
            case TextRole.Name:
            {
                int returnedAt225 = NameSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt225)} (line 225)");
                }

                return returnedAt225;
            }
            case TextRole.Button:
            {
                int returnedAt226 = ButtonSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt226)} (line 226)");
                }

                return returnedAt226;
            }
            case TextRole.Small:
            case TextRole.SmallNote:
            {
                int returnedAt227 = SmallSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt227)} (line 227)");
                }

                return returnedAt227;
            }
            case TextRole.Chip:
            {
                int returnedAt228 = ChipSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt228)} (line 228)");
                }

                return returnedAt228;
            }
            default:
            {
                int returnedAt229 = FontSize;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.SizeOf: returns {UiLog.Shown(returnedAt229)} (line 229)");
                }

                return returnedAt229;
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
                Color returnedAt239 = NameColor;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt239)} (line 239)");
                }

                return returnedAt239;
            }
            case TextRole.Value:
            case TextRole.Section:
            {
                Color returnedAt240 = ValueColor;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt240)} (line 240)");
                }

                return returnedAt240;
            }
            case TextRole.Note:
            case TextRole.SmallNote:
            case TextRole.SectionMuted:
            {
                Color returnedAt241 = TextDim;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt241)} (line 241)");
                }

                return returnedAt241;
            }
            case TextRole.Good:
            {
                Color returnedAt242 = Good;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt242)} (line 242)");
                }

                return returnedAt242;
            }
            case TextRole.Bad:
            {
                Color returnedAt243 = Bad;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt243)} (line 243)");
                }

                return returnedAt243;
            }
            default:
            {
                Color returnedAt244 = Text;
                if (UiLog.On)
                {
                    UiLog.Verbose($"UiKit.ColorOf: returns {UiLog.Shown(returnedAt244)} (line 244)");
                }

                return returnedAt244;
            }
        }
    }
}
