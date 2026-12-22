// KeyFiles.cs - KydlCore 1.3.0 (user 2026-12-19): every file of the key features lives in BepInEx\cache\KydlCore\keys\.

using System.IO;
using KydlCore.Bootstrap;
using KydlCore.Common;
using KydlCore.Core;

namespace KydlCore.Features.Hub.Infrastructure;

/// <summary>
///     The one place that names the key files: the hub key marker, the "do not remind me" list, the observer's switch
///     and findings and the player's known-keys list. A file an earlier build left in the cache folder itself is moved
///     in once.
/// </summary>
internal static class KeyFiles
{
    private const string Folder = "keys";

    /// <summary>
    ///     The full path of <paramref name="name" /> in the keys folder (folder created, file not touched). Expected
    ///     outcome: a path; an older copy next to the folder is moved in when the new one does not exist.
    /// </summary>
    internal static string Path(string name)
    {
        string dir = System.IO.Path.Combine(ModCache.Dir(Plugin.ModName), Folder);
        Directory.CreateDirectory(dir);
        string path = System.IO.Path.Combine(dir, name);
        string old = ModCache.File(Plugin.ModName, name);
        if (!File.Exists(path) && File.Exists(old))
        {
            File.Move(old, path);
            ModLog.Info($"KeyFiles: {name} moved into the keys folder");
        }

        if (CoreLog.IsOn())
        {
            ModLog.Every("KeyFiles.Path", CoreLog.Brief, $"KeyFiles.Path: returns {path}");
        }

        return path;
    }

    /// <summary>
    ///     Makes the keys folder show what it is for: the two lists the player may open (empty at first) and a
    ///     README.txt. The hub-key marker and the observer switch are NOT created here: their existence is their
    ///     meaning. Expected outcome: the files exist.
    /// </summary>
    internal static int EnsureAll()
    {
        int made = 0;
        foreach (string name in new[] { "observed-key-clashes.txt", "key-conflicts-dismissed.txt" })
        {
            string path = Path(name);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, string.Empty);
                made++;
            }
        }

        string readme = Path("README.txt");
        if (!File.Exists(readme))
        {
            File.WriteAllLines(readme, new[]
            {
                "KydlCore key files (this folder is read at game start / world entry).",
                "",
                "known-keys.txt           keys of other mods that are written into their code. You may add lines.",
                "key-conflicts-dismissed.txt  settings you ticked with 'Do not remind me about these' in the window.",
                "                         Delete a line (or the file) to be reminded again.",
                "observed-key-clashes.txt filled by the observer (on by default): Key|ModA|ModB|situationA|situationB,",
                "                         two mods, at least one of ours, that read one key in one frame in a " +
                "situation",
                "                         that can be the same. Delete a line to forget it.",
                "observer-off.txt         NOT created by default. Create this empty file to stop the observer at the",
                "                         next game start; delete it to run it again.",
                "hub-key-moved.txt        written once if the hub key moved from F6 to F8. Do not create it by hand:",
                "                         while it exists the hub key never moves again."
            });
            made++;
        }

        ModLog.Verbose($"KeyFiles.EnsureAll: returns {made} file(s) made");
        return made;
    }
}
