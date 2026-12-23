// SoundRulesBenchmarks.cs - Preparing a mod's own sound clip (from RidingCrop).

using System;
using BenchmarkDotNet.Attributes;
using KydlCore.Core;

namespace KydlCore.Tests.Benchmarks;

/// <summary>
///     Preparing a mod's own sound clip: once per sound at start-up (comparison axis: clip length, 0.5 and 5 seconds of
///     stereo).
/// </summary>
// Runs: game start
[MemoryDiagnoser]
public class SoundRulesBenchmarks
{
    private const int Channels = 2;
    private const int Frequency = 44100;
    private const int LeadIn = 8000;
    private float[] _data;

    [Params(44100, 441000)] public int Samples { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(7);
        _data = new float[Samples];
        for (int i = 0; i < _data.Length; i++)
        {
            double loudness = i < LeadIn ? 0.02 : Math.Exp(-(i - LeadIn) / 20000.0);
            _data[i] = (float)((random.NextDouble() * 2 - 1) * loudness);
        }
    }

    /// <summary>Peak, start and trim: what KyClips.Trim does without Unity.</summary>
    [Benchmark]
    public float[] Trim()
    {
        float peak = KySoundRules.Peak(_data);
        int start = KySoundRules.StartFrame(_data, Channels, Frequency, peak);
        return KySoundRules.Trim(_data, Channels, Frequency, start, peak);
    }

    /// <summary>The gain with its limiter; a gain of 1 keeps the data the same from round to round.</summary>
    [Benchmark]
    public int Amplify()
    {
        return KySoundRules.Amplify(_data, 1f);
    }
}
