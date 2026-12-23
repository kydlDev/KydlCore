// LoggingRulesTests.cs - PROJECT_RULES 8 ("with debug on, absolutely everything is tracked", user 2026-11-20): every
// block-bodied metho

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace KydlCore.Tests.Integration;

/// <summary>
///     PROJECT_RULES 8 ("with debug on, absolutely everything is tracked", user 2026-11-20): every block-bodied method
///     under src/ (not src/Testing) writes a debug line (ModLog in game code, CoreLog in the pure code, UiLog in the UI
///     kit), and every `return` has a log line on it or right above it, so no method stops silently. Origin: the
///     GunPowdered musket reload key failed in game and nothing was logged; KydlCore had 232 of 345 methods without a
///     log line. Expression-bodied members (=>) are not checked; give them a block body when they decide something.
/// </summary>
[TestFixture]
public class LoggingRulesTests
{
    private static readonly Regex Signature =
        new(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|override|virtual|sealed|unsafe|new" +
            @"|extern)\s+)*([\w<>\[\],\.\?]+(?:\s*<[^>]*>)?)\s+(\w+)\s*(<[^>]*>)?\s*\(.*\)\s*(?:where\s+[^{]*)?$");

    private static readonly Regex Return = new(@"(?<![\w.])return(\s+[^;]*)?;");

    private static readonly HashSet<string> NotMethods = new()
    {
        "if", "for", "foreach", "while", "switch", "using", "lock", "catch", "return", "nameof", "typeof", "new",
        "else", "get", "set"
    };

    private sealed class Method
    {
        public int Close;
        public string File = "";
        public string Name = "";
        public int Open;
    }

    // /src/Features/Diagnostics/ (the flight recorder) sits behind the log listener and is fed by every log line: a log
    // line inside it would feed itself; its one-line members stay expression bodies and the Rider cleanup writes them
    // as blocks (same loop risk as the listeners, see IsLogListener). /Harmony/ServerSync/ is the vendored third-party
    // ServerSync library (blaxxun/Tykea, kept identical to upstream); user decision 2026-11-25: exempt from rule 8,
    // like Sonar
    private static readonly string[] ExcludedFolders =
        { "/src/Testing/", "/Harmony/ServerSync/", "/src/Features/Diagnostics/" };

    private static IEnumerable<string> SourceFiles()
    {
        return Directory.GetFiles(TestPaths.Src, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsLogListener(f) && !ExcludedFolders.Any(x => f.Replace('\\', '/').Contains(x)) &&
                        !LoggerFiles.Contains(Path.GetFileName(f)));
    }

    // the loggers themselves (a logger that logs through itself loops)
    private static readonly HashSet<string> LoggerFiles = new()
    {
        "CoreLog.cs", "RuleLog.cs", "ModLog.cs", "ModLog.Diagnostics.cs", "ModContext.cs", "ModContexts.cs", "UiLog.cs",
        "UiLogSinks.cs", "ShownText.cs", "CaughtLog.cs"
    }; // ModContexts.cs: split out of ModContext.cs (2026-11-24, one public type per file)

    // code that receives every log line (a BepInEx ILogListener, Unity's logMessageReceived) must never log: each of
    // its own lines would come back to it and loop forever (KydlCore FlightListener, 2026-11-20: the log filled up and
    // Valheim did not start)
    private static bool IsLogListener(string file)
    {
        string text = File.ReadAllText(file);
        return text.Contains("ILogListener") || text.Contains("logMessageReceived");
    }

    [Test]
    public void LogListeners_NeverLog()
    {
        var looping = Directory.GetFiles(TestPaths.Src, "*.cs", SearchOption.AllDirectories).Where(IsLogListener)
            .Where(f => File.ReadAllLines(f).Any(l => Logs(Code(l)))).Select(Path.GetFileName).ToList();
        Assert.That(looping, Is.Empty,
            "a log listener that logs calls itself again for every line it writes (endless loop)");
    }

    private static List<Method> Methods(string file, string[] lines)
    {
        var found = new List<Method>();
        for (int i = 0; i + 1 < lines.Length; i++)
        {
            Match m = Signature.Match(lines[i]);
            bool notMethod = NotMethods.Contains(m.Groups[2].Value) || NotMethods.Contains(m.Groups[1].Value) ||
                             m.Groups[1].Value.Contains("=");
            if (!m.Success || lines[i + 1].Trim() != "{" || notMethod)
            {
                continue;
            }

            int depth = 0, j = i + 1;
            for (; j < lines.Length; j++)
            {
                string code = Code(lines[j]);
                depth += code.Count(c => c == '{') - code.Count(c => c == '}');
                if (depth == 0)
                {
                    break;
                }
            }

            found.Add(new Method { File = file, Name = m.Groups[2].Value, Open = i + 1, Close = j });
        }

        return found;
    }

    private static string Code(string line)
    {
        int c = line.IndexOf("//", StringComparison.Ordinal);
        return c >= 0 ? line.Substring(0, c) : line;
    }

    private static bool Logs(string text)
    {
        return text.Contains("ModLog.") || text.Contains("CoreLog.") || text.Contains("UiLog.");
    }

