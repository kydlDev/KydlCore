// KyOutline.cs - SHARED (KydlCore 1.3.0, user 2026-12-16; from FocusFollowedPlayer's glow and SteveTheTroll's rage
// aura)

using System.Collections.Generic;
using KydlCore.Bootstrap;
using KydlCore.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.3.0, user 2026-12-16; the technique of FocusFollowedPlayer's glow, also used by
///     SteveTheTroll's rage aura). A coloured ring of constant pixel width around a creature (or any object with
///     meshes). One shader (KydlCore/Outline, in KydlCore's bundle) and three clones of every body renderer: "clear"
///     wipes the stencil bit around the object, "mask" marks the object's own pixels, "hull" draws the ring where the
///     bit is not set. The clones use the same bones, so they follow the animation; twice a second new renderers (armor
///     put on) get clones, removed ones lose them and changed bones are bound again. Each outline has its own
///     materials, so two outlines can have two colours.
/// </summary>
public sealed class KyOutline : MonoBehaviour
{
    private const string ShaderName = "KydlCore/Outline";
    private const float RescanSeconds = 0.5f;
    private const int ClearQueue = 3099; // just before, at and after Unity's Transparent + 100: clear, mask, hull
    private const int MaskQueue = 3100;
    private const int HullQueue = 3101;
    private const float AllColorChannels = 15f;
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int WidthId = Shader.PropertyToID("_Width");
    private static readonly int ZTestId = Shader.PropertyToID("_ZTest");
    private static readonly int CullId = Shader.PropertyToID("_Cull");
    private static readonly int StencilCompId = Shader.PropertyToID("_StencilComp");
    private static readonly int StencilOpId = Shader.PropertyToID("_StencilOp");
    private static readonly int ColorMaskId = Shader.PropertyToID("_ColorMask");

    private static Shader _shader;
    private static bool _shaderTried;

    private readonly List<Entry> _entries = new();
    private Material _clearMat, _maskMat, _hullMat;
    private float _nextRescan;

    /// <summary>How many body renderers carry the outline.</summary>
    public int RendererCount => _entries.Count;

    /// <summary>
    ///     False hides the ring (and its stencil work) without taking it away, for example while the object is out of
    ///     range. Default true.
    /// </summary>
    public bool Visible { get; set; } = true;

    /// <summary>
    ///     Twice a second: renderers that are new get clones, gone ones lose them, changed bones are bound again; every
    ///     frame: a clone shows only when its source does (a hidden club or a switched-off part gets no outline).
    /// </summary>
    private void LateUpdate()
    {
        if (CoreLog.IsOn())
        {
            ModLog.Every("KyOutline.LateUpdate", CoreLog.Brief,
                $"KyOutline.LateUpdate: {_entries.Count} renderer(s) of {name}");
        }

        if (_hullMat != null && Time.time >= _nextRescan)
        {
            _nextRescan = Time.time + RescanSeconds;
            Rescan();
        }

        foreach (Entry entry in _entries)
        {
            entry.SetEnabled(Visible && entry.Source != null && entry.Source.enabled);
        }
    }

    private void OnDestroy()
    {
        foreach (Entry entry in _entries)
        {
            entry.Drop(true);
        }

        DestroyMaterial(_clearMat);
        DestroyMaterial(_maskMat);
        DestroyMaterial(_hullMat);
        ModLog.Verbose($"KyOutline.OnDestroy: {_entries.Count} clone set(s) of '{gameObject.name}' removed");
        _entries.Clear();
    }

