// KyHdrpConversion.cs - the Unity part of KyMaterials.ConvertHdrp (from DrainTarPit's MaterialFixer, KydlCore 1.3.0)

using KydlCore.Core;
using UnityEngine;

namespace KydlCore.Common;

/// <summary>
///     A material made for HDRP/Lit (not in Valheim) put on a game shader: _BaseColorMap -> _MainTex and the tint,
///     _NormalMap -> _BumpMap (the maps are already in Unity's DXT5nm layout: no re-swizzle), _MaskMap -> the shader's
///     metallic slot (HDRP mask R = metal, A = smoothness: same layout, no repack) and the white emission HDRP leaves
///     behind forced to black (else the model glows white).
/// </summary>
internal static class KyHdrpConversion
{
    private const float DefaultSmoothness = 0.3f;

    /// <summary>
    ///     Converts <paramref name="m" /> to <paramref name="shader" />. Expected outcome: true when the material was
    ///     converted (false for a missing material or shader, or one that already uses the shader).
    /// </summary>
    internal static bool Convert(Material m, Shader shader, KyHdrpOptions options)
    {
        bool convert = m != null && shader != null && m.shader != shader;
        if (convert)
        {
            // read everything from the HDRP material before swapping the shader
            Texture albedo = Tex(m, "_BaseColorMap") ?? Tex(m, "_MainTex");
            Texture normal = Tex(m, "_NormalMap");
            Texture mask = Tex(m, "_MaskMap");
            Color tint = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            float metallic = FloatOr(m, "_Metallic", 0f);
            float smooth = FloatOr(m, "_Smoothness", DefaultSmoothness);
            float normalScale = FloatOr(m, "_NormalScale", 1f);

            m.shader = shader;
            m.shaderKeywords = new string[0]; // drop the HDRP keywords (_MASKMAP, _NORMALMAP_TANGENT_SPACE, ...)
            ColourMaps(m, albedo, normal, tint, normalScale);
            NoEmission(m);
            MaskOrScalars(m, mask, metallic, smooth, options == null || options.UseMaskMap);
        }

        ModLog.Verbose($"KyHdrpConversion.Convert: '{(m == null ? "<none>" : m.name)}' -> converted={convert}");
        return convert;
    }

    private static Texture Tex(Material m, string property)
    {
        Texture texture = m.HasProperty(property) ? m.GetTexture(property) : null;
        ModLog.Verbose($"KyHdrpConversion.Tex: '{m.name}' {property} -> {(texture == null ? "<none>" : texture.name)}");
        return texture;
    }

    private static float FloatOr(Material m, string property, float fallback)
    {
        float value = m.HasProperty(property) ? m.GetFloat(property) : fallback;
        ModLog.Verbose($"KyHdrpConversion.FloatOr: '{m.name}' {property} -> {value}");
        return value;
    }

    private static void SetFloat(Material m, string property, float value)
    {
        bool present = m.HasProperty(property);
        if (present)
        {
            m.SetFloat(property, value);
        }

        ModLog.Verbose($"KyHdrpConversion.SetFloat: '{m.name}' {property}={value} present={present}");
    }

    private static void ColourMaps(Material m, Texture albedo, Texture normal, Color tint, float normalScale)
    {
        if (m.HasProperty("_MainTex"))
        {
            m.SetTexture("_MainTex", albedo);
        }

        if (m.HasProperty("_Color"))
        {
            m.SetColor("_Color", tint);
        }

        if (normal != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            SetFloat(m, "_BumpScale", normalScale);
            m.EnableKeyword("_NORMALMAP");
        }

        ModLog.Verbose($"KyHdrpConversion.ColourMaps: '{m.name}' albedo={albedo != null} normal={normal != null}");
    }

    private static void NoEmission(Material m)
    {
        if (m.HasProperty("_EmissionColor"))
        {
            m.SetColor("_EmissionColor", Color.black);
        }

        if (m.HasProperty("_EmissionMap"))
        {
            m.SetTexture("_EmissionMap", null);
        }

        m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_MetalColor"))
        {
            m.SetColor("_MetalColor", Color.white);
        }

        ModLog.Verbose($"KyHdrpConversion.NoEmission: '{m.name}' emission off");
    }

    private static void MaskOrScalars(Material m, Texture mask, float metallic, float smooth, bool useMask)
    {
        KyMaskTarget target = KyMaterialRules.MaskTargetFor(useMask, mask != null, m.HasProperty("_MetallicTex"),
            m.HasProperty("_MetallicGlossMap"));
        switch (target)
        {
            case KyMaskTarget.PieceTexture:
                m.SetTexture("_MetallicTex", mask);
                SetFloat(m, "_Metallic", 1f);
                SetFloat(m, "_MetallicAlphaGloss", 1f);
                SetFloat(m, "_Glossiness", 1f);
                break;
            case KyMaskTarget.StandardTexture:
                m.SetTexture("_MetallicGlossMap", mask);
                m.EnableKeyword("_METALLICGLOSSMAP");
                SetFloat(m, "_GlossMapScale", 1f);
                if (m.HasProperty("_OcclusionMap"))
                {
                    m.SetTexture("_OcclusionMap", mask);
                }

                break;
            default:
                SetFloat(m, "_Metallic", metallic);
                SetFloat(m, "_Glossiness", smooth);
                break;
        }

        ModLog.Verbose($"KyHdrpConversion.MaskOrScalars: '{m.name}' target={target} metallic={metallic} " +
                       $"smooth={smooth}");
    }
}
