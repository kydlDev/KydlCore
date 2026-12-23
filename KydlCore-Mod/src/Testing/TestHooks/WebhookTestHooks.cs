// WebhookTestHooks.cs - a lab mod with webhook settings, so the suite can see the eye without a real address

using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Presentation.Hub.Pages;
using UnityEngine.UIElements;

namespace KydlCore.Testing.TestHooks;

/// <summary>Hooks for the webhook boxes of the F6 settings page (user 2026-12-23).</summary>
internal static class WebhookTestHooks
{
    private const string LabGuid = "com.kydldev.KydlCoreLab";
    private const string Tab = "webhooks";
    private const string Section = "Webhooks";
    private const string Fake =
        "https://discord.com/api/webhooks/000000000000000000/THIS-IS-A-TEST-AND-NOT-A-REAL-ADDRESS";

    private static ConfigFile _config;

    /// <summary>Opens the hub on a lab page with two filled webhook settings, an empty one and a plain text.</summary>
    [TestHook("kc.webhookLabOpen")]
    private static string LabOpen()
    {
        _config = new ConfigFile(Path.Combine(Paths.CachePath, "KydlCore", "webhook-lab.cfg"), false)
        {
            SaveOnConfigSet = false
        };
        _config.Bind(Section, "Server - Webhook URL", Fake, "A filled webhook: hidden, with an eye.");
        _config.Bind(Section, "Server - HUD And Player Hidden Webhook URL", Fake, "The longest name of a webhook.");
        _config.Bind(Section, "Server - Empty Webhook URL", "", "An empty webhook: no eye.");
        _config.Bind(Section, "Server - Webhook Username", "Lab", "A plain text: no eye.");
        KyHub.Model.AddMod(LabGuid, "KydlCore Lab");
        KyHub.AddTab(LabGuid, Tab, "Webhooks", () => KyHub.ConfigEntries(_config));
        KyHub.Open(LabGuid, Tab);
        return States();
    }

    /// <summary>The states of the webhook boxes on screen from top to bottom: empty, hidden or shown.</summary>
    [TestHook("kc.webhookStates")]
    private static string States()
    {
        string states = string.Join(", ", Fields().Select(f => f.State));
        ModLog.Verbose($"WebhookTestHooks.States: returns {states}");
        return states;
    }

    /// <summary>Clicks the eye of the nth box (from 0). Returns all states.</summary>
    [TestHook("kc.webhookEye")]
    private static string Eye(int nth)
    {
        Fields()[nth].Toggle();
        return States();
    }

    /// <summary>Puts a text into the nth box. Returns all states and whether the setting has the text now.</summary>
    [TestHook("kc.webhookType")]
    private static string Type(int nth, string text)
    {
        Fields()[nth].Type(text);
        bool saved = _config.Keys.Any(k => (string)_config[k].BoxedValue == text);
        return $"{States()}; saved {saved}";
    }

    /// <summary>Closes the hub and removes the lab page. Returns "clean".</summary>
    [TestHook("kc.webhookLabClose")]
    private static string LabClose()
    {
        KyHub.Close();
        KyHub.RemoveTab(LabGuid, Tab);
        KyHub.Model.RemoveMod(LabGuid);
        _config = null;
        return KyHub.HasTab(LabGuid, Tab) ? "the lab page is still there" : "clean";
    }

    private static WebhookField[] Fields()
    {
        WebhookField[] fields = HubHost.ViewRoot == null
            ? System.Array.Empty<WebhookField>()
            : HubHost.ViewRoot.Query<WebhookField>().ToList().ToArray();
        ModLog.Verbose($"WebhookTestHooks.Fields: returns {fields.Length}");
        return fields;
    }
}
