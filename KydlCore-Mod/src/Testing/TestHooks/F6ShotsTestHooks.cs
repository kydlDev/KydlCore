// F6ShotsTestHooks.cs - Release gate G24 (user 2026-12-14): screenshots of the F6 hub, cropped to the hub window.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
using KydlCore.Features.Items.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace KydlCore.Testing.TestHooks;

/// <summary>
///     Release gate G24 (user 2026-12-14): for every KydlDev mod, every F6 hub tab is opened, scrolled from top to
///     bottom and photographed - only the hub window (cropped, so the pictures stay small and sharp) - and the texts
///     the hub shows are written next to the pictures, together with what SHOULD be shown (every config entry, every
///     KY-Items entry of the mod). An agent then looks at the pictures and runs f6-shots-check.ps1. Output goes to the
///     folder the suite gives: manifest.json (pictures, shown texts per page) and expected.json.
/// </summary>
internal static class F6ShotsTestHooks
{
    private const int LayoutFrames = 4;
    private const int MaxSteps = 40;
    private const int MaxWidth = 1600;
    private const float Overlap = 40f;
    private const string Idle = "idle";

    private static string _status = Idle;
    private static string _outDir = "";
    private static string _mod = "";

    /// <summary>
    ///     Starts the job: one picture per scroll step of every tab of the KydlDev mod `mod` (empty = every mod) into
    ///     `outDir` (empty = BepInEx\f6shots\&lt;mod&gt;). Expected outcome: "started" (poll kc.f6ShotsStatus until "done ...").
    /// </summary>
    [TestHook("kc.f6ShotsStart")]
    private static string Start(string outDir, string mod)
    {
        ModLog.Verbose($"F6ShotsTestHooks.Start(outDir={outDir}, mod={mod})");
        string result;
        if (_status.StartsWith("running", StringComparison.Ordinal) || Plugin.Instance == null)
        {
            result = "not started: " + (Plugin.Instance == null ? "no plugin" : _status);
        }
        else
        {
            _mod = mod ?? "";
            string folder = _mod.Length > 0 ? _mod : "all";
            _outDir = string.IsNullOrEmpty(outDir) ? Path.Combine(Paths.BepInExRootPath, "f6shots", folder) : outDir;
            Directory.CreateDirectory(_outDir);
            _status = "running 0";
            Plugin.Instance.StartCoroutine(RunAll());
            result = "started";
        }

        ModLog.Verbose($"F6ShotsTestHooks.Start: returns {result}");
        return result;
    }

    /// <summary>Expected outcome: "idle", "running N" (pictures so far) or "done N pictures, M pages" / "failed: ...".</summary>
    [TestHook("kc.f6ShotsStatus")]
    private static string Status()
    {
        ModLog.Verbose($"F6ShotsTestHooks.Status: returns {_status}");
        return _status;
    }

    private static IEnumerator RunAll()
    {
        var run = new ShotRun();
        foreach (string mod in KyHub.Model.ModGuids().Where(g => _mod.Length == 0 || g == _mod).ToArray())
        {
            IEnumerator one = ShootMod(run, mod);
            while (one.MoveNext())
            {
                yield return one.Current;
            }

            if (run.Failure != null)
            {
                break;
            }
        }

        run.Manifest.Append("]}");
        File.WriteAllText(Path.Combine(_outDir, "manifest.json"), run.Manifest.ToString(), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(_outDir, "expected.json"), ExpectedJson(), new UTF8Encoding(false));
        HubHost.Close("F6 shots");
        _status = run.Failure == null
            ? $"done {run.Pictures} pictures, {run.Pages} pages"
            : "failed: " + run.Failure.Message;
        ModLog.Verbose($"F6ShotsTestHooks.RunAll: {_status}");
    }

    // what one run of the shots has collected so far
    private sealed class ShotRun
    {
        internal StringBuilder Manifest { get; } = new("{\"pages\":[");

        internal int Pictures { get; set; }

        internal int Pages { get; set; }

        internal Exception Failure { get; set; }
    }

    private static IEnumerator ShootMod(ShotRun run, string mod)
    {
        foreach (string tab in KyHub.Model.TabIds(mod).ToArray())
        {
            var shots = new List<string>();
            var texts = new List<string>();
            IEnumerator page = ShootPage(mod, tab, shots, texts);
            Exception failure = null;
            while (Step(page, ref failure))
            {
                yield return null;
            }

            run.Failure = failure;
            if (failure != null)
            {
                yield break;
            }

            run.Pictures += shots.Count;
            run.Pages++;
            run.Manifest.Append(run.Pages > 1 ? "," : "").Append(PageJson(mod, tab, shots, texts));
            _status = "running " + run.Pictures;
        }
    }

    private static bool Step(IEnumerator it, ref Exception failure)
    {
        try
        {
            return it.MoveNext();
        }
        catch (Exception e)
        {
            failure = e;
            ModLog.Warn($"F6ShotsTestHooks: page failed: {e}");
            return false;
        }
    }

