// KyPage.cs - T-098 (user 2026-10-31: "mods inform KydlCore about what they want displayed, and Core displays it based on it

using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Contracts;

/// <summary>
///     T-098 (user 2026-10-31: "mods inform KydlCore about what they want displayed, and Core displays it based on its
///     settings"): what a mod wants a hub tab to SHOW, as plain data. A mod builds a page (sections of rows) and hands
///     it to <see cref="KyHub.AddPage" />; KydlCore builds the elements with its own theme and its own text size. A
///     page has no font, colour or size at all - the mod cannot set one. The page builder is called again every few
///     seconds; a page whose <see cref="State" /> text equals the one on screen is NOT rebuilt (no flicker, an open
///     drop-down stays open), a different State replaces the content.
/// </summary>
public sealed class KyPage
{
    private const string LogKyPageKyPage28 = "KyPage.KyPage:28";
    private const string LogKyPageKyPage = "KyPage.KyPage";

    // read-only from outside (user 2026-11-24): a mod adds sections only through Section(...)
    private readonly List<KySection> _sections = new();

    /// <summary>
    ///     A text that changes exactly when something SHOWN changes (e.g. the values joined). Empty = rebuilt on every
    ///     refresh.
    /// </summary>
    public string State = "";

    /// <summary>A new, empty page.</summary>
    public KyPage()
    {
        ModLog.Every(LogKyPageKyPage28, CoreLog.Brief, LogKyPageKyPage);
    }

    /// <summary>The sections, top to bottom.</summary>
    public IReadOnlyList<KySection> Sections => _sections;

    /// <summary>Adds a section with a heading (empty title = no heading) and returns it to add rows to.</summary>
    public KySection Section(string title)
    {
        if (CoreLog.On)
        {
            ModLog.Verbose($"KyPage.Section(title={CoreLog.Shown(title)})");
        }

        var s = new KySection(title);
        _sections.Add(s);
        {
            KySection sectionResult = s;
            if (CoreLog.On)
            {
                ModLog.Verbose($"KyPage.Section: returns {CoreLog.Shown(sectionResult)} (line 34)");
            }

            return sectionResult;
        }
    }
}
