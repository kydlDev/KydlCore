// WebhookCoverTests.cs - which settings are webhook addresses, when they are hidden, and the strip that covers them

using System;
using System.Globalization;
using System.Reflection;

namespace KydlCore.Tests.Unit;

/// <summary>
///     The rules of the webhook boxes on the F6 settings page (user 2026-12-23), reached in the built DLL.
/// </summary>
[TestFixture]
public class WebhookCoverTests
{
    private const string Pages = "KydlCore.Presentation.Hub.Pages.";

    private static object Static(string type, string method, params object[] args)
    {
        return ModAssembly.Type(Pages + type).GetMethod(method, ModAssembly.AllMembers).Invoke(null, args);
    }

    private static float Alpha(int x, int y)
    {
        return (float)Static("BlurStrip", "Alpha", x, y);
    }

    [TestCase("Server - Webhook URL", "", true)]
    [TestCase("server - hud hidden WEBHOOK url", null, true)]
    [TestCase("Address", "https://discord.com/API/webhooks/1/abc", true)]
    [TestCase("Server - Webhook Username", "Relay", false)]
    [TestCase("Server - Use Discord Webhook Name", "", false)]
    [TestCase("Server - Arrival Avatar URL", "https://example.com/a.png", false)]
    [TestCase(null, null, false)]
    public void IsWebhook_ByNameOrByAddress(string key, string text, bool expected)
    {
        Assert.That(Static("ConfigControlMap", "IsWebhook", key, text), Is.EqualTo(expected));
    }

    [TestCase(false, false, 0, false, false, "empty")]
    [TestCase(false, true, 0, false, false, "empty")]
    [TestCase(false, false, 1, false, false, "empty")]
    [TestCase(true, false, 0, true, true, "hidden")]
    [TestCase(true, true, 0, false, false, "shown")]
    [TestCase(true, false, 1, false, true, "shown")]
    [TestCase(true, true, 1, false, true, "shown")]
    [TestCase(true, false, 2, true, true, "hidden")]
    public void Cover_HidesAFilledBoxUntilTheEyeIsClicked(bool text, bool typing, int clicks, bool hidden, bool eye,
        string state)
    {
        Type type = ModAssembly.Type(Pages + "WebhookCover");
        object cover = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic |
                                                      BindingFlags.Public, null, null, CultureInfo.InvariantCulture);
        type.GetProperty("HasText", ModAssembly.AllMembers).SetValue(cover, text);
        type.GetProperty("Typing", ModAssembly.AllMembers).SetValue(cover, typing);
        for (int i = 0; i < clicks; i++)
        {
            object opened = type.GetMethod("Toggle", ModAssembly.AllMembers).Invoke(cover, null);
            Assert.That(opened, Is.EqualTo(i % 2 == 0));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(type.GetProperty("Hidden", ModAssembly.AllMembers).GetValue(cover), Is.EqualTo(hidden));
            Assert.That(type.GetProperty("EyeShown", ModAssembly.AllMembers).GetValue(cover), Is.EqualTo(eye));
            Assert.That(type.GetMethod("Describe", ModAssembly.AllMembers).Invoke(cover, null), Is.EqualTo(state));
        }
    }

    [Test]
    public void Strip_IsStrongOnTheLineAndFadesToTheEdges()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Alpha(2, 7), Is.EqualTo(Alpha(2, 8)).Within(1e-4f), "the line is in the middle");
            Assert.That(Alpha(2, 0), Is.LessThan(0.05f), "nothing at the upper edge");
            Assert.That(Alpha(2, 15), Is.LessThan(0.05f), "nothing at the lower edge");
            Assert.That(Alpha(7, 7), Is.GreaterThan(0.6f), "a letter");
            Assert.That(Alpha(42, 7), Is.LessThan(0.5f), "the gap between two words");
        }
    }

    [Test]
    public void Strip_StaysBetweenZeroAndOne()
    {
        for (int i = 0; i < 200 * 16; i++)
        {
            Assert.That(Alpha(i % 200, i / 200), Is.InRange(0f, 1f));
        }
    }
}
