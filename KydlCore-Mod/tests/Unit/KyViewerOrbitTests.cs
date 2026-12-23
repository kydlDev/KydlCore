// KyViewerOrbitTests.cs - Turning, moving and zooming the 3D view: every single change, bad input and the log lines

using System;
using System.Collections.Generic;
using KydlCore.Ui;

namespace KydlCore.Tests.Unit;

/// <summary>Turning, moving and zooming the 3D view: every single change, bad input and the log lines.</summary>
[TestFixture]
public class KyViewerOrbitTests
{
    private const float Eps = 1e-4f;
    private const string Front = "yaw 0 deg, pitch 0 deg, zoom x1, pan (0, 0, 0) view heights";

    private static KyViewerOrbit Make(List<string> log, float yaw = 0f, float pitch = 0f, float panLimit = 3f)
    {
        var settings = new KyViewerSettings
        {
            StartYaw = yaw,
            StartPitch = pitch,
            PanLimit = panLimit,
            PanSpeed = 1f,
            RotateSpeed = 0.5f
        };
        return new KyViewerOrbit(settings, log.Add);
    }

    [Test]
    public void TheStartViewIsLogged_AndASecondResetSaysSo()
    {
        var log = new List<string>();
        KyViewerOrbit orbit = Make(log);
        bool again = orbit.Reset();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(again, Is.False);
            Assert.That(log, Is.EqualTo(new[]
            {
                "KyViewerOrbit: reset to " + Front,
                "KyViewerOrbit: reset to " + Front + " (already there)"
            }));
        }
    }

    [TestCase(20f, 0f, 0f, 0f, 0f, TestName = "only the yaw")]
    [TestCase(0f, 20f, 0f, 0f, 0f, TestName = "only the pitch")]
    [TestCase(0f, 0f, 1f, 0f, 0f, TestName = "only the zoom")]
    [TestCase(0f, 0f, 0f, 100f, 0f, TestName = "only moved sideways")]
    [TestCase(0f, 0f, 0f, 0f, 100f, TestName = "only moved up")]
    public void ResetNoticesOneChange(float turn, float tilt, float steps, float right, float down)
    {
        KyViewerOrbit orbit = Make(new List<string>());
        orbit.Drag(turn, tilt);
        orbit.StepZoom(steps);
        orbit.Pan(right, down, 400f);
        bool changed = orbit.Reset();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.True);
            Assert.That(orbit.ToString(), Is.EqualTo(Front));
        }
    }

    [Test]
    public void ADragTurnsByTheRotateSpeed()
    {
        KyViewerOrbit orbit = Make(new List<string>());
        orbit.Drag(10f, 20f);
        Assert.That(orbit.ToString(), Is.EqualTo("yaw -5 deg, pitch 10 deg, zoom x1, pan (0, 0, 0) view heights"));
    }

    [TestCase(float.NaN, 5f)]
    [TestCase(5f, float.NaN)]
    public void ADragWithoutANumberIsIgnored(float dx, float dy)
    {
        var log = new List<string>();
        KyViewerOrbit orbit = Make(log);
        log.Clear();
        bool changed = orbit.Drag(dx, dy);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.False);
            Assert.That(orbit.ToString(), Is.EqualTo(Front));
            Assert.That(log, Is.EqualTo(new[] { "KyViewerOrbit: drag with NaN ignored" }));
        }
    }

    [TestCase(float.NaN, 0f, 400f, "pan with NaN ignored")]
    [TestCase(0f, float.NaN, 400f, "pan with NaN ignored")]
    [TestCase(10f, 0f, 0.5f, "pan ignored, frame height 0.5 px is not usable")]
    [TestCase(10f, 0f, float.NaN, "pan ignored, frame height NaN px is not usable")]
    [TestCase(10f, 0f, float.PositiveInfinity, "pan ignored, frame height Infinity px is not usable")]
    public void AMoveWithBadNumbersIsIgnored(float dx, float dy, float frame, string why)
    {
        var log = new List<string>();
        KyViewerOrbit orbit = Make(log);
        log.Clear();
        bool changed = orbit.Pan(dx, dy, frame);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.False);
            Assert.That(orbit.ToString(), Is.EqualTo(Front));
            Assert.That(log, Is.EqualTo(new[] { "KyViewerOrbit: " + why }));
        }
    }

    [Test]
    public void AFrameOfOnePixelIsStillUsable()
    {
        Assert.That(Make(new List<string>()).Pan(1f, 0f, 1f), Is.True);
    }

    [Test]
    public void AMoveFollowsBothAxesOfATurnedView()
    {
        KyViewerOrbit orbit = Make(new List<string>(), 30f, 40f);
        orbit.Pan(40f, 100f, 400f);
        (float rx, float ry, float rz, float ux, float uy, float uz) = KyViewerMath.CameraAxes(30f, 40f);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(orbit.PanX, Is.EqualTo(ux * 0.25f - rx * 0.1f).Within(Eps));
            Assert.That(orbit.PanY, Is.EqualTo(uy * 0.25f - ry * 0.1f).Within(Eps));
            Assert.That(orbit.PanZ, Is.EqualTo(uz * 0.25f - rz * 0.1f).Within(Eps));
        }
    }

    [TestCase(200f, 0f)]
    [TestCase(0f, 200f)]
    public void AMoveToTheOtherSideIsAChange(float dx, float dy)
    {
        KyViewerOrbit orbit = Make(new List<string>());
        orbit.Pan(dx, dy, 400f);
        Assert.That(orbit.Pan(-2f * dx, -2f * dy, 400f), Is.True);
    }

    [Test]
    public void AMoveAtTheLimitIsLoggedAndChangesNothing()
    {
        var log = new List<string>();
        KyViewerOrbit orbit = Make(log, panLimit: 0.5f);
        orbit.Pan(1000f, 0f, 400f);
        log.Clear();
        bool changed = orbit.Pan(1000f, 0f, 400f);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.False);
            Assert.That(log, Is.EqualTo(new[]
            {
                "KyViewerOrbit: pan at the limit (0.5 view heights), view yaw 0 deg, pitch 0 deg, zoom x1, pan " +
                "(-0.5, 0, 0) view heights"
            }));
        }
    }

    [Test]
    public void ZoomStepsAreLogged_AlsoAtTheLimit()
    {
        var log = new List<string>();
        KyViewerOrbit orbit = Make(log);
        log.Clear();
        bool first = orbit.StepZoom(1f);
        orbit.StepZoom(50f);
        bool last = orbit.StepZoom(2f);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.True);
            Assert.That(last, Is.False);
            Assert.That(log[0], Is.EqualTo("KyViewerOrbit: zoom 1 -> 1.2 (1 step(s), range 0.5..8)"));
            Assert.That(log[2], Is.EqualTo("KyViewerOrbit: zoom 8 -> 8 (2 step(s), range 0.5..8) - at the limit"));
        }
    }

    [Test]
    public void FitDistance_IsTheWorstTurnOfATallModel()
    {
        double flat = 1.1 / Math.Tan(Math.PI / 6.0);
        double expected = 2.0 * Math.Sqrt(flat * flat + 1.0);
        Assert.That(KyViewerMath.FitDistance(0.1f, 2f, 2f, 60f, 1f, 0.1f), Is.EqualTo(expected).Within(Eps));
    }

    [TestCase(0f)]
    [TestCase(1f)]
    [TestCase(179f)]
    [TestCase(500f)]
    [TestCase(float.NaN)]
    public void FitDistance_AFieldOfViewThatCannotBe_CountsAsThirtyDegrees(float fov)
    {
        float usual = KyViewerMath.FitDistance(1f, 1f, 1f, 30f, 1f, 0f);
        Assert.That(KyViewerMath.FitDistance(1f, 1f, 1f, fov, 1f, 0f), Is.EqualTo(usual));
    }

    [Test]
    public void FitDistance_UsesTheFieldOfViewItGets()
    {
        float usual = KyViewerMath.FitDistance(1f, 1f, 1f, 30f, 1f, 0f);
        Assert.That(KyViewerMath.FitDistance(1f, 1f, 1f, 50f, 1f, 0f), Is.LessThan(usual));
    }

    [TestCase(45f, float.NaN, 0f)]
    [TestCase(float.NaN, 30f, 0f)]
    public void ClampPitch_WithoutANumberIsLevel(float pitch, float limit, float expected)
    {
        Assert.That(KyViewerMath.ClampPitch(pitch, limit), Is.EqualTo(expected));
    }

    [TestCase(float.NaN, 0f)]
    [TestCase(float.PositiveInfinity, 0f)]
    [TestCase(-180f, 180f)]
    [TestCase(180f, 180f)]
    [TestCase(-540f, 180f)]
    public void WrapYaw_HasOneNameForTheBack_AndZeroForNoNumber(float yaw, float expected)
    {
        Assert.That(KyViewerMath.WrapYaw(yaw), Is.EqualTo(expected));
    }

    [TestCase(1f, -100f, 1.2f, 0f, 8f, 0.01f, TestName = "a smallest zoom of 0 counts as 0.01")]
    [TestCase(1f, -100f, 1.2f, -5f, 8f, 0.01f, TestName = "a smallest zoom below 0 counts as 0.01")]
    [TestCase(1f, 50f, 1.2f, 2f, 1f, 2f, TestName = "a largest zoom below the smallest counts as the smallest")]
    [TestCase(2f, 1f, 0.5f, 0.5f, 8f, 2f, TestName = "a step below 1 changes nothing")]
    [TestCase(0f, 0f, 1.2f, 0.5f, 8f, 1f, TestName = "a zoom of 0 counts as 1")]
    [TestCase(-3f, 0f, 1.2f, 0.5f, 8f, 1f, TestName = "a zoom below 0 counts as 1")]
    [TestCase(float.PositiveInfinity, 0f, 1.2f, 0.5f, 8f, 1f, TestName = "an endless zoom counts as 1")]
    [TestCase(2f, float.NaN, 1.2f, 0.5f, 8f, 2f, TestName = "no number of steps changes nothing")]
    public void StepZoom_BadNumbers(float zoom, float steps, float factor, float min, float max, float expected)
    {
        Assert.That(KyViewerMath.StepZoom(zoom, steps, factor, min, max), Is.EqualTo(expected).Within(Eps));
    }

    [TestCase(5f, false, 3f)]
    [TestCase(2.5f, true, 1.5f)]
    [TestCase(float.NaN, true, 0f)]
    [TestCase(-1f, true, 0f)]
    public void ClampLength_ShortensOnlyWhatIsTooLong(float limit, bool shortened, float expectedX)
    {
        float x = 3f, y = 4f, z = 0f;
        bool result = KyViewerMath.ClampLength(ref x, ref y, ref z, limit);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(shortened));
            Assert.That(x, Is.EqualTo(expectedX).Within(Eps));
        }
    }
}
