// PluginBundle.cs - loads the embedded AssetBundle (split from Plugin)

using System.IO;
using System.Reflection;
using KydlCore.Common;
using UnityEngine;

namespace KydlCore.Bootstrap;

/// <summary>Loads the mod's AssetBundle: embedded in the DLL, else the file next to it, else none.</summary>
internal static class PluginBundle
{
    // 1) embedded in the DLL (Kydl.Mod.targets embeds Assets\<bundle>; read fully into memory: LoadFromStream breaks
    // once the stream
    //    is disposed), 2) the file next to the DLL (the Gale test profile gets both). No bundle at all is normal for a
    //    new mod.
    internal static AssetBundle Load()
    {
        Assembly asm = typeof(PluginBundle).Assembly;
        foreach (string res in asm.GetManifestResourceNames())
        {
            if (res != Plugin.BundleName && !res.EndsWith($".{Plugin.BundleName}"))
            {
                continue;
            }

            using (Stream stream = asm.GetManifestResourceStream(res))
            {
                using (var ms = new MemoryStream())
                {
                    if (stream != null)
                    {
                        stream.CopyTo(ms);
                    }

                    var b = AssetBundle.LoadFromMemory(ms.ToArray());
                    if (b != null)
                    {
                        ModLog.Verbose(
                            $"Plugin: bundle '{Plugin.BundleName}' loaded from the DLL " +
                            $"({b.GetAllAssetNames().Length} " +
                            $"asset(s))");
                        return b;
                    }

                    ModLog.Warn($"Plugin: the embedded bundle '{res}' could not be loaded");
                }
            }
        }

        string path = Path.Combine(Path.GetDirectoryName(asm.Location) ?? "", Plugin.BundleName);
        if (!File.Exists(path))
        {
            ModLog.Verbose(
                $"Plugin: no bundle '{Plugin.BundleName}' (not embedded, not at {path}) - fine until the mod has " +
                $"assets");
            return null;
        }

        var fromFile = AssetBundle.LoadFromFile(path);
        if (fromFile == null)
        {
            ModLog.Warn($"Plugin: bundle file {path} could not be loaded");
        }
        else
        {
            ModLog.Verbose($"Plugin: bundle loaded from {path}");
        }

        return fromFile;
    }
}
