// KyMaskTarget.cs - where the metallic / smoothness of a converted HDRP material goes

namespace KydlCore.Core;

/// <summary>Where the HDRP mask map of a converted material is put (see KyMaterialRules.MaskTargetFor).</summary>
public enum KyMaskTarget
{
    /// <summary>No mask map: plain metallic and smoothness values.</summary>
    Scalars = 0,

    /// <summary>The game's piece shader: _MetallicTex (R metal, A smoothness, the HDRP mask layout).</summary>
    PieceTexture = 1,

    /// <summary>Unity's Standard shader: _MetallicGlossMap (and _OcclusionMap).</summary>
    StandardTexture = 2
}
