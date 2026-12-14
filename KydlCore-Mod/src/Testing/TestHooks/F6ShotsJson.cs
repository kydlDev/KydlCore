// F6ShotsJson.cs - Release gate G24: the JSON the F6 shots write next to the pictures (split from F6ShotsTestHooks).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Features.Items.Contracts;

namespace KydlCore.Testing.TestHooks;

/// <summary>The manifest page entries, the expected-content file and the text helpers of the F6 shots.</summary>
internal static class F6ShotsJson
{
    internal static string PageJson(string mod, string tab, List<string> shots, List<string> texts)
    {
        string json = "{\"mod\":" + Q(mod) + ",\"tab\":" + Q(tab) + ",\"title\":" + Q(KyHub.Model.TabTitle(mod, tab)) +
                      ",\"shots\":[" + string.Join(",", shots.Select(Q).ToArray()) + "],\"texts\":[" +
                      string.Join(",", texts.Select(Q).ToArray()) + "]}";
        ModLog.Verbose($"F6ShotsJson.PageJson: returns {json.Length} chars");
        return json;
    }

    // What should be on screen: every config entry (section, key, description, current value) of every KydlDev mod
    // and every KY-Items entry (id, display name, owner).
    internal static string ExpectedJson()
    {
        var sb = new StringBuilder("{\"config\":[");
        var first = true;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values.Where(p => HubModelGuid(p.Metadata.GUID)))
        {
            if (info.Instance == null)
            {
                continue;
            }

            foreach (ConfigDefinition def in info.Instance.Config.Keys)
            {
                ConfigEntryBase entry = info.Instance.Config[def];
                sb.Append(first ? "" : ",").Append("{\"mod\":").Append(Q(info.Metadata.GUID))
                    .Append(",\"section\":").Append(Q(def.Section)).Append(",\"key\":").Append(Q(def.Key))
                    .Append(",\"description\":").Append(Q(entry.Description.Description))
                    .Append(",\"value\":").Append(Q(entry.GetSerializedValue())).Append('}');
                first = false;
            }
        }

        sb.Append("],\"items\":[");
        first = true;
        foreach (KyEntry e in KyItems.All)
        {
            sb.Append(first ? "" : ",").Append("{\"mod\":").Append(Q(e.ModGuid)).Append(",\"id\":").Append(Q(e.Id))
                .Append(",\"name\":").Append(Q(e.DisplayName)).Append(",\"kind\":").Append(Q(e.Kind.ToString()))
                .Append('}');
            first = false;
        }

        sb.Append("]}");
        ModLog.Verbose($"F6ShotsJson.ExpectedJson: returns {sb.Length} chars");
        return sb.ToString();
    }

    private static bool HubModelGuid(string guid)
    {
        bool hub = guid != null && guid.StartsWith("com.kydldev.", StringComparison.Ordinal);
        ModLog.Verbose($"F6ShotsJson.HubModelGuid({guid}): returns {hub}");
        return hub;
    }

    internal static string Safe(string s)
    {
        string safe = new string((s ?? "").Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_').ToArray());
        ModLog.Verbose($"F6ShotsJson.Safe: returns {safe}");
        return safe;
    }

    private static string Q(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s ?? "")
        {
            if (c == '"' || c == '\\')
            {
                sb.Append('\\').Append(c);
            }
            else if (c < ' ')
            {
                sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                sb.Append(c);
            }
        }

        string quoted = sb.Append('"').ToString();
        ModLog.Verbose($"F6ShotsJson.Q: returns {quoted.Length} chars");
        return quoted;
    }
}
