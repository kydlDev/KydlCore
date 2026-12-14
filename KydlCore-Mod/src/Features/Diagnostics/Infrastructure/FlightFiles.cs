// FlightFiles.cs - Where the flight recorder's dumps go: BepInEx\cache\KydlCore\flight\&lt;yyyyMMdd-HHmmss-fff&gt;_&lt;reason&gt;

using System;
using System.IO;
using System.Linq;
using System.Text;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Diagnostics.Domain;

namespace KydlCore.Features.Diagnostics.Infrastructure;

/// <summary>
///     Where the flight recorder's dumps go:
///     BepInEx\cache\KydlCore\flight\&lt;yyyyMMdd-HHmmss-fff&gt;_&lt;reason&gt;.txt (PROJECT_RULES 18: files a mod
///     writes for itself go to its cache folder). Kydl.GameProbe copies the dumps of a session into its session folder.
///     Old dumps are removed at game start (older than the kept days, or more than the kept count).
/// </summary>
internal static class FlightFiles
{
    private const string LogFlightFilesDir = "FlightFiles.Dir";
    private const string LogFlightFilesDir2 = "FlightFiles.Dir()";

    private const string CacheOwner = "KydlCore";
    private const string Folder = "flight";

    /// <summary>The dump folder (created when missing).</summary>
    internal static string Dir()
    {
        if (CoreLog.Due("FlightFiles.Dir", CoreLog.Brief))
        {
            ModLog.Every(LogFlightFilesDir, CoreLog.Brief, LogFlightFilesDir2);
        }

        string dir = Path.Combine(ModCache.Dir(CacheOwner), Folder);
        Directory.CreateDirectory(dir);
        {
            string dirResult = dir;
            if (CoreLog.Due("FlightFiles.Dir:27", CoreLog.Brief))
            {
                ModLog.Every("FlightFiles.Dir:27", CoreLog.Brief,
                    $"FlightFiles.Dir: returns {CoreLog.Shown(dirResult)} (line 27)");
            }

            return dirResult;
        }
    }

    /// <summary>Writes one dump.</summary>
    /// <returns>The file's path, or null when it could not be written (the reason is logged).</returns>
    internal static string Write(string reason, string text)
    {
        string path = Path.Combine(Dir(),
            $"{DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")}_{TriggerRules.Slug(reason)}.txt");
        try
        {
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }
        catch (IOException e)
        {
            ModLog.Warn($"FlightRecorder: could not write {path}: {e.Message}");
            return null;
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn($"FlightRecorder: no permission to write {path}: {e.Message}");
            return null;
        }

        {
            string writeResult = File.Exists(path) ? path : null;
            if (CoreLog.Due("FlightFiles.Write:50", CoreLog.Brief))
            {
                ModLog.Every("FlightFiles.Write:50", CoreLog.Brief,
                    $"FlightFiles.Write: returns {CoreLog.Shown(writeResult)} (line 50)");
            }

            return writeResult;
        }
    }

    /// <summary>
    ///     Removes dumps older than <paramref name="keepDays" /> days and the oldest beyond <paramref name="keepMax" />
    ///     files.
    /// </summary>
    /// <returns>How many files were removed.</returns>
    internal static int Prune(int keepDays, int keepMax)
    {
        int removed = 0;
        try
        {
            var files = new DirectoryInfo(Dir()).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTime).ToList();
            DateTime cutoff = DateTime.Now.AddDays(-Math.Max(1, keepDays));
            for (int i = 0; i < files.Count; i++)
            {
                if (i < keepMax && files[i].LastWriteTime >= cutoff)
                {
                    continue;
                }

                files[i].Delete();
                removed++;
            }
        }
        catch (IOException e)
        {
            ModLog.Warn($"FlightRecorder: old dumps not removed: {e.Message}");
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn($"FlightRecorder: no permission to remove old dumps: {e.Message}");
        }

        {
            int prune = removed;
            if (CoreLog.Due("FlightFiles.Prune:82", CoreLog.Brief))
            {
                ModLog.Every("FlightFiles.Prune:82", CoreLog.Brief,
                    $"FlightFiles.Prune: returns {CoreLog.Shown(prune)} (line 82)");
            }

            return prune;
        }
    }
}
