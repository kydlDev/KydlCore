// UnlockQueueRecorder.cs - Test only: remembers every call of the game's MessageHud.QueueUnlockMsg (topic:
// description), so a test can te

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     Test only: remembers every call of the game's MessageHud.QueueUnlockMsg (topic: description), so a test can tell
///     the game DID queue an unlock popup for an item.
/// </summary>
[HarmonyPatch(typeof(MessageHud), nameof(MessageHud.QueueUnlockMsg))]
internal static class UnlockQueueRecorder
{
    private const int Minus12 = 12;
    private const int Q2 = 2;
    private const int Count200 = 200;

    private static readonly List<string> Seen = new();

    private static HashSet<string> only;
    internal static int Count { get; private set; }

    /// <summary>The last 12 queued popups, topic: description, separated by " | ".</summary>
    internal static string Recent
    {
        get
        {
            lock (Seen)
            {
                return string.Join(" | ", Seen.Skip(Math.Max(0, Seen.Count - Minus12)));
            }
        }
    }

    internal static int VanillaHidden { get; private set; }

    /// <summary>
    ///     From now on only popups for these item / piece names (the game's $tokens) reach the game's queue; the
    ///     vanilla unlocks a Hammer and its ingredients teach would otherwise take minutes to drain and bury the mod's
    ///     popups.
    /// </summary>
    internal static void OnlyShow(HashSet<string> names)
    {
        lock (Seen)
        {
            only = names;
        }

        ModLog.Info("UnlockQueueRecorder.OnlyShow: " + names.Count + " name(s)");
    }

    internal static bool Prefix(string description)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.Prefix", CoreLog.Brief, "UnlockQueueRecorder.Prefix: " + description);
        }

        bool pass;
        lock (Seen)
        {
            pass = only == null || only.Contains(description);
        }

        if (!pass)
        {
            VanillaHidden++;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.Prefix.Return", CoreLog.Brief,
                "UnlockQueueRecorder.Prefix returns " + pass);
        }

        return pass;
    }

    private static int QueueCount()
    {
        int q = -1;
        try
        {
            FieldInfo f = AccessTools.Field(typeof(MessageHud), "m_unlockMsgQueue");
            if (f != null && MessageHud.instance != null && f.GetValue(MessageHud.instance) is ICollection c)
            {
                q = c.Count;
            }
        }
        catch (Exception e)
        {
            CaughtLog.Report("UnlockQueueRecorder.QueueCount", e);
            q = -Q2;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.QueueCount", CoreLog.Brief,
                $"UnlockQueueRecorder.QueueCount: returns {q}");
        }

        return q;
    }

    private static string DevcommandsSetting()
    {
        string sd = "n/a";
        try
        {
            Type t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ServerDevcommands.Settings", false))
                .FirstOrDefault(x => x != null);
            PropertyInfo prop = t != null
                ? AccessTools.Property(t, "DisableUnlockMessages")
                : null;
            if (prop != null)
            {
                sd = prop.GetValue(null, null).ToString();
            }
        }
        catch (Exception e)
        {
            CaughtLog.Report("UnlockQueueRecorder.DevcommandsSetting", e);
            sd = "error: " + e.GetType().Name;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.DevcommandsSetting", CoreLog.Brief,
                $"UnlockQueueRecorder.DevcommandsSetting: returns {sd}");
        }

        return sd;
    }

    private static string LabState()
    {
        string lab;
        try
        {
            Type tr = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.TestRules", false)).FirstOrDefault(x => x != null);
            Type di = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.Discovery", false)).FirstOrDefault(x => x != null);
            lab = "hide=" + ((tr == null ? null : AccessTools.Field(tr, "HideUnlockPopups"))?.GetValue(null) ?? "?") +
                  " quiet=" + ((di == null ? null : AccessTools.Property(di, "Quiet"))?.GetValue(null, null) ?? "?");
        }
        catch (Exception e)
        {
            CaughtLog.Report("UnlockQueueRecorder.LabState", e);
            lab = "error: " + e.GetType().Name;
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.LabState", CoreLog.Brief, $"UnlockQueueRecorder.LabState: returns {lab}");
        }

        return lab;
    }

    internal static void Postfix(string topic, string description, bool __runOriginal)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("UnlockQueueRecorder.Postfix", CoreLog.Brief, "UnlockQueueRecorder.Postfix: " + description);
        }

        lock (Seen)
        {
            if (only != null && !only.Contains(description))
            {
                if (CoreLog.IsOn())
                {
                    ModLog.Every("UnlockQueueRecorder.Postfix.Skip", CoreLog.Brief,
                        "UnlockQueueRecorder.Postfix skips " + description);
                }

                return;
            }
        }

        Count++;
        int q = QueueCount();
        string sd = DevcommandsSetting();
        string lab = LabState();

        ModLog.Info("UnlockQueued #" + Count + " lab(" + lab + ") original ran=" + __runOriginal + " sdDisable=" + sd +
                    " t=" + Time.realtimeSinceStartup.ToString("F1") + " '" + topic + ": " + description +
                    "' queue now " + q);
        lock (Seen)
        {
            Seen.Add(topic + ": " + description);
            if (Seen.Count > Count200)
            {
                Seen.RemoveAt(0);
            }
        }
    }
}
