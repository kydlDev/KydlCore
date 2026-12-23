// WebhookCover.cs - when the address in a webhook box is hidden and when its eye is there

using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     Whoever has a webhook's address can post in that Discord channel, and players show their F6 page in videos and
///     pictures. So a filled box is hidden until the player opens the eye (user 2026-12-23). An empty box has no eye,
///     and a box is never hidden while the player types in it.
/// </summary>
internal sealed class WebhookCover
{
    internal bool HasText { get; set; }

    internal bool Typing { get; set; }

    internal bool Opened { get; private set; }

    internal bool Hidden => HasText && !Opened && !Typing;

    internal bool EyeShown => HasText && (Opened || !Typing);

    /// <summary>A click on the eye. Expected outcome: true when the address can be read now.</summary>
    internal bool Toggle()
    {
        Opened = !Opened;
        ModLog.Verbose($"WebhookCover.Toggle: has text {HasText}, returns {Opened}");
        return Opened;
    }

    /// <summary>The state in one word: empty, hidden or shown.</summary>
    internal string Describe()
    {
        string filled = Hidden ? "hidden" : "shown";
        string state = HasText ? filled : "empty";
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"WebhookCover.Describe: returns {state}");
        }

        return state;
    }
}
