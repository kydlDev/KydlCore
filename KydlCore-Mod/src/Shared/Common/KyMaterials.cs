// KyMaterials.cs - SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's MaterialReplacer)

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using KydlCore.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-14; idea: AzumattDev's MaterialReplacer). A prefab made in Unity cannot
///     hold the game's own materials and shaders: it names a placeholder material <c>_REPLACE_&lt;game material&gt;</c>
///     and
///     <see cref="SwapMaterials" /> puts the game's real material in its place once the game has loaded;
///     <see cref="SwapShaders" /> gives every material of the prefab one of the game's shaders;
///     <see cref="ConvertHdrp(GameObject, KyShaderKind, KyHdrpOptions)" /> converts materials made for HDRP/Lit (wrong
///     textures and shader in Valheim) to one of the game's shaders. Register in Awake; a prefab registered after the
///     swap ran is swapped at once.
/// </summary>
public static class KyMaterials
{
    private static readonly List<MaterialJob> MaterialJobs = new();
    private static readonly List<ShaderJob> ShaderJobs = new();
    private static readonly List<HdrpJob> HdrpJobs = new();
    private static readonly Dictionary<string, Material> GameMaterials = new();
    private static readonly Dictionary<string, Shader> GameShaders = new();

    /// <summary>True once the swap ran (after the game's ZoneSystem started).</summary>
    public static bool Applied { get; private set; }

    /// <summary>Same as the full overload; jotunnMock take their default values (false).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool SwapMaterials(GameObject prefab)
    {
        ModLog.Verbose("KyMaterials.SwapMaterials: overload without jotunnMock (defaults used)");
        return SwapMaterialsCore(ModContexts.For(Assembly.GetCallingAssembly()), prefab, false);
    }

    /// <summary>
    ///     Every material of <paramref name="prefab" /> whose name starts with <c>_REPLACE_</c> (or <c>JVLmock_</c>
    ///     when <paramref name="jotunnMock" />) becomes the game's material of the name after the prefix. Expected
    ///     outcome: true when the prefab is registered (or swapped at once).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool SwapMaterials(GameObject prefab, bool jotunnMock)
    {
        ModLog.Verbose("KyMaterials.SwapMaterials: capturing the calling mod");
        return SwapMaterialsCore(ModContexts.For(Assembly.GetCallingAssembly()), prefab, jotunnMock);
    }

    private static bool SwapMaterialsCore(ModContext ctx, GameObject prefab, bool jotunnMock)
    {
        bool taken = prefab != null;
        if (taken)
        {
            var job = new MaterialJob { Prefab = prefab, Mock = jotunnMock, Context = ctx };
            MaterialJobs.Add(job);
            if (Applied)
            {
                SwapOneMaterialJob(job);
            }
        }

        ModLog.Verbose(ctx,
            $"KyMaterials.SwapMaterials: '{(prefab == null ? "<none>" : prefab.name)}' mock={jotunnMock} - " +
            $"registered={taken}, swapped at once={taken && Applied}");
        return taken;
    }


    /// <summary>
    ///     Every material of <paramref name="prefab" /> uses the game's shader of <paramref name="kind" />. Expected
    ///     outcome: true when the prefab is registered (or swapped at once).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool SwapShaders(GameObject prefab, KyShaderKind kind)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool taken = prefab != null;
        if (taken)
        {
            var job = new ShaderJob { Prefab = prefab, Kind = kind, Context = ctx };
            ShaderJobs.Add(job);
            if (Applied)
            {
                SwapOneShaderJob(job);
            }
        }

