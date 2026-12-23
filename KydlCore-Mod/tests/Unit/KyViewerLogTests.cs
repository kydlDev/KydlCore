// KyViewerLogTests.cs - With the debug log on, the pure parts of the 3D view say what they got and what they answer

using System;
using System.Collections.Generic;
using KydlCore.Ui;

namespace KydlCore.Tests.Unit;

/// <summary>With the debug log on, the pure parts of the 3D view say what they got and what they answer.</summary>
[TestFixture]
[NonParallelizable]
public class KyViewerLogTests
{
    private readonly List<string> _lines = new();
    private Func<bool> _debugOn;
    private Action<string> _sink;

    [SetUp]
    public void LogOn()
    {
        _debugOn = UiLog.DebugOn;
        _sink = UiLog.VerboseSink;
        _lines.Clear();
        UiLog.VerboseSink = _lines.Add;
        UiLog.DebugOn = () => true;
    }

    [TearDown]
    public void LogBack()
    {
        UiLog.DebugOn = _debugOn;
        UiLog.VerboseSink = _sink;
    }

    [Test]
    public void TheMathLogsItsAnswers()
    {
        KyViewerMath.FitDistance(1f, 1f, 1f, 30f, 1f, 0f);
        KyViewerMath.ClampPitch(45f, 30f);
        KyViewerMath.ClampPitch(float.NaN, 30f);
        KyViewerMath.WrapYaw(190f);
        KyViewerMath.WrapYaw(float.NaN);
        KyViewerMath.StepZoom(1f, 1f, 2f, 0.5f, 8f);
        KyViewerMath.Orbit(10f, 20f, 3f, out _, out _, out _);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_lines, Does.Contain("KyViewerMath.ClampPitch: returns 30"));
            Assert.That(_lines, Does.Contain("KyViewerMath.ClampPitch: returns 0f - inputs (pitch=NaN, limit=30)"));
            Assert.That(_lines, Does.Contain("KyViewerMath.WrapYaw: returns -170"));
            Assert.That(_lines, Does.Contain("KyViewerMath.WrapYaw: returns 0f - inputs (yaw=NaN)"));
            Assert.That(_lines, Does.Contain("KyViewerMath.StepZoom: returns 2"));
            Assert.That(_lines, Does.Contain("KyViewerMath.Orbit(yawDeg=10, pitchDeg=20, distance=3)"));
        }
    }

    [TestCase(float.NaN, 5f, "returns true - inputs (x=0, y=0, z=0, limit=5)")]
    [TestCase(3f, 5f, "returns false - inputs (x=3, y=0, z=0, limit=5)")]
    [TestCase(3f, 1f, "returns true - inputs (x=1, y=0, z=0, limit=1)")]
    public void ShorteningAMoveIsLogged(float start, float limit, string answer)
    {
        float x = start, y = 0f, z = 0f;
        KyViewerMath.ClampLength(ref x, ref y, ref z, limit);
        Assert.That(_lines, Does.Contain("KyViewerMath.ClampLength: " + answer));
    }

    [Test]
    public void TheViewLogsItsAnswers()
    {
        var orbit = new KyViewerOrbit(new KyViewerSettings { StartYaw = 0f, StartPitch = 0f });
        orbit.Drag(10f, 0f);
        orbit.Drag(float.NaN, 0f);
        orbit.Pan(10f, 0f, 400f);
        orbit.Pan(float.NaN, 0f, 400f);
        orbit.Wheel(1f);
        orbit.Wheel(0f);
        orbit.Reset();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Drag: returns True"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Drag: returns false - inputs (dx=NaN, dy=0)"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Pan: returns True"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Pan: returns false (no usable drag)"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Wheel: returns True"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Wheel: returns false - inputs (deltaY=0)"));
            Assert.That(_lines, Does.Contain("KyViewerOrbit.Reset: returns True"));
        }
    }

    [Test]
    public void TheSettingsLogTheirAnswers()
    {
        KyViewerSettings.Lowest();
        KyViewerSettings highest = KyViewerSettings.Highest();
        highest.Clamp();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_lines, Does.Contain("KyViewerSettings.Lowest()"));
            Assert.That(_lines, Does.Contain("KyViewerSettings.Highest()"));
            Assert.That(_lines, Does.Contain("KyViewerSettings.Clamp: returns 0"));
            Assert.That(highest.ToString(), Does.StartWith("rotate 2 deg/px"));
            Assert.That(_lines, Does.Contain("KyViewerSettings.ToString()"));
        }
    }
}
