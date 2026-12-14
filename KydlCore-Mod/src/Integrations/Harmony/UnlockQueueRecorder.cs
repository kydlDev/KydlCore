// UnlockQueueRecorder.cs - Test only: remembers every call of the game's MessageHud.QueueUnlockMsg (topic: description), so a test can te

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using KydlCore.Core;

namespace KydlCore.Integrations.Harmony;

/// <summary>
///     Test only: remembers every call of the game's MessageHud.QueueUnlockMsg (topic: description), so a test can tell
///     the game DID queue an unlock popup for an item.
/// </summary>
[SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed",
    Justification = "Harmony calls the patch methods by name through reflection")]
[SuppressMessage("Major Code Smell", "S3011:Make sure that this accessibility bypass is safe here",
    Justification =
        "The game and BepInEx keep these members private and offer no public way to reach them; every lookup is " +
        "null-checked and logged")]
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

    private static bool Prefix(string description)
    {
        ModLog.Every("UnlockQueueRecorder.Prefix", CoreLog.Brief, "UnlockQueueRecorder.Prefix: " + description);
        bool pass;
        lock (Seen)
        {
            pass = only == null || only.Contains(description);
        }

        if (!pass)
        {
            VanillaHidden++;
        }

        ModLog.Every("UnlockQueueRecorder.Prefix.Return", CoreLog.Brief, "UnlockQueueRecorder.Prefix returns " + pass);
        return pass;
    }

    private static void Postfix(string topic, string description, bool __runOriginal)
    {
        ModLog.Every("UnlockQueueRecorder.Postfix", CoreLog.Brief, "UnlockQueueRecorder.Postfix: " + description);
        lock (Seen)
        {
            if (only != null && !only.Contains(description))
            {
                ModLog.Every("UnlockQueueRecorder.Postfix.Skip", CoreLog.Brief,
                    "UnlockQueueRecorder.Postfix skips " + description);
                return;
            }
        }

        Count++;
        int q = -1;
        try
        {
            FieldInfo f = typeof(MessageHud).GetField("m_unlockMsgQueue",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null && MessageHud.instance != null && f.GetValue(MessageHud.instance) is ICollection c)
            {
                q = c.Count;
            }
        }
        catch (Exception)
        {
            q = -Q2;
        }

        string sd = "n/a";
        try
        {
            Type t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("ServerDevcommands.Settings", false))
                .FirstOrDefault(x => x != null);
            PropertyInfo prop = t != null
                ? t.GetProperty("DisableUnlockMessages",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                : null;
            if (prop != null)
            {
                sd = prop.GetValue(null, null).ToString();
            }
        }
        catch (Exception)
        {
            sd = "error";
        }

        string lab;
        try
        {
            Type tr = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.TestRules", false)).FirstOrDefault(x => x != null);
            Type di = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DrakesTestLab.Bootstrap.Discovery", false)).FirstOrDefault(x => x != null);
            const BindingFlags all = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            lab = "hide=" + (tr?.GetField("HideUnlockPopups", all)?.GetValue(null) ?? "?") + " quiet=" +
                  (di?.GetProperty("Quiet", all)?.GetValue(null, null) ?? "?");
        }
        catch (Exception)
        {
            lab = "error";
        }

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
