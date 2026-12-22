// KyIconRequest.cs - How draws a prefab (KydlCore 1.2.0, D-104)

using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>How <see cref="KyIcons.Render(KyIconRequest)" /> draws a prefab (KydlCore 1.2.0, D-104).</summary>
public sealed class KyIconRequest
{
    /// <summary>A request for <paramref name="target" /> with the defaults.</summary>
    public KyIconRequest(GameObject target)
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyIconRequest.KyIconRequest:30", CoreLog.Brief, "KyIconRequest.KyIconRequest");
        }

        Target = target;
    }

    /// <summary>Camera distance factor (above 1 = more empty border).</summary>
    public float DistanceMultiplier { get; set; } = 1f;

    /// <summary>Camera field of view in degrees (small = almost no perspective).</summary>
    public float FieldOfView { get; set; } = 0.5f;

    /// <summary>Picture height in pixels.</summary>
    public int Height { get; set; } = 128;

    /// <summary>
    ///     Rotation of the prefab in front of the camera (<see cref="KyIcons.Isometric" /> = the isometric view).
    /// </summary>
    public Quaternion Rotation { get; set; } = Quaternion.identity;

    /// <summary>The prefab to draw (only its meshes are drawn).</summary>
    public GameObject Target { get; set; }

    /// <summary>Picture width in pixels.</summary>
    public int Width { get; set; } = 128;
}
