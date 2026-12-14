// SoftAssets.cs - The game finds a location prefab through a "soft reference" into its asset loader

using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using SoftReferenceableAssets;
using UnityEngine;

namespace KydlCore.Integrations.Valheim;

/// <summary>
///     The game finds a location prefab through a "soft reference" into its asset loader. A prefab that a mod made is
///     not in that loader, so it is put in here and given an id; the reference then works like the game's own. The
///     loader's types are internal to the game, so they are reached through Harmony's reflection helpers. Game code:
///     tested in game (TestLab KydlCore suite).
/// </summary>
internal static class SoftAssets
{
    private const string LoaderType = "SoftReferenceableAssets.AssetBundleLoader";
    private const string AssetLoaderType = "SoftReferenceableAssets.AssetLoader";

    /// <summary>
    ///     Makes <paramref name="asset" /> loadable through a soft reference. Expected outcome: that reference (a reference
    ///     of the first loader slot's id when the game's loader could not be reached - logged).
    /// </summary>
    internal static SoftReference<GameObject> AddLoaded(GameObject asset)
    {
        var id = new AssetID(1, 1, 1, (uint)asset.GetInstanceID());
        Type loaderType = AccessTools.TypeByName(LoaderType);
        Type assetLoaderType = AccessTools.TypeByName(AssetLoaderType);
        object instance = loaderType == null ? null : Traverse.Create(loaderType).Property("Instance").GetValue();
        if (instance == null || assetLoaderType == null)
        {
            ModLog.Warn($"SoftAssets.AddLoaded: the game's asset loader was not found - '{asset.name}' is not loadable");
            return Boxed(id, asset.name);
        }

        Traverse loader = Traverse.Create(instance);
        loader.Field("m_bundleNameToLoaderIndex").GetValue<IDictionary>()[""] = 0;
        var indices = loader.Field("m_assetIDToLoaderIndex").GetValue<IDictionary>();
        string path = asset.name;
        int counter = 1;
        while (indices.Contains(id))
        {
            // the id is taken: the next free one (the loop used to change only the path and never ended)
            path = asset.name + "_" + counter;
            id = new AssetID(1, 1, 1, (uint)(asset.GetInstanceID() + counter));
            counter++;
        }

        object assetLoader = AccessTools.Constructor(assetLoaderType, new[] { id.GetType(), typeof(AssetLocation) })
            .Invoke(new object[] { id, new AssetLocation("", path) });
        Traverse made = Traverse.Create(assetLoader);
        made.Field("m_asset").SetValue(asset);
        made.Field("m_referenceCounter").SetValue(new ReferenceCounter(2));
        made.Field("m_shouldBeLoaded").SetValue(true);
        int index = indices.Count;
        var loaders = loader.Field("m_assetLoaders").GetValue<Array>();
        if (index >= loaders.Length)
        {
            Array bigger = Array.CreateInstance(assetLoaderType, index + 256);
            Array.Copy(loaders, bigger, loaders.Length);
            loader.Field("m_assetLoaders").SetValue(bigger);
            loaders = bigger;
        }

        loaders.SetValue(assetLoader, index);
        indices[id] = index;
        ModLog.Verbose($"SoftAssets.AddLoaded: '{asset.name}' as '{path}' at loader index {index}");
        return Boxed(id, asset.name);
    }

    // SoftReference is a struct whose name field is private: set it on a boxed copy.
    private static SoftReference<GameObject> Boxed(AssetID id, string name)
    {
        object boxed = new SoftReference<GameObject>(id);
        Traverse.Create(boxed).Field("m_name").SetValue(name);
        ModLog.Verbose($"SoftAssets.Boxed: reference for '{name}' made");
        return (SoftReference<GameObject>)boxed;
    }
}
