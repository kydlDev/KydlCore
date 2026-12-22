// TestLabSupport.cs - Helpers the per-mod Testing/TestHooks.cs files share (KydlCore D-084)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>Helpers the per-mod Testing/TestHooks.cs files share (KydlCore D-084).</summary>
public static partial class TestLabSupport
{
    private const int SelfTestShown = 200;
    private const int Length600 = 600;
    private const int Length160 = 160;
    private const int Substring160 = 160;

    /// <summary>Same as the full overload; includeStartup take their default values (true).</summary>
    public static string RunInGameTests(Type tests)
    {
        ModLog.Verbose("TestLabSupport.RunInGameTests: overload without includeStartup (defaults used)");
        return RunInGameTests(tests, true);
    }

    /// <summary>
    ///     Runs every static, parameterless, string-returning `Startup_*` / `World_*` method of the mod's InGameTests
    ///     class (the ones Kydl.GameProbe runs) and sums the verdicts. Expected outcome: "PASS: n passed, m skipped" or
    ///     "FAIL: k of n failed - Name: detail; ..." (a suite asserts `notContains: "FAIL"`). Each verdict is also
    ///     written to the log.
    /// </summary>
    public static string RunInGameTests(Type tests, bool includeStartup)
    {
        string result = tests == null ? "FAIL: no InGameTests class" : RunAll(tests, includeStartup);
        if (CoreLog.IsOn())
        {
            ModLog.Verbose($"TestLabSupport.RunInGameTests: returns {CoreLog.Shown(result)}");
        }

        return result;
    }

    private static bool IsSelfTest(MethodInfo m, bool includeStartup)
    {
        bool startup = m.Name.StartsWith("Startup_", StringComparison.Ordinal);
        bool world = m.Name.StartsWith("World_", StringComparison.Ordinal);
        bool named = (startup && includeStartup) || world;
        bool shaped = m.GetParameters().Length == 0 && m.ReturnType == typeof(string);
        bool selfTest = named && shaped;
        ModLog.Verbose($"TestLabSupport.IsSelfTest({m.Name}): returns {selfTest}");
        return selfTest;
    }

    private static string RunOne(MethodInfo m)
    {
        string r;
        try
        {
            r = (string)m.Invoke(null, null);
        }
        catch (Exception e)
        {
            r = $"FAIL: exception {(e.InnerException ?? e).GetType().Name}: {(e.InnerException ?? e).Message}";
        }

        r = r ?? "FAIL: null";
        ModLog.Verbose($"TestLabSupport.RunOne({m.Name}): returns {r}");
        return r;
    }

    private static string RunAll(Type tests, bool includeStartup)
    {
        ModContext ctx = ModContexts.For(tests);
        var verdicts = new List<(string Name, string Verdict)>();
        foreach (MethodInfo m in AccessTools.GetDeclaredMethods(tests)
                     .Where(x => x.IsStatic && IsSelfTest(x, includeStartup)))
        {
            string r = RunOne(m);
            verdicts.Add((m.Name, r));
            ModLog.Info(ctx,
                $"TestLab self-test {m.Name} -> {(r.Length > SelfTestShown ? r.Substring(0, SelfTestShown) : r)}");
        }

        string result = Summary(tests.Name, verdicts);
        ModLog.Verbose($"TestLabSupport.RunAll: returns {CoreLog.Shown(result)}");
        return result;
    }

    private static string Summary(string testsName, List<(string Name, string Verdict)> verdicts)
    {
        int pass = verdicts.Count(v => v.Verdict.StartsWith("PASS", StringComparison.Ordinal));
        int skip = verdicts.Count(v => v.Verdict.StartsWith("SKIP", StringComparison.Ordinal));
        int fail = verdicts.Count - pass - skip;
        var bad = new StringBuilder();
        foreach ((string name, string r) in verdicts.Where(v =>
                     !v.Verdict.StartsWith("PASS", StringComparison.Ordinal) &&
                     !v.Verdict.StartsWith("SKIP", StringComparison.Ordinal)))
        {
            if (bad.Length < Length600)
            {
                bad.Append(bad.Length > 0 ? "; " : "").Append(name).Append(": ")
                    .Append(r.Length > Length160 ? r.Substring(0, Substring160) : r);
            }
        }

        string result = verdicts.Count == 0
            ? $"FAIL: {testsName} has no Startup_* / World_* methods"
            : FinalVerdict(pass, skip, fail, bad.ToString());
        ModLog.Verbose($"TestLabSupport.Summary: returns {CoreLog.Shown(result)}");
        return result;
    }

    private static string FinalVerdict(int pass, int skip, int fail, string bad)
    {
        string verdict = fail == 0
            ? $"PASS: {pass} passed, {skip} skipped"
            : $"FAIL: {fail} of {pass + skip + fail} failed - {bad}";
        ModLog.Verbose($"TestLabSupport.FinalVerdict: returns {CoreLog.Shown(verdict)}");
        return verdict;
    }
}
