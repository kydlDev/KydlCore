// KyClips.cs - SHARED (KydlCore 1.3.0, D-189: was a copy in RidingCrop and WhipItUp)

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, D-189: was a copy in RidingCrop and WhipItUp). Prepares a mod's own sound clips when the
///     game starts: cuts the quiet lead-in so a hit is heard at once, and makes a clip louder. A clip that cannot be
///     read is used unchanged (warning in the log). In Unity the clip must be set to "Decompress On Load".
/// </summary>
public static class KyClips
{
    private const float NoGain = 0.001f;

    // the float[] versions, by reflection: the compiler picks the Span versions, which the game's runtime cannot call
    private static readonly MethodInfo GetData =
        AccessTools.Method(typeof(AudioClip), "GetData", new[] { typeof(float[]), typeof(int) });

    private static readonly MethodInfo SetData =
        AccessTools.Method(typeof(AudioClip), "SetData", new[] { typeof(float[]), typeof(int) });

    /// <summary>
    ///     The clip without its quiet lead-in and as loud as its samples allow. Expected outcome: a new clip,
    ///     <paramref name="source" /> itself when it is silent or cannot be read.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static AudioClip Trim(AudioClip source)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        AudioClip trimmed = Change(ctx, source, "_trimmed", data =>
        {
            float peak = KySoundRules.Peak(data);
            bool silent = KySoundRules.IsSilent(peak);
            int start = silent ? 0 : KySoundRules.StartFrame(data, source.channels, source.frequency, peak);
            ModLog.Verbose(ctx, $"KyClips.Trim: '{source.name}' peak {peak}, starts at frame {start}, silent={silent}");
            return silent ? null : KySoundRules.Trim(data, source.channels, source.frequency, start, peak);
        });
        ModLog.Verbose(ctx, $"KyClips.Trim: changed={trimmed != source}");
        return trimmed;
    }

    /// <summary>
    ///     The clip <paramref name="gain" /> times as loud (1.5 = 50 % louder), loud parts softly limited. Expected
    ///     outcome: a new clip, <paramref name="source" /> itself for a gain of 1 or when it cannot be read.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static AudioClip Amplify(AudioClip source, float gain)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        AudioClip louder = source;
        if (Mathf.Abs(gain - 1f) >= NoGain)
        {
            louder = Change(ctx, source, "_gain", data =>
            {
                int limited = KySoundRules.Amplify(data, gain);
                ModLog.Verbose(ctx, $"KyClips.Amplify: '{source.name}' x{gain}, {limited} samples limited");
                return data;
            });
        }

        ModLog.Verbose(ctx, $"KyClips.Amplify: changed={louder != source}");
        return louder;
    }

    /// <summary>
    ///     Seconds from the start of the clip to its first loud part (less 5 ms), to play it from there. Expected
    ///     outcome: 0 when it starts at once or cannot be read.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static float LeadIn(AudioClip source)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        float seconds = 0f;
        _ = Change(ctx, source, "", data =>
        {
            int start = KySoundRules.StartFrame(data, source.channels, source.frequency, KySoundRules.Peak(data));
            seconds = (float)start / source.frequency;
            ModLog.Verbose(ctx, $"KyClips.LeadIn: '{source.name}' starts at frame {start}");
            return null;
        });
        ModLog.Verbose(ctx, $"KyClips.LeadIn: returns {seconds} s");
        return seconds;
    }

    // reads the samples, lets `change` work on them and makes a new clip of the result (null = keep the source)
    private static AudioClip Change(ModContext ctx, AudioClip source, string suffix, Func<float[], float[]> change)
    {
        AudioClip changed = source;
        try
        {
            float[] data = source != null ? Read(ctx, source) : Array.Empty<float>();
            float[] result = data.Length > 0 ? change(data) : null;
            changed = result != null ? Make(source, source.name + suffix, result) : source;
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn(ctx, Unchanged(source, e.InnerException ?? e));
        }
        catch (UnityException e)
        {
            ModLog.Warn(ctx, Unchanged(source, e));
        }
        catch (Exception e)
        {
            /* last resort: a sound is never worth a mod that does not start */
            ModLog.Warn(ctx, Unchanged(source, e));
        }

        ModLog.Verbose(ctx, $"KyClips.Change: '{suffix}' changed={changed != source}");
        return changed;
    }

    private static float[] Read(ModContext ctx, AudioClip source)
    {
        source.LoadAudioData();
        float[] data = new float[source.samples * source.channels];
        bool read = data.Length > 0 && (bool)GetData.Invoke(source, new object[] { data, 0 });
        if (!read)
        {
            ModLog.Warn(ctx, $"Sound '{source.name}' cannot be read (is it 'Decompress On Load' in Unity?): it is " +
                             $"used unchanged");
        }

        ModLog.Verbose(ctx, $"KyClips.Read: '{source.name}' {data.Length} samples, read={read}");
        return read ? data : Array.Empty<float>();
    }

    private static AudioClip Make(AudioClip source, string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length / source.channels, source.channels, source.frequency, false);
        SetData.Invoke(clip, new object[] { data, 0 });
        clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
        ModLog.Verbose($"KyClips.Make: '{name}' {clip.length} s");
        return clip;
    }

    private static string Unchanged(AudioClip source, Exception e)
    {
        string text = $"Sound '{source.name}' could not be prepared, it is used unchanged - {e.GetType().FullName}: " +
                      e.Message;
        ModLog.Verbose($"KyClips.Unchanged: {text}");
        return text;
    }
}
