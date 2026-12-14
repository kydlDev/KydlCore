// KyShaderKind.cs - Which of the game's own shaders a mod prefab should use (KyMaterials.SwapShaders)

namespace KydlCore.Core;

/// <summary>
///     Which of the game's own shaders a mod prefab should use (KyMaterials.SwapShaders). Pure data (unit-tested through
///     <see cref="KyMaterialRules.ShaderName" />).
/// </summary>
public enum KyShaderKind
{
    /// Building pieces (Custom/Piece).
    Piece,

    /// Trees and plants (Custom/Vegetation).
    Vegetation,

    /// Rocks (Custom/StaticRock).
    StaticRock,

    /// Rugs and cloth (Custom/Rug).
    Rug,

    /// Grass (Custom/Grass).
    Grass,

    /// Creatures (Custom/Creature).
    Creature,

    /// The Standard shader of Unity.
    Standard
}
