// KyHdrpOptions.cs - the choices of KyMaterials.ConvertHdrp

namespace KydlCore.Common;

/// <summary>
///     The choices of <see cref="KyMaterials.ConvertHdrp(UnityEngine.Material, UnityEngine.Shader, KyHdrpOptions)" />.
///     The defaults are what DrainTarPit's own conversion did.
/// </summary>
public sealed class KyHdrpOptions
{
    /// <summary>
    ///     Use the HDRP mask map (R metallic, A smoothness) when the shader has a slot for it; false = plain metallic
    ///     and smoothness values read from the HDRP material. Default true.
    /// </summary>
    public bool UseMaskMap { get; set; } = true;
}