        ModLog.Verbose(ctx,
            $"KyMaterials.SwapShaders: '{(prefab == null ? "<none>" : prefab.name)}' kind={kind} - " +
            $"registered={taken}, swapped at once={taken && Applied}");
        return taken;
    }

    /// <summary>
    ///     Converts every material of <paramref name="prefab" /> made for HDRP/Lit to the game's shader of
    ///     <paramref name="kind" />: colour, normal map and mask map moved to the slots of that shader, the white HDRP
    ///     emission removed. Expected outcome: true when the prefab is registered (or converted at once).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ConvertHdrp(GameObject prefab, KyShaderKind kind, KyHdrpOptions options)
    {
        ModContext ctx = ModContexts.For(Assembly.GetCallingAssembly());
        bool taken = prefab != null;
        if (taken)
        {
            var job = new HdrpJob { Prefab = prefab, Kind = kind, Options = options, Context = ctx };
            HdrpJobs.Add(job);
            if (Applied)
            {
                ConvertOneHdrpJob(job);
            }
        }

        ModLog.Verbose(ctx,
            $"KyMaterials.ConvertHdrp: '{(prefab == null ? "<none>" : prefab.name)}' kind={kind} - " +
            $"registered={taken}, converted at once={taken && Applied}");
        return taken;
    }

    /// <summary>
    ///     Converts one material made for HDRP/Lit to <paramref name="shader" /> now (a shader the mod found itself,
    ///     for example from its own setting). Expected outcome: true when the material was converted (false for a
    ///     missing material or shader, or one that already uses the shader).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool ConvertHdrp(Material material, Shader shader, KyHdrpOptions options)
    {
        bool converted = KyHdrpConversion.Convert(material, shader, options);
        ModLog.Verbose(ModContexts.For(Assembly.GetCallingAssembly()),
            $"KyMaterials.ConvertHdrp: '{(material == null ? "<none>" : material.name)}' - converted={converted}");
        return converted;
    }

    /// <summary>
    ///     Called once when the game's ZoneSystem started (MaterialPatches). Runs every registered job. Expected
    ///     outcome: the number of jobs run (0 on a server without a graphics device).
    /// </summary>
    internal static int Apply()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Applied)
        {
            ModLog.Verbose(
                $"KyMaterials.Apply: nothing to do - no graphics device or done already (applied={Applied})");
            return 0;
        }

        CollectGameMaterials();
        CollectGameShaders();
        foreach (MaterialJob job in MaterialJobs)
        {
            SwapOneMaterialJob(job);
        }

        foreach (ShaderJob job in ShaderJobs)
        {
            SwapOneShaderJob(job);
        }

        foreach (HdrpJob job in HdrpJobs)
        {
            ConvertOneHdrpJob(job);
        }

        Applied = true;
        int ran = MaterialJobs.Count + ShaderJobs.Count + HdrpJobs.Count;
        ModLog.Info(
            $"KyMaterials.Apply: {MaterialJobs.Count} material, {ShaderJobs.Count} shader and {HdrpJobs.Count} " +
            $"HDRP job(s) done " +
            $"({GameMaterials.Count} game materials, {GameShaders.Count} shaders known)");
        return ran;
    }

    private static void CollectGameMaterials()
    {
        foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
        {
            GameMaterials[material.name] = material;
        }

        ModLog.Verbose($"KyMaterials.CollectGameMaterials: {GameMaterials.Count} materials");
    }

    private static void CollectGameShaders()
    {
        foreach (AssetBundle bundle in Resources.FindObjectsOfTypeAll<AssetBundle>())
        {
            AddShadersOf(bundle);
        }

        ModLog.Verbose($"KyMaterials.CollectGameShaders: {GameShaders.Count} shaders");
    }

    private static void AddShadersOf(AssetBundle bundle)
    {
        try
        {
            Shader[] shaders = bundle.LoadAllAssets<Shader>();
            foreach (Shader shader in shaders)
            {
                GameShaders[shader.name] = shader;
            }

            ModLog.Verbose($"KyMaterials.AddShadersOf: '{bundle.name}' - {shaders.Length} shader(s)");
        }
        catch (Exception e)
        {
            // Streamed scene bundles cannot load assets: they hold no shaders, so skipping them loses nothing.
            ModLog.Verbose($"KyMaterials.AddShadersOf: '{bundle.name}' skipped - {e.GetType().Name}");
        }
    }

    private static void SwapOneMaterialJob(MaterialJob job)
    {
        if (job.Prefab == null)
        {
            ModLog.Verbose(job.Context, "KyMaterials.SwapOneMaterialJob: prefab is gone - skipped");
            return;
        }

        int replaced = 0;
        foreach (Renderer renderer in job.Prefab.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material swapped = ReplacementFor(materials[i], job);
                if (swapped != materials[i])
                {
                    materials[i] = swapped;
                    replaced++;
                }
            }

            renderer.sharedMaterials = materials;
        }

        ModLog.Verbose(job.Context, $"KyMaterials: '{job.Prefab.name}' - {replaced} material(s) replaced");
    }

    private static Material ReplacementFor(Material original, MaterialJob job)
    {
        Material result = original;
        if (original != null && KyMaterialRules.IsPlaceholder(original.name, job.Mock))
        {
            string wanted = KyMaterialRules.GameMaterialName(original.name, job.Mock);
            if (GameMaterials.TryGetValue(wanted, out Material found))
            {
                result = found;
            }
            else
            {
                ModLog.Warn(job.Context, $"KyMaterials: no game material named '{wanted}' for '{job.Prefab.name}'");
            }
        }

        ModLog.Verbose(job.Context,
            $"KyMaterials.ReplacementFor: '{(original == null ? "<none>" : original.name)}' -> " +
            $"'{(result == null ? "<none>" : result.name)}'");
        return result;
    }

    private static int SwapRendererShader(Renderer renderer, Shader shader)
    {
        int changed = 0;
        foreach (Material material in renderer.sharedMaterials)
        {
            if (material != null && material.shader != shader)
            {
                material.shader = shader;
                changed++;
            }
        }

        ModLog.Verbose($"KyMaterials.SwapRendererShader: '{renderer.name}' changed={changed}");
        return changed;
    }

    private static void SwapOneShaderJob(ShaderJob job)
    {
        if (job.Prefab == null)
        {
            ModLog.Verbose(job.Context, "KyMaterials.SwapOneShaderJob: prefab is gone - skipped");
            return;
        }

        string wanted = KyMaterialRules.ShaderName(job.Kind);
        GameShaders.TryGetValue(wanted, out Shader shader);
        int changed = 0;
        if (shader != null)
        {
            foreach (Renderer renderer in job.Prefab.GetComponentsInChildren<Renderer>(true))
            {
                changed += SwapRendererShader(renderer, shader);
            }
        }

        ModLog.Verbose(job.Context,
            $"KyMaterials: '{job.Prefab.name}' shader '{wanted}' - found={shader != null}, {changed} material(s) " +
            $"changed");
    }

    private static void ConvertOneHdrpJob(HdrpJob job)
    {
        if (job.Prefab == null)
        {
            ModLog.Verbose(job.Context, "KyMaterials.ConvertOneHdrpJob: prefab is gone - skipped");
            return;
        }

        string wanted = KyMaterialRules.ShaderName(job.Kind);
        GameShaders.TryGetValue(wanted, out Shader shader);
        int converted = 0;
        if (shader != null)
        {
            foreach (Renderer renderer in job.Prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    converted += KyHdrpConversion.Convert(material, shader, job.Options) ? 1 : 0;
                }
            }
        }

        ModLog.Verbose(job.Context,
            $"KyMaterials: '{job.Prefab.name}' HDRP to '{wanted}' - found={shader != null}, {converted} " +
            $"material(s) converted");
    }

    private sealed class HdrpJob
    {
        internal ModContext Context;
        internal KyShaderKind Kind;
        internal KyHdrpOptions Options;
        internal GameObject Prefab;
    }

    private sealed class MaterialJob
    {
        internal ModContext Context;
        internal bool Mock;
        internal GameObject Prefab;
    }

    private sealed class ShaderJob
    {
        internal ModContext Context;
        internal KyShaderKind Kind;
        internal GameObject Prefab;
    }
}
