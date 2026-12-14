// TestLabSupport.cs - Helpers the per-mod Testing/TestHooks.cs files share (KydlCore D-084)

using System;
using System.Linq;
using System.Reflection;
using System.Text;
using KydlCore.Core;
using HarmonyLib;

namespace KydlCore.Common;

/// <summary>Helpers the per-mod Testing/TestHooks.cs files share (KydlCore D-084).</summary>
public static class TestLabSupport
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
        if (CoreLog.On)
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
        int pass = 0, skip = 0, fail = 0;
        var bad = new StringBuilder();
        foreach (MethodInfo m in AccessTools.GetDeclaredMethods(tests).Where(x => x.IsStatic && IsSelfTest(x, includeStartup)))
        {
            string r = RunOne(m);
            pass += r.StartsWith("PASS", StringComparison.Ordinal) ? 1 : 0;
            skip += r.StartsWith("SKIP", StringComparison.Ordinal) ? 1 : 0;
            bool failed = !r.StartsWith("PASS", StringComparison.Ordinal) && !r.StartsWith("SKIP", StringComparison.Ordinal);
            fail += failed ? 1 : 0;
            if (failed && bad.Length < Length600)
            {
                bad.Append(bad.Length > 0 ? "; " : "").Append(m.Name).Append(": ")
                    .Append(r.Length > Length160 ? r.Substring(0, Substring160) : r);
            }

            ModLog.Info(ctx, $"TestLab self-test {m.Name} -> {(r.Length > SelfTestShown ? r.Substring(0, SelfTestShown) : r)}");
        }

        string result = pass + skip + fail == 0
            ? $"FAIL: {tests.Name} has no Startup_* / World_* methods"
            : fail == 0
                ? $"PASS: {pass} passed, {skip} skipped"
                : $"FAIL: {fail} of {pass + skip + fail} failed - {bad}";
        ModLog.Verbose($"TestLabSupport.RunAll: returns {CoreLog.Shown(result)}");
        return result;
    }
}
