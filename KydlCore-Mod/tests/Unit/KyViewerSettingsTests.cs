// KyViewerSettingsTests.cs - The values of the 3D view are put into their ranges, and the log says which and why

using System.Collections.Generic;
using KydlCore.Ui;

namespace KydlCore.Tests.Unit;

/// <summary>The values of the 3D view are put into their ranges, and the log says which and why.</summary>
[TestFixture]
public class KyViewerSettingsTests
{
    private const float TooMuch = 1000000f;

    [Test]
    public void EveryValueThatIsTooLargeIsNamedInTheLog()
    {
        var settings = new KyViewerSettings
        {
            RotateSpeed = TooMuch,
            ZoomStep = TooMuch,
            ZoomMax = TooMuch,
            ZoomMin = TooMuch,
            PitchLimit = TooMuch,
            FrameHeight = TooMuch,
            Margin = TooMuch,
            StartYaw = TooMuch,
            StartPitch = TooMuch,
            PanSpeed = TooMuch,
            PanLimit = TooMuch,
            KeyLight = TooMuch,
            FillLight = TooMuch,
            Ambient = TooMuch
        };
        var log = new List<string>();
        int changed = settings.Clamp(log.Add);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.EqualTo(14));
            Assert.That(log, Is.EqualTo(new[]
            {
                "KyViewerSettings: RotateSpeed 1000000 is outside 0.05..2, using 2",
                "KyViewerSettings: ZoomStep 1000000 is outside 1.02..2, using 2",
                "KyViewerSettings: ZoomMax 1000000 is outside 1..20, using 20",
                "KyViewerSettings: ZoomMin 1000000 is outside 0.2..1, using 1",
                "KyViewerSettings: PitchLimit 1000000 is outside 0..89, using 89",
                "KyViewerSettings: FrameHeight 1000000 is outside 200..800, using 800",
                "KyViewerSettings: Margin 1000000 is outside 0..0.5, using 0.5",
                "KyViewerSettings: StartYaw 1000000 is outside -180..180, using 180",
                "KyViewerSettings: StartPitch 1000000 is outside -89..89, using 89",
                "KyViewerSettings: PanSpeed 1000000 is outside 0.2..3, using 3",
                "KyViewerSettings: PanLimit 1000000 is outside 0..3, using 3",
                "KyViewerSettings: KeyLight 1000000 is outside 0..2, using 2",
                "KyViewerSettings: FillLight 1000000 is outside 0..1.5, using 1.5",
                "KyViewerSettings: Ambient 1000000 is outside 0..1, using 1",
                "KyViewerSettings: rotate 2 deg/px, zoom step x2, zoom 1..20, pitch limit 89 deg, frame 800 px, " +
                "margin 0.5, start yaw 180 / pitch 89 deg, pan speed x3, pan limit 3 view heights, light key 2 / " +
                "fill 1.5 / ambient 1 (14 value(s) put into range)"
            }));
        }
    }

    [TestCase(-45f, -30f, 1)]
    [TestCase(45f, 30f, 1)]
    [TestCase(-30f, -30f, 0)]
    [TestCase(30f, 30f, 0)]
    public void TheStartPitchStaysWithinThePitchLimit(float start, float expected, int changes)
    {
        var settings = new KyViewerSettings { PitchLimit = 30f, StartPitch = start };
        var log = new List<string>();
        int changed = settings.Clamp(log.Add);
        string line = $"KyViewerSettings: StartPitch {start} is outside PitchLimit 30, using {expected}";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changed, Is.EqualTo(changes));
            Assert.That(settings.StartPitch, Is.EqualTo(expected));
            Assert.That(log.Contains(line), Is.EqualTo(changes == 1));
        }
    }
}
