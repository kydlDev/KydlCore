// KyLocations.cs - SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's LocationManager)

using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;
using KydlCore.Integrations.Valheim;
using SoftReferenceableAssets;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's LocationManager). Lets a mod add a location (a ruin,
///     a camp, a dungeon ...) to the world generator and the minimap. <see cref="Add" /> a <see cref="KyLocation" /> in
///     Awake; the game's zone system gets it each time it sets its locations up (LocationPatches), the networked parts
///     of the prefab go into the network scene, the icon onto the minimap.
/// </summary>
public static partial class KyLocations
{
    private static readonly List<KyLocation> All = new();
    private static readonly Dictionary<KyLocation, SoftReference<GameObject>> Soft = new();

    /// <summary>Expected outcome: true when the location is kept (false: no prefab or no Location component).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Add(KyLocation location)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool kept = location != null && location.Prefab != null && location.Prefab.GetComponent<Location>() != null;
        if (kept)
        {
            All.Add(location);
            if (string.IsNullOrEmpty(location.Group))
            {
                location.Group = location.Prefab.name;
            }
        }

        ModLog.Verbose(ctx,
            $"KyLocations.Add: '{(location == null || location.Prefab == null ? "<none>" : location.Prefab.name)}' " +
            $"kept={kept}, total {All.Count}");
        return kept;
    }

    /// <summary>
    ///     Called before the zone system sets its locations up: every location is added to its list. Expected outcome:
    ///     the number added.
    /// </summary>
    internal static int AddToZoneSystem(ZoneSystem system)
    {
        foreach (KyLocation location in All)
        {
            if (!Soft.ContainsKey(location))
            {
                Soft[location] = SoftAssets.AddLoaded(location.Prefab);
            }

            if (location.Applied != null)
            {
                system.m_locations.Remove(location.Applied);
            }

            location.Applied = ZoneLocationOf(location, Soft[location]);
            system.m_locations.Add(location.Applied);
        }

        if (All.Count > 0)
        {
            ReplaceProxy(system);
        }

        ModLog.Verbose($"KyLocations.AddToZoneSystem: {All.Count} location(s) added");
        return All.Count;
    }

    /// <summary>
    ///     The network scene must know every networked object inside a location (they go in through KyPrefabs).
    ///     Expected outcome: the number of objects handed over.
    /// </summary>
    internal static int AddNetViews()
    {
        int handed = 0;
        foreach (KyLocation location in All)
        {
            foreach (ZNetView view in location.Prefab.GetComponentsInChildren<ZNetView>(true))
            {
                if (KyPrefabs.Add(view.gameObject))
                {
                    handed++;
                }
            }
        }

        ModLog.Verbose($"KyLocations.AddNetViews: {handed} networked object(s) handed to the network scene");
        return handed;
    }

    /// <summary>Puts the icons of the locations on the minimap. Expected outcome: the number of icons added.</summary>
    internal static int AddMinimapIcons(Minimap minimap)
    {
        int added = 0;
        foreach (KyLocation location in All)
        {
            if (location.Icon != null)
            {
                var icon = new Minimap.LocationSpriteData();
                icon.m_icon = location.Icon;
                icon.m_name = location.Prefab.name;
                minimap.m_locationIcons.Add(icon);
                added++;
            }
        }

        ModLog.Verbose($"KyLocations.AddMinimapIcons: {added} icon(s) added");
        return added;
    }

    private static ZoneSystem.ZoneLocation ZoneLocationOf(KyLocation location, SoftReference<GameObject> prefab)
    {
        (bool always, bool placed) = KyLocationRules.IconFlags(location.ShowIcon);
        (bool random, bool slope) = KyLocationRules.RotationFlags(location.Rotation);
        Location component = location.Prefab.GetComponent<Location>();
        var zone = new ZoneSystem.ZoneLocation
        {
            m_prefabName = location.Prefab.name,
            m_prefab = prefab,
            m_enable = location.CanSpawn,
            m_biome = location.Biome,
            m_biomeArea = location.Area,
            m_quantity = location.Count,
            m_prioritized = location.Prioritize,
            m_centerFirst = location.PreferCenter,
            m_unique = location.Unique,
            m_group = location.Group,
            m_minDistanceFromSimilar = location.MinDistanceFromGroup,
            m_iconAlways = always,
            m_iconPlaced = placed,
            m_randomRotation = random,
            m_slopeRotation = slope,
            m_snapToWater = location.SnapToWater,
            m_minTerrainDelta = location.MinHeightDelta,
            m_maxTerrainDelta = location.MaxHeightDelta,
            m_inForest = true,
            m_forestTresholdMin = location.ForestThreshold.x,
            m_forestTresholdMax = location.ForestThreshold.y,
            m_minDistance = location.Distance.x,
            m_maxDistance = location.Distance.y,
            m_minAltitude = location.Altitude.x,
            m_maxAltitude = location.Altitude.y,
            m_clearArea = location.ClearArea,
            m_exteriorRadius = component.m_exteriorRadius,
            m_interiorRadius = component.m_interiorRadius
        };
        ModLog.Verbose(
            $"KyLocations.ZoneLocationOf: '{zone.m_prefabName}' biome {zone.m_biome}, count {zone.m_quantity}");
        return zone;
    }

    // The game's location proxy needs its LocationProxy component made again once locations of mods exist.
    private static void ReplaceProxy(ZoneSystem system)
    {
        GameObject proxy = system.m_locationProxyPrefab;
        if (proxy != null)
        {
            Object.DestroyImmediate(proxy.GetComponent<LocationProxy>());
            proxy.AddComponent<LocationProxy>();
        }

        ModLog.Verbose($"KyLocations.ReplaceProxy: proxy prefab found={proxy != null}");
    }
}