    [Test]
    public void EveryMethod_WritesADebugLine()
    {
        var silent = new List<string>();
        foreach (string f in SourceFiles())
        {
            string[] lines = File.ReadAllLines(f);
            foreach (Method m in Methods(f, lines))
            {
                if (!Logs(string.Join("\n", lines.Skip(m.Open).Take(m.Close - m.Open + 1))))
                {
                    silent.Add(Path.GetFileName(f) + ": " + m.Name);
                }
            }
        }

        Assert.That(silent, Is.Empty,
            "methods without any ModLog / CoreLog / UiLog line: " + string.Join("; ", silent) + " (PROJECT_RULES 8; " +
            "Claude/lessons/scripts/add_method_logging.py adds them)");
    }

    private static IEnumerable<string> SilentReturns(string f, string[] lines, Method m)
    {
        for (int k = m.Open + 1; k < m.Close; k++)
        {
            string code = Code(lines[k]);
            if (!Return.IsMatch(code) || code.Contains("yield") || code.Contains("=>"))
            {
                continue;
            }

            if (!Logs(code) && !Logs(StatementAbove(lines, k)))
            {
                yield return Path.GetFileName(f) + ":" + (k + 1) + " in " + m.Name;
            }
        }
    }

    // user rule 2026-12-14: a caught exception is logged with its exact error (or rethrown), so the catch can later be
    // narrowed. A catch must name the exception and use it; CaughtLog.cs itself is the last-resort writer.
    [Test]
    public void EveryCatch_LogsTheExactException()
    {
        var silent = new List<string>();
        foreach (string f in Directory.GetFiles(TestPaths.Src, "*.cs", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(f) == "CaughtLog.cs" || f.Replace('\\', '/').Contains("/Harmony/ServerSync/"))
            {
                continue;
            }

            silent.AddRange(SilentCatches(f));
        }

        Assert.That(silent, Is.Empty,
            "catch blocks that do not log the exact exception (type + message): use the variable or CaughtLog.Report");
    }

    private static IEnumerable<string> SilentCatches(string f)
    {
        string[] lines = File.ReadAllLines(f);
        for (int i = 0; i < lines.Length; i++)
        {
            string head = Code(lines[i]);
            if (!Regex.IsMatch(head, @"^\s*catch\b"))
            {
                continue;
            }

            if (!head.Contains(")") && i + 1 < lines.Length)
            {
                head += " " + Code(lines[i + 1]).Trim(); // the declaration wraps onto the next line
            }

            Match v = Regex.Match(head, @"catch\s*\(\s*[\w.]+\s+(\w+)\s*\)");
            string body = CatchBody(lines, i);
            bool throws = Regex.IsMatch(body, @"\bthrow\b");
            bool uses = v.Success && Regex.IsMatch(body, @"\b" + v.Groups[1].Value + @"\b");
            if (!throws && !uses)
            {
                yield return Path.GetFileName(f) + ":" + (i + 1);
            }
        }
    }

    private static string CatchBody(string[] lines, int catchLine)
    {
        int depth = 0;
        bool opened = false;
        var sb = new StringBuilder();
        for (int k = catchLine; k < lines.Length; k++)
        {
            string code = Code(lines[k]);
            if (k > catchLine || opened)
            {
                sb.Append(code).Append('\n');
            }
            else
            {
                sb.Append(Regex.Replace(code, @"^.*\)", string.Empty)).Append('\n');
            }

            foreach (char c in code)
            {
                if (c == '{')
                {
                    depth++;
                    opened = true;
                }
                else if (c == '}')
                {
                    depth--;
                }
                else
                {
                    // other characters do not change the depth
                }
            }

            if (opened && depth <= 0)
            {
                break;
            }
        }

        return sb.ToString();
    }

    [Test]
    public void EveryReturn_IsLogged()
    {
        var silent = new List<string>();
        foreach (string f in SourceFiles())
        {
            string[] lines = File.ReadAllLines(f);
            foreach (Method m in Methods(f, lines))
            {
                silent.AddRange(SilentReturns(f, lines, m));
            }
        }

        Assert.That(silent, Is.Empty,
            "returns without a log line on them or right above: " + string.Join("; ", silent) +
            " (PROJECT_RULES 8: no method stops silently)");
    }

    /// <summary>
    ///     The whole statement right above <paramref name="line" /> (GrabAndClimbIt D-022, user 2026-12-07): blank
    ///     lines and the closing brace of a guard such as `if (CoreLog.On) { ... }` are skipped, because the Rider Full
    ///     Cleanup puts the guarded log in braces and a blank line before the return; a log call wrapped over several
    ///     lines counts as one statement.
    /// </summary>
    private static string StatementAbove(string[] lines, int line)
    {
        int last = line - 1;
        while (last >= 0 && Code(lines[last]).Trim() is "" or "}")
        {
            last--;
        }

        if (last < 0)
        {
            return "";
        }

        int first = last;
        while (first > 0 && !EndsStatement(Code(lines[first - 1]).Trim()))
        {
            first--;
        }

        return string.Join("\n", lines.Skip(first).Take(last - first + 1).Select(Code));
    }

    private static bool EndsStatement(string code)
    {
        return code.Length == 0 || code.EndsWith(";") || code.EndsWith("{") || code.EndsWith("}");
    }
}
