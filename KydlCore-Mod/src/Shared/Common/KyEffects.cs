// KyEffects.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in RidingCrop and WhipItUp)

using System;
using System.Linq;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in RidingCrop and WhipItUp). The game's effect lists (the sounds and
///     particles of a swing, a hit ...): what is in one, and a changed copy. A list is never changed in place, because
///     the game shares it between items.
/// </summary>
public static class KyEffects
{
    /// <summary>Does this effect prefab make a sound?</summary>
    public static bool IsSound(UnityEngine.GameObject prefab)
    {
        bool sound = prefab != null && prefab.GetComponent<ZSFX>() != null;
        ModLog.Verbose($"KyEffects.IsSound: {NameOf(prefab)} = {sound}");
        return sound;
    }

    /// <summary>Does the list hold a sound?</summary>
    public static bool HasSound(EffectList list)
    {
        bool sound = Entries(list).Any(e => IsSound(e.m_prefab));
        ModLog.Verbose($"KyEffects.HasSound: returns {sound}");
        return sound;
    }

    /// <summary>Does the list hold this prefab?</summary>
    public static bool Contains(EffectList list, UnityEngine.GameObject prefab)
    {
        bool contains = Entries(list).Any(e => e.m_prefab == prefab);
        ModLog.Verbose($"KyEffects.Contains: {NameOf(prefab)} = {contains}");
        return contains;
    }

    /// <summary>A copy without the sounds (particles stay).</summary>
    public static EffectList WithoutSounds(EffectList list)
    {
        var copy = new EffectList { m_effectPrefabs = Entries(list).Where(e => !IsSound(e.m_prefab)).ToArray() };
        ModLog.Verbose($"KyEffects.WithoutSounds: {Describe(list)} -> {Describe(copy)}");
        return copy;
    }

    /// <summary>A copy with this prefab added.</summary>
    public static EffectList With(EffectList list, UnityEngine.GameObject prefab)
    {
        var added = new EffectList.EffectData { m_prefab = prefab, m_enabled = true, m_variant = -1 };
        var copy = new EffectList { m_effectPrefabs = Entries(list).Append(added).ToArray() };
        ModLog.Verbose($"KyEffects.With: {Describe(list)} -> {Describe(copy)}");
        return copy;
    }

    /// <summary>The names in the list, for a log line: "vfx_a, sfx_b[sound]", "(none)" for an empty one.</summary>
    public static string Describe(EffectList list)
    {
        string[] names = Entries(list)
            .Select(e => NameOf(e.m_prefab) + (e.m_prefab != null && e.m_prefab.GetComponent<ZSFX>() != null
                ? "[sound]"
                : "")).ToArray();
        string text = names.Length == 0 ? "(none)" : string.Join(", ", names);
        ModLog.Verbose($"KyEffects.Describe: returns {text}");
        return text;
    }

    private static EffectList.EffectData[] Entries(EffectList list)
    {
        EffectList.EffectData[] entries =
            list?.m_effectPrefabs?.Where(e => e != null).ToArray() ?? Array.Empty<EffectList.EffectData>();
        ModLog.Verbose($"KyEffects.Entries: returns {entries.Length}");
        return entries;
    }

    private static string NameOf(UnityEngine.GameObject prefab)
    {
        string name = prefab != null ? prefab.name : "null";
        ModLog.Verbose($"KyEffects.NameOf: returns {name}");
        return name;
    }
}
