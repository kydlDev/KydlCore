// KySoundRules.cs - Sample maths for a mod's own sounds (pure): cutting the quiet lead-in and making a clip louder.

using System;

namespace KydlCore.Core;

/// <summary>
///     Sample maths for a mod's own sounds (KyClips, without Unity; from RidingCrop and WhipItUp): the cut of the quiet
///     lead-in and a gain with a soft limiter. Samples are interleaved (left, right, left ...), from -1 to 1.
/// </summary>
public static class KySoundRules
{
    private const float Knee = 0.7f;
    private const float OnsetShare = 0.1f;
    private const float LoudestPeak = 0.98f;
    private const float SilentPeak = 0.0001f;
    private const int KeepBeforePartOfSecond = 200;
    private const int FadeMilliseconds = 3;
    private const int MillisecondsPerSecond = 1000;

    /// <summary>Is a clip with this peak silent?</summary>
    public static bool IsSilent(float peak)
    {
        bool silent = peak < SilentPeak;
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KySoundRules.IsSilent: peak {peak} = {silent}");
        }

        return silent;
    }

    /// <summary>The highest level in the samples. Expected outcome: 0 for no samples.</summary>
    public static float Peak(float[] data)
    {
        float peak = 0f;
        foreach (float sample in data)
        {
            peak = Math.Max(peak, Math.Abs(sample));
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KySoundRules.Peak: {data.Length} samples, returns {peak}");
        }

        return peak;
    }

    /// <summary>
    ///     The frame a sound is played from: 5 ms before the first sample that reaches a tenth of the peak (-20 dB).
    ///     Expected outcome: 0 when it starts at once.
    /// </summary>
    public static int StartFrame(float[] data, int channels, int frequency, float peak)
    {
        int loud = Math.Max(0, Array.FindIndex(data, sample => Math.Abs(sample) >= OnsetShare * peak));
        int start = Math.Max(0, loud / channels - frequency / KeepBeforePartOfSecond);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KySoundRules.StartFrame: loud from sample {loud}, returns frame {start}");
        }

        return start;
    }

    /// <summary>
    ///     The samples from <paramref name="startFrame" /> on, as loud as they can be, with a 3 ms fade-in so the cut
    ///     cannot click. Expected outcome: new samples, never above 1; a clip is never made quieter.
    /// </summary>
    public static float[] Trim(float[] data, int channels, int frequency, int startFrame, float peak)
    {
        float gain = Math.Max(1f, LoudestPeak / peak);
        int fadeFrames = Math.Max(1, frequency * FadeMilliseconds / MillisecondsPerSecond);
        int skipped = startFrame * channels;
        float[] kept = new float[data.Length - skipped];
        for (int i = 0; i < kept.Length; i++)
        {
            float fade = Math.Min(1f, (float)(i / channels) / fadeFrames);
            kept[i] = Math.Max(-1f, Math.Min(1f, data[skipped + i] * gain * fade));
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KySoundRules.Trim: gain {gain}, cut {skipped} of {data.Length} samples");
        }

        return kept;
    }

    /// <summary>
    ///     Makes every sample louder, in place; levels above 0.7 are bent towards 1 instead of being cut off. Expected
    ///     outcome: how many samples the limiter changed.
    /// </summary>
    public static int Amplify(float[] data, float gain)
    {
        int limited = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float level = Math.Abs(data[i]) * gain;
            if (level > Knee)
            {
                limited++;
                level = Knee + (1f - Knee) * (float)Math.Tanh((level - Knee) / (1f - Knee));
            }

            data[i] = data[i] < 0f ? -level : level;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KySoundRules.Amplify: gain {gain}, limited {limited} of {data.Length} samples");
        }

        return limited;
    }
}