    /// <summary>
    ///     Puts an outline of <paramref name="color" /> and <paramref name="widthPixels" /> (screen pixels) around
    ///     <paramref name="target" />, or changes the one it has; a width of 0 or less takes it away. Call it again
    ///     whenever the look changes (every frame is fine). Expected outcome: the outline, or null when there is none
    ///     (no target, width 0, or the shader is not in KydlCore's bundle).
    /// </summary>
    public static KyOutline Show(GameObject target, Color color, float widthPixels, bool throughWalls)
    {
        KyOutline outline = null;
        if (target != null && widthPixels > 0f)
        {
            outline = target.GetComponent<KyOutline>();
            if (outline == null)
            {
                outline = target.AddComponent<KyOutline>();
                outline.EnsureMaterials();
            }

            outline.SetLook(color, widthPixels, throughWalls);
            if (outline._hullMat == null)
            {
                Destroy(outline);
                outline = null;
            }
        }
        else if (target != null)
        {
            Hide(target);
        }
        else
        {
            // no object: there is no outline to show or hide
        }

        ModLog.Verbose($"KyOutline.Show: '{(target == null ? "<none>" : target.name)}' width={widthPixels} -> " +
                       $"{(outline == null ? "no outline" : outline.RendererCount + " renderer(s)")}");
        return outline;
    }

    /// <summary>Takes the outline away. Expected outcome: true when <paramref name="target" /> had one.</summary>
    public static bool Hide(GameObject target)
    {
        KyOutline outline = target == null ? null : target.GetComponent<KyOutline>();
        if (outline != null)
        {
            Destroy(outline);
        }

        ModLog.Verbose($"KyOutline.Hide: '{(target == null ? "<none>" : target.name)}' had one={outline != null}");
        return outline != null;
    }

    private void SetLook(Color color, float width, bool throughWalls)
    {
        if (_hullMat != null)
        {
            float z = throughWalls ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual;
            _hullMat.SetColor(ColorId, color);
            _hullMat.SetFloat(WidthId, width);
            _clearMat.SetFloat(WidthId, KyOutlineRules.ClearWidth(width));
            _hullMat.SetFloat(ZTestId, z);
            _maskMat.SetFloat(ZTestId, z);
            _clearMat.SetFloat(ZTestId, z);
        }

        ModLog.Verbose($"KyOutline.SetLook: '{gameObject.name}' color={color} width={width} " +
                       $"throughWalls={throughWalls} materials={_hullMat != null}");
    }

    private void Rescan()
    {
        int removed = _entries.RemoveAll(entry => entry.Drop());
        foreach (Entry entry in _entries)
        {
            entry.RefreshBones();
        }

        int added = 0;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            bool body = KyOutlineRules.IsBodyRenderer(r is SkinnedMeshRenderer || r is MeshRenderer,
                r.shadowCastingMode == ShadowCastingMode.ShadowsOnly, r.name) && !HasEntry(r);
            if (body && AddEntry(r))
            {
                added++;
            }
        }

