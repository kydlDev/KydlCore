// TestCrowd.cs - Test helper: many of one thing in front of the player, and the frame times meanwhile.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     Test helper for the large-amount tests (KydlCore 1.3.0, D-189: was a copy in 5 mods): puts many pieces or
///     creatures in rows in front of the player, measures the frame times meanwhile and takes all of it away again. A
///     mod keeps one in its test hooks.
/// </summary>
public sealed class TestCrowd
{
    private const float MillisecondsPerSecond = 1000f;

    private readonly List<GameObject> _built = new();
    private readonly int _columns;
    private readonly float _firstRow;
    private readonly List<float> _frames = new();
    private readonly ModContext _log;
    private readonly float _spacing;

    /// <summary>A crowd with this many in a row, this far apart, the first row this far in front (metres).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public TestCrowd(int columns, float spacing, float firstRow)
    {
        _log = ModContexts.For(Assembly.GetCallingAssembly());
        _columns = columns;
        _spacing = spacing;
        _firstRow = firstRow;
        ModLog.Verbose(_log, $"TestCrowd: {columns} in a row, {spacing} m apart, from {firstRow} m");
    }

    /// <summary>What was built, without what is gone already.</summary>
    public IReadOnlyList<GameObject> Built()
    {
        var built = _built.Where(go => go != null).ToList();
        ModLog.Verbose(_log, $"TestCrowd.Built: returns {built.Count}");
        return built;
    }

    /// <summary>The creatures among them that are alive.</summary>
    public IReadOnlyList<Character> Living()
    {
        var living = Built().Select(go => go.GetComponent<Character>()).Where(c => c != null && !c.IsDead()).ToList();
        ModLog.Verbose(_log, $"TestCrowd.Living: returns {living.Count}");
        return living;
    }

    /// <summary>
    ///     Adds <paramref name="count" /> of a prefab behind those already there. Expected outcome: "built N", "Failed:
    ///     ..." for an unknown prefab.
    /// </summary>
    public string Build(string prefab, int count)
    {
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        for (int i = 0; source != null && i < count; i++)
        {
            int place = _built.Count;
            float right = (place % _columns - _columns / 2f) * _spacing;
            float ahead = _firstRow + place / _columns * _spacing;
            _built.Add(Object.Instantiate(source, TestArena.InFront(right, ahead), Quaternion.identity));
        }

        string text = source != null ? $"built {count}" : $"Failed: no prefab {prefab}";
        ModLog.Info(_log, $"TestCrowd: {text} ({prefab}), {_built.Count} in all");
        return text;
    }

    /// <summary>Takes everything away again. Expected outcome: "cleared N".</summary>
    public string Clear()
    {
        IReadOnlyList<GameObject> left = Built();
        foreach (GameObject go in left)
        {
            ZNetScene.instance.Destroy(go);
        }

        _built.Clear();
        ModLog.Info(_log, $"TestCrowd: cleared {left.Count}");
        return $"cleared {left.Count}";
    }

    /// <summary>Starts to measure the frame times for this long. Expected outcome: "watching".</summary>
    public string Watch(int seconds)
    {
        Player.m_localPlayer.StartCoroutine(Measure(seconds));
        ModLog.Verbose(_log, $"TestCrowd.Watch: {seconds} s");
        return "watching";
    }

    /// <summary>
    ///     The frame times of the last <see cref="Watch" />, also written to the log. Expected outcome: mean and
    ///     longest in ms, "no frames" before the first one.
    /// </summary>
    public string Frames(string phase)
    {
        string text = _frames.Count == 0
            ? "no frames"
            : string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.00} ms per frame, longest {2:0.0} ms", phase,
                _frames.Average(), _frames.Max());
        ModLog.Info(_log, $"TestCrowd result, {text}");
        return text;
    }

    private IEnumerator Measure(int seconds)
    {
        _frames.Clear();
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            yield return null;
            _frames.Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
        }

        ModLog.Verbose(_log, $"TestCrowd.Measure: {_frames.Count} frames");
    }
}
