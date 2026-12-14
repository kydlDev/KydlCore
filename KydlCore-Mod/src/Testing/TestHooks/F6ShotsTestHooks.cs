// F6ShotsTestHooks.cs - Release gate G24 (user 2026-12-14): screenshots of the F6 hub, cropped to the hub window.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Features.Hub.Infrastructure;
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
    private const int MaxAsks = 120;
    private const float WriteSeconds = 20f;
    private const float Overlap = 40f;
    private const string Idle = "idle";

    private static string _status = Idle;
    private static string _outDir = "";
    private static string _mod = "";

    /// <summary>
    ///     Starts the job: one picture per scroll step of every tab of the KydlDev mod `mod` (empty = every mod) into
    ///     `outDir` (empty = BepInEx\f6shots\&lt;mod&gt;). Expected outcome: "started" (poll kc.f6ShotsStatus until
    ///     "done ...").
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

    /// <summary>
    ///     Expected outcome: "idle", "running N" (pictures so far) or "done N pictures, M pages" / "failed: ...".
    /// </summary>
    [TestHook("kc.f6ShotsStatus")]
    private static string Status()
    {
        ModLog.Verbose($"F6ShotsTestHooks.Status: returns {_status}");
        return _status;
    }

    private static IEnumerator RunAll()
    {
        var run = new ShotRun();
        HubHost.Open(null, null); // lists every KydlDev mod in row 1 (the list is made when the hub opens)
        yield return null;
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
        File.WriteAllText(Path.Combine(_outDir, "expected.json"), F6ShotsJson.ExpectedJson(), new UTF8Encoding(false));
        HubHost.Close("F6 shots");
        _status = run.Failure == null
            ? $"done {run.Pictures} pictures, {run.Pages} pages"
            : "failed: " + run.Failure.Message;
        ModLog.Verbose($"F6ShotsTestHooks.RunAll: {_status}");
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
            run.Manifest.Append(run.Pages > 1 ? "," : "").Append(F6ShotsJson.PageJson(mod, tab, shots, texts));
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
        for (int i = 0; i < LayoutFrames; i++)
        {
            yield return null;
        }

        VisualElement root = HubHost.ViewRoot;
        ScrollView scroll = BiggestScroll(root);
        float max = scroll == null
            ? 0f
            : Mathf.Max(0f, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height);
        float stride = scroll == null ? 1f : Mathf.Max(1f, scroll.contentViewport.layout.height - Overlap);
        for (int n = 0; n < MaxSteps; n++)
        {
            float offset = Mathf.Min(max, n * stride);
            if (scroll != null)
            {
                scroll.scrollOffset = new Vector2(0f, offset);
            }

            yield return null;
            CollectTexts(root, texts);
            string file = $"{F6ShotsJson.Safe(mod)}__{F6ShotsJson.Safe(tab)}__{n:00}.png";
            IEnumerator photo = Photograph(root, $"{F6ShotsJson.Safe(mod)}-{F6ShotsJson.Safe(tab)}-{n:00}",
                Path.Combine(_outDir, file));
            while (photo.MoveNext())
            {
                yield return photo.Current;
            }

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

    // The hub window as pixels: the element's panel rectangle scaled to the screen, y flipped (screen pixels start at
    // the bottom). The picture is GameProbe's (user rule 2026-11-03: screenshots come from GameProbe; no mod references
    // it, so it is reached by reflection): it grabs the screen, cuts the rectangle of the hub window and writes the
    // PNG; the file is copied next to the manifest.
    private static IEnumerator Photograph(VisualElement root, string label, string path)
    {
        Rect r = root.worldBound;
        float sx = Screen.width / root.panel.visualTree.layout.width;
        float sy = Screen.height / root.panel.visualTree.layout.height;
        object[] ask =
        {
            label, Mathf.RoundToInt(r.x * sx), Mathf.RoundToInt(r.y * sy), Mathf.RoundToInt(r.width * sx),
            Mathf.RoundToInt(r.height * sy)
        };
        string png = null;
        for (int tries = 0; png == null && tries < MaxAsks; tries++)
        {
            png = Probe("ScreenshotRect", ask) as string;
            if (png == null)
            {
                yield return null;
            }
        }

        if (png == null)
        {
            throw new InvalidOperationException("GameProbe took no picture (is Kydl.GameProbe loaded?)");
        }

        float until = Time.realtimeSinceStartup + WriteSeconds;
        while (!(Probe("ScreenshotWritten", png) is true))
        {
            if (Time.realtimeSinceStartup > until)
            {
                throw new TimeoutException("GameProbe did not finish " + png);
            }

            yield return null;
        }

        File.Copy(png, path, true);
        ModLog.Verbose($"F6ShotsTestHooks.Photograph: {path} (GameProbe picture {png})");
    }

    private static object Probe(string method, params object[] args)
    {
        Type api = AccessTools.TypeByName("Kydl.GameProbe.ProbeApi");
        MethodInfo m = api == null ? null : AccessTools.Method(api, method);
        return m?.Invoke(null, args);
    }

    // what one run of the shots has collected so far
    private sealed class ShotRun
    {
        internal StringBuilder Manifest { get; } = new("{\"pages\":[");

        internal int Pictures { get; set; }

        internal int Pages { get; set; }

        internal Exception Failure { get; set; }
    }
}