        ModLog.Verbose($"KyOutline.Rescan: '{name}' +{added} -{removed} total={_entries.Count}");
    }

    private bool HasEntry(Renderer source)
    {
        bool has = _entries.Exists(entry => entry.Source == source);
        ModLog.Verbose($"KyOutline.HasEntry: '{source.name}' -> {has}");
        return has;
    }

    private bool AddEntry(Renderer source)
    {
        string prefix = KyOutlineRules.ClonePrefix;
        Renderer clear = Clone(source, _clearMat, prefix + "Clear");
        Renderer mask = Clone(source, _maskMat, prefix + "Mask");
        Renderer hull = Clone(source, _hullMat, prefix + "Hull");
        bool all = clear != null && mask != null && hull != null;
        var entry = new Entry { Source = source, Clear = clear, Mask = mask, Hull = hull };
        if (all)
        {
            entry.Bones = (source as SkinnedMeshRenderer)?.bones;
            _entries.Add(entry);
        }
        else
        {
            entry.Drop(true);
        }

        ModLog.Verbose($"KyOutline.AddEntry: '{source.name}' all three clones made={all}");
        return all;
    }

    private static void DestroyMaterial(Material material)
    {
        if (material != null)
        {
            Destroy(material);
        }

        ModLog.Verbose($"KyOutline.DestroyMaterial: destroyed={material != null}");
    }

    private static Shader LoadShader()
    {
        if (!_shaderTried)
        {
            _shaderTried = true;
            _shader = FindShader();
            if (_shader == null)
            {
                ModLog.Warn("KyOutline: the shader " + ShaderName + " is not in KydlCore's bundle, no outlines");
            }
        }

        ModLog.Verbose($"KyOutline.LoadShader: found={_shader != null}");
        return _shader;
    }

    // by its name, not by the asset path: the path inside a bundle depends on the Unity project that built it
    private static Shader FindShader()
    {
        if (Plugin.Bundle == null)
        {
            ModLog.Verbose("KyOutline.FindShader: returns null (no bundle)");
            return null;
        }

        foreach (Shader candidate in Plugin.Bundle.LoadAllAssets<Shader>())
        {
            if (candidate != null && candidate.name == ShaderName)
            {
                ModLog.Verbose($"KyOutline.FindShader: returns {candidate.name}");
                return candidate;
            }
        }

        ModLog.Verbose("KyOutline.FindShader: returns null (shader not in the bundle)");
        return null;
    }

    private bool EnsureMaterials()
    {
        Shader shader = LoadShader();
        if (shader != null && _hullMat == null)
        {
            string prefix = KyOutlineRules.ClonePrefix;
            _clearMat = new Material(shader) { name = prefix + "ClearMat", renderQueue = ClearQueue };
            _clearMat.SetFloat(CullId, (float)CullMode.Off);
            _clearMat.SetFloat(StencilCompId, (float)CompareFunction.Always);
            _clearMat.SetFloat(StencilOpId, (float)StencilOp.Zero);
            _clearMat.SetFloat(ColorMaskId, 0f);

            _maskMat = new Material(shader) { name = prefix + "MaskMat", renderQueue = MaskQueue };
            _maskMat.SetFloat(CullId, (float)CullMode.Back);
            _maskMat.SetFloat(StencilCompId, (float)CompareFunction.Always);
            _maskMat.SetFloat(StencilOpId, (float)StencilOp.Replace);
            _maskMat.SetFloat(ColorMaskId, 0f);
            _maskMat.SetFloat(WidthId, 0f);

            _hullMat = new Material(shader) { name = prefix + "HullMat", renderQueue = HullQueue };
            _hullMat.SetFloat(CullId, (float)CullMode.Front);
            _hullMat.SetFloat(StencilCompId, (float)CompareFunction.NotEqual);
            _hullMat.SetFloat(StencilOpId, (float)StencilOp.Keep);
            _hullMat.SetFloat(ColorMaskId, AllColorChannels);
        }

        ModLog.Verbose($"KyOutline.EnsureMaterials: shader={shader != null} materials={_hullMat != null}");
        return _hullMat != null;
    }

    /// <summary>A renderer with the same mesh (and bones) as the source, drawn with the given material only.</summary>
    private static Renderer Clone(Renderer src, Material mat, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(src.transform, false);
        go.layer = src.gameObject.layer;
        Renderer clone = null;
        int subMeshes = 0;
        if (src is SkinnedMeshRenderer smr)
        {
            if (smr.sharedMesh != null)
            {
                SkinnedMeshRenderer c = go.AddComponent<SkinnedMeshRenderer>();
                c.sharedMesh = smr.sharedMesh;
                c.bones = smr.bones;
                c.rootBone = smr.rootBone;
                c.updateWhenOffscreen = smr.updateWhenOffscreen;
                c.localBounds = smr.localBounds; // after bones/rootBone: assigning those can reset the bounds
                clone = c;
                subMeshes = smr.sharedMesh.subMeshCount;
            }
        }
        else
        {
            MeshFilter filter = src.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                clone = go.AddComponent<MeshRenderer>();
                subMeshes = filter.sharedMesh.subMeshCount;
            }
        }

        if (clone != null)
        {
            Dress(clone, src, mat, subMeshes);
        }
        else
        {
            Destroy(go);
        }

        ModLog.Verbose($"KyOutline.Clone: '{src.name}' {name} -> {(clone == null ? "none" : "made")}");
        return clone;
    }

    /// <summary>
    ///     The outline material on every sub mesh of the clone; no shadows, probes or motion vectors; on when the
    ///     source is.
    /// </summary>
    private static void Dress(Renderer clone, Renderer src, Material mat, int subMeshes)
    {
        var mats = new Material[subMeshes];
        for (int i = 0; i < subMeshes; i++)
        {
            mats[i] = mat;
        }

        clone.sharedMaterials = mats;
        clone.shadowCastingMode = ShadowCastingMode.Off;
        clone.receiveShadows = false;
        clone.lightProbeUsage = LightProbeUsage.Off;
        clone.reflectionProbeUsage = ReflectionProbeUsage.Off;
        clone.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        clone.enabled = src.enabled;
        ModLog.Verbose($"KyOutline.Dress: '{clone.name}' {subMeshes} sub mesh(es), enabled={clone.enabled}");
    }

    /// <summary>One outlined renderer: its source and the three clones.</summary>
    private sealed class Entry
    {
        internal Transform[] Bones;
        internal Renderer Clear, Mask, Hull;
        internal Renderer Source;

        /// <summary>Expected outcome: true when the source is gone (its clones are destroyed then).</summary>
        internal bool Drop(bool force = false)
        {
            bool drop = force || Source == null;
            if (drop)
            {
                DestroyClone(Clear);
                DestroyClone(Mask);
                DestroyClone(Hull);
            }

            ModLog.Verbose($"KyOutline.Entry.Drop: force={force} -> {drop}");
            return drop;
        }

        internal void SetEnabled(bool on)
        {
            foreach (Renderer clone in new[] { Clear, Mask, Hull })
            {
                if (clone != null)
                {
                    clone.enabled = on;
                }
            }

            if (CoreLog.IsOn())
            {
                ModLog.Every("KyOutline.Entry.SetEnabled", CoreLog.Brief, $"KyOutline.Entry.SetEnabled: on={on}");
            }
        }

        /// <summary>
        ///     The clones of a skinned renderer get the source's bones again when those changed (a new root bone or
        ///     mesh can invalidate the binding too). Expected outcome: true when they were bound again.
        /// </summary>
        internal bool RefreshBones()
        {
            bool rebind = false;
            if (Source is SkinnedMeshRenderer s)
            {
                Transform[] now = s.bones;
                rebind = !KyOutlineRules.SameItems(Bones, now);
                Bones = now;
                foreach (Renderer clone in new[] { Clear, Mask, Hull })
                {
                    rebind |= Apply(clone as SkinnedMeshRenderer, s, now, rebind);
                }
            }

            ModLog.Verbose($"KyOutline.Entry.RefreshBones: rebound={rebind}");
            return rebind;
        }

        private static bool Apply(SkinnedMeshRenderer c, SkinnedMeshRenderer s, Transform[] bones, bool bonesChanged)
        {
            bool rebind = bonesChanged;
            if (c != null)
            {
                if (c.rootBone != s.rootBone)
                {
                    c.rootBone = s.rootBone;
                    rebind = true;
                }

                if (c.sharedMesh != s.sharedMesh)
                {
                    c.sharedMesh = s.sharedMesh;
                    rebind = true;
                }

                if (rebind)
                {
                    c.bones = bones;
                }

                c.updateWhenOffscreen = s.updateWhenOffscreen;
                if (c.localBounds != s.localBounds)
                {
                    c.localBounds = s.localBounds;
                }
            }

            ModLog.Verbose($"KyOutline.Entry.Apply: rebound={rebind}");
            return rebind;
        }

        private static void DestroyClone(Renderer clone)
        {
            if (clone != null)
            {
                Destroy(clone.gameObject);
            }

            ModLog.Verbose($"KyOutline.Entry.DestroyClone: destroyed={clone != null}");
        }
    }
}
