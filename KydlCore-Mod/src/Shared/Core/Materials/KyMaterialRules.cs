// KyMaterialRules.cs - pure part of KyMaterials: which material / shader name a prefab asks for.

using System;

namespace KydlCore.Core;

/// <summary>
///     The pure part of KyMaterials (unit-tested). A prefab built in Unity names a placeholder material
///     <c>_REPLACE_&lt;game material&gt;</c> (or <c>JVLmock_...</c> for a Jotunn mock); the game's real material of
///     that name takes its place when the game has loaded.
/// </summary>
public static class KyMaterialRules
{
    private const string InstanceSuffix = " (Instance)";

    /// <summary>The prefix of a placeholder material.</summary>
    public static string ReplacePrefix { get; } = "_REPLACE_";

    /// <summary>The prefix of a Jotunn mock material.</summary>
    public static string MockPrefix { get; } = "JVLmock_";

    /// <summary>
    ///     Expected outcome: true when <paramref name="materialName" /> is a placeholder of the asked kind.
    /// </summary>
    public static bool IsPlaceholder(string materialName, bool mock)
    {
        string prefix = mock ? MockPrefix : ReplacePrefix;
        bool placeholder = materialName != null && materialName.StartsWith(prefix, StringComparison.Ordinal);
        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMaterialRules.IsPlaceholder: '{materialName}' mock={mock} -> {placeholder}");
        }

        return placeholder;
    }

    /// <summary>
    ///     The name of the game's material a placeholder stands for: prefix and " (Instance)" removed. Expected
    ///     outcome: that name ("" for null).
    /// </summary>
    public static string GameMaterialName(string materialName, bool mock)
    {
        string prefix = mock ? MockPrefix : ReplacePrefix;
        string name = (materialName ?? "").Replace(InstanceSuffix, "");
        if (name.StartsWith(prefix, StringComparison.Ordinal))
        {
            name = name.Substring(prefix.Length);
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMaterialRules.GameMaterialName: '{materialName}' mock={mock} -> '{name}'");
        }

        return name;
    }

    /// <summary>
    ///     Where the mask map of an HDRP material goes on the new shader. Expected outcome: Scalars when the mask is
    ///     not wanted or missing or the shader has no slot for it; else the piece slot, else the Standard slot.
    /// </summary>
    public static KyMaskTarget MaskTargetFor(bool useMask, bool hasMask, bool hasMetallicTex, bool hasGlossMap)
    {
        KyMaskTarget target = KyMaskTarget.Scalars;
        if (useMask && hasMask && hasMetallicTex)
        {
            target = KyMaskTarget.PieceTexture;
        }
        else if (useMask && hasMask && hasGlossMap)
        {
            target = KyMaskTarget.StandardTexture;
        }
        else
        {
            // the mask is not wanted, missing, or the shader has no slot for it: it stays on the scalars
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMaterialRules.MaskTargetFor: use={useMask} mask={hasMask} piece={hasMetallicTex} " +
                            $"standard={hasGlossMap} -> {target}");
        }

        return target;
    }

    /// <summary>Expected outcome: the name of the game's shader for <paramref name="kind" />.</summary>
    public static string ShaderName(KyShaderKind kind)
    {
        string name;
        switch (kind)
        {
            case KyShaderKind.Piece:
                name = "Custom/Piece";
                break;
            case KyShaderKind.Vegetation:
                name = "Custom/Vegetation";
                break;
            case KyShaderKind.StaticRock:
                name = "Custom/StaticRock";
                break;
            case KyShaderKind.Rug:
                name = "Custom/Rug";
                break;
            case KyShaderKind.Grass:
                name = "Custom/Grass";
                break;
            case KyShaderKind.Creature:
                name = "Custom/Creature";
                break;
            default:
                name = "Standard";
                break;
        }

        if (CoreLog.IsOn())
        {
            CoreLog.Verbose($"KyMaterialRules.ShaderName: {kind} -> '{name}'");
        }

        return name;
    }
}
