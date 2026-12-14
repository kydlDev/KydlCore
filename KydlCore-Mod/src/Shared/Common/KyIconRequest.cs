// KyIconRequest.cs - How draws a prefab (KydlCore 1.2.0, D-104)

using UnityEngine;
using KydlCore.Core;

namespace KydlCore.Common;

/// <summary>How <see cref="KyIcons.Render(KyIconRequest)" /> draws a prefab (KydlCore 1.2.0, D-104).</summary>
public sealed class KyIconRequest
{
    private const string LogKyIconRequestKyIconRequest30 = "KyIconRequest.KyIconRequest:30";
    private const string LogKyIconRequestKyIconRequest = "KyIconRequest.KyIconRequest";

    /// <summary>Camera distance factor (above 1 = more empty border).</summary>
    public float DistanceMultiplier = 1f;

    /// <summary>Camera field of view in degrees (small = almost no perspective).</summary>
    public float FieldOfView = 0.5f;

    /// <summary>Picture height in pixels.</summary>
    public int Height = 128;

    /// <summary>
    ///     Rotation of the prefab in front of the camera (<see cref="KyIcons.Isometric" /> = the isometric view).
    /// </summary>
    public Quaternion Rotation = Quaternion.identity;

    /// <summary>The prefab to draw (only its meshes are drawn).</summary>
    public GameObject Target;

    /// <summary>Picture width in pixels.</summary>
    public int Width = 128;

    /// <summary>A request for <paramref name="target" /> with the defaults.</summary>
    public KyIconRequest(GameObject target)
    {
        ModLog.Every(LogKyIconRequestKyIconRequest30, CoreLog.Brief, LogKyIconRequestKyIconRequest);
        Target = target;
    }
}