    private static IEnumerator ShootPage(string mod, string tab, List<string> shots, List<string> texts)
    {
        HubHost.Open(mod, tab);
        for (var i = 0; i < LayoutFrames; i++)
        {
            yield return null;
        }

        VisualElement root = HubHost.ViewRoot;
        ScrollView scroll = BiggestScroll(root);
        float max = scroll == null ? 0f : Mathf.Max(0f, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height);
        float stride = scroll == null ? 1f : Mathf.Max(1f, scroll.contentViewport.layout.height - Overlap);
        for (var n = 0; n < MaxSteps; n++)
        {
            float offset = Mathf.Min(max, n * stride);
            if (scroll != null)
            {
                scroll.scrollOffset = new Vector2(0f, offset);
            }

            yield return null;
            yield return new WaitForEndOfFrame();
            CollectTexts(root, texts);
            string file = $"{Safe(mod)}__{Safe(tab)}__{n:00}.png";
            Save(root, Path.Combine(_outDir, file));
            shots.Add(file);
            if (offset >= max)
            {
                break;
            }
        }
    }

    private static ScrollView BiggestScroll(VisualElement root)
    {
        ScrollView best = null;
        if (root != null)
        {
            foreach (ScrollView s in root.Query<ScrollView>().ToList())
            {
                if (best == null || s.layout.height > best.layout.height)
                {
                    best = s;
                }
            }
        }

        ModLog.Verbose($"F6ShotsTestHooks.BiggestScroll: returns {(best == null ? "none" : best.name)}");
        return best;
    }

    private static void CollectTexts(VisualElement root, List<string> texts)
    {
        ModLog.Verbose($"F6ShotsTestHooks.CollectTexts: {texts.Count} so far");
        if (root == null)
        {
            return;
        }

        foreach (TextElement t in root.Query<TextElement>().ToList())
        {
            if (!string.IsNullOrEmpty(t.text) && !texts.Contains(t.text))
            {
                texts.Add(t.text);
            }
        }
    }

    // The hub window as pixels: the element's panel rectangle scaled to the screen, y flipped (screen pixels start at the bottom).
    private static void Save(VisualElement root, string path)
    {
        Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            Rect r = root.worldBound;
            float sx = screen.width / root.panel.visualTree.layout.width;
            float sy = screen.height / root.panel.visualTree.layout.height;
            int x = Mathf.Clamp(Mathf.RoundToInt(r.x * sx), 0, screen.width - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(r.width * sx), 1, screen.width - x);
            int h = Mathf.Clamp(Mathf.RoundToInt(r.height * sy), 1, screen.height);
            int y = Mathf.Clamp(screen.height - Mathf.RoundToInt(r.yMax * sy), 0, screen.height - h);
            var crop = new Texture2D(w, h, TextureFormat.RGB24, false);
            crop.SetPixels(screen.GetPixels(x, y, w, h));
            crop.Apply();
            File.WriteAllBytes(path, ImageConversion.EncodeToPNG(Shrunk(crop)));
            UnityEngine.Object.Destroy(crop);
        }
        finally
        {
            UnityEngine.Object.Destroy(screen);
        }

        ModLog.Verbose($"F6ShotsTestHooks.Save: wrote {path}");
    }

    // Wider than MaxWidth: scaled down (nearest) so a picture stays readable in one view.
    private static Texture2D Shrunk(Texture2D src)
    {
        if (src.width <= MaxWidth)
        {
            return src;
        }

        float f = (float)MaxWidth / src.width;
        var dst = new Texture2D(MaxWidth, Mathf.Max(1, Mathf.RoundToInt(src.height * f)), TextureFormat.RGB24, false);
        for (var y = 0; y < dst.height; y++)
        {
            for (var x = 0; x < dst.width; x++)
            {
                dst.SetPixel(x, y, src.GetPixel(Mathf.RoundToInt(x / f), Mathf.RoundToInt(y / f)));
            }
        }

        dst.Apply();
        ModLog.Verbose($"F6ShotsTestHooks.Shrunk: {src.width}x{src.height} -> {dst.width}x{dst.height}");
        return dst;
    }

    private static string PageJson(string mod, string tab, List<string> shots, List<string> texts)
    {
        string json = "{\"mod\":" + Q(mod) + ",\"tab\":" + Q(tab) + ",\"title\":" + Q(KyHub.Model.TabTitle(mod, tab)) +
                      ",\"shots\":[" + string.Join(",", shots.Select(Q).ToArray()) + "],\"texts\":[" +
                      string.Join(",", texts.Select(Q).ToArray()) + "]}";
        ModLog.Verbose($"F6ShotsTestHooks.PageJson: returns {json.Length} chars");
        return json;
    }

    // What should be on screen: every config entry (section, key, description, current value) of every KydlDev mod
    // and every KY-Items entry (id, display name, owner).
    private static string ExpectedJson()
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
        ModLog.Verbose($"F6ShotsTestHooks.ExpectedJson: returns {sb.Length} chars");
        return sb.ToString();
    }

    private static bool HubModelGuid(string guid)
    {
        bool hub = guid != null && guid.StartsWith("com.kydldev.", StringComparison.Ordinal);
        ModLog.Verbose($"F6ShotsTestHooks.HubModelGuid({guid}): returns {hub}");
        return hub;
    }

    private static string Safe(string s)
    {
        string safe = new string((s ?? "").Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_').ToArray());
        ModLog.Verbose($"F6ShotsTestHooks.Safe: returns {safe}");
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
        ModLog.Verbose($"F6ShotsTestHooks.Q: returns {quoted.Length} chars");
        return quoted;
    }
}
