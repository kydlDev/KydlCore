// KyBundles.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in 18 mods)

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in 18 mods). Loads a mod's AssetBundle: embedded in its DLL
///     (Kydl.Mod.targets), else the file next to the DLL. The embedded bundle is read as a stream straight out of the
///     DLL, so it is not copied into memory as a whole first.
/// </summary>
public static class KyBundles
{
    // Unity reads from the stream for as long as the bundle is loaded, so nobody may close it
    private static readonly List<Stream> Open = new();

    /// <summary>
    ///     The bundle of the calling mod. Expected outcome: the bundle, null when the mod has none (fine until it has
    ///     assets) or Unity could not read it (warning in the log).
    /// </summary>
    /// <param name="bundleName">The name given in Unity (lower case).</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static AssetBundle Load(string bundleName)
    {
        Assembly mod = Assembly.GetCallingAssembly();
        ModLog.Verbose(ModContexts.For(mod), $"KyBundles.Load: '{bundleName}' for the calling mod");
        return Load(mod, bundleName);
    }

    /// <summary>Same, for the mod whose DLL is <paramref name="mod" />.</summary>
    public static AssetBundle Load(Assembly mod, string bundleName)
    {
        ModContext ctx = ModContexts.For(mod);
        AssetBundle bundle = FromDll(ctx, mod, bundleName);
        if (bundle == null)
        {
            bundle = FromFile(ctx, mod, bundleName);
        }

        ModLog.Verbose(ctx, $"KyBundles.Load: '{bundleName}' loaded={bundle != null}");
        return bundle;
    }

    private static AssetBundle FromDll(ModContext ctx, Assembly mod, string bundleName)
    {
        string resource = Array.Find(mod.GetManifestResourceNames(), r => IsBundle(r, bundleName));
        AssetBundle bundle = null;
        if (resource != null)
        {
            bundle = FromStream(ctx, mod, resource);
            if (bundle == null)
            {
                bundle = FromMemory(ctx, mod, resource);
            }

            string found = bundle != null ? $"{bundle.GetAllAssetNames().Length} asset(s)" : "not readable";
            ModLog.Verbose(ctx, $"KyBundles.FromDll: '{resource}' - {found}");
        }

        ModLog.Verbose(ctx, $"KyBundles.FromDll: '{bundleName}' embedded={resource != null}");
        return bundle;
    }

    private static bool IsBundle(string resource, string bundleName)
    {
        bool same = resource == bundleName || resource.EndsWith($".{bundleName}", StringComparison.Ordinal);
        ModLog.Verbose($"KyBundles.IsBundle: '{resource}' is '{bundleName}' = {same}");
        return same;
    }

    private static AssetBundle FromStream(ModContext ctx, Assembly mod, string resource)
    {
        Stream stream = mod.GetManifestResourceStream(resource);
        AssetBundle bundle = null;
        try
        {
            bundle = stream != null ? AssetBundle.LoadFromStream(stream) : null;
        }
        catch (ArgumentException e)
        {
            ModLog.Verbose(ctx,
                $"KyBundles.FromStream: '{resource}' cannot be read as a stream - {e.GetType().FullName}: " +
                                e.Message);
        }

        if (bundle != null)
        {
            Open.Add(stream);
        }
        else
        {
            stream?.Dispose();
        }

        ModLog.Verbose(ctx, $"KyBundles.FromStream: '{resource}' loaded={bundle != null}");
        return bundle;
    }

    // the way every mod did it before: a second try, so a bundle Unity cannot stream still loads
    private static AssetBundle FromMemory(ModContext ctx, Assembly mod, string resource)
    {
        using Stream stream = mod.GetManifestResourceStream(resource);
        using var copy = new MemoryStream();
        stream?.CopyTo(copy);
        var bundle = AssetBundle.LoadFromMemory(copy.ToArray());
        if (bundle == null)
        {
            ModLog.Warn(ctx, $"The embedded bundle '{resource}' could not be loaded");
        }

        ModLog.Verbose(ctx, $"KyBundles.FromMemory: '{resource}' {copy.Length} bytes, loaded={bundle != null}");
        return bundle;
    }

    private static AssetBundle FromFile(ModContext ctx, Assembly mod, string bundleName)
    {
        string path = Path.Combine(Path.GetDirectoryName(mod.Location) ?? "", bundleName);
        bool exists = File.Exists(path);
        var bundle = exists ? AssetBundle.LoadFromFile(path) : null;
        if (exists && bundle == null)
        {
            ModLog.Warn(ctx, $"The bundle file {path} could not be loaded (built with another Unity version?)");
        }

        ModLog.Verbose(ctx, $"KyBundles.FromFile: {path} exists={exists}, loaded={bundle != null}");
        return bundle;
    }

    /// <summary>Test support: how many bundles are read as a stream.</summary>
    internal static int StreamCount()
    {
        int count = Open.Count(s => s.CanRead);
        ModLog.Verbose($"KyBundles.StreamCount: returns {count}");
        return count;
    }
}
