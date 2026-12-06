using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Runs after EnemyHitFeedback (200) so the hit flash and the fade work together
[DefaultExecutionOrder(300)]
public class FadeNearCamera : MonoBehaviour
{
    [Tooltip("Fully visible at this distance in front of the camera or further")]
    [SerializeField] private float fadeStart = 25f;
    [Tooltip("Reaches Min Alpha at this distance")]
    [SerializeField] private float fadeEnd = 8f;
    [Range(0f, 1f)]
    [SerializeField] private float minAlpha = 0.15f;

    private static readonly int BaseId = Shader.PropertyToID("_BaseColor");

    private class Slot { public Renderer renderer; public int index; public float baseAlpha; public Color baseColor; }

    private readonly List<Slot> slots = new List<Slot>();
    private readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
    private readonly List<Material> instances = new List<Material>();
    private MaterialPropertyBlock block;
    private Camera cam;
    private bool transparent;

    private void Start()
    {
        block = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] shared = r.sharedMaterials;
            originals[r] = shared;
            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null || !shared[i].HasProperty(BaseId)) continue;
                Color c = shared[i].GetColor(BaseId);
                slots.Add(new Slot { renderer = r, index = i, baseColor = c, baseAlpha = c.a });
            }
        }
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || slots.Count == 0) return;

        // Distance in front of the camera, not straight-line, so side objects don't fade
        float depth = cam.transform.InverseTransformPoint(GetCenter()).z;
        float t = Mathf.InverseLerp(fadeEnd, fadeStart, depth);   // 0 = close, 1 = far
        float factor = Mathf.Lerp(minAlpha, 1f, t);

        if (factor >= 0.999f)
        {
            if (transparent) SetTransparent(false);
            return;
        }

        if (!transparent) SetTransparent(true);

        foreach (Slot s in slots)
        {
            if (s.renderer == null) continue;
            s.renderer.GetPropertyBlock(block, s.index);
            Color c = block.HasColor(BaseId) ? block.GetColor(BaseId) : s.baseColor;
            c.a = s.baseAlpha * factor;
            block.SetColor(BaseId, c);
            s.renderer.SetPropertyBlock(block, s.index);
        }
    }

    private Vector3 GetCenter()
    {
        Bounds b = new Bounds(transform.position, Vector3.zero);
        foreach (Slot s in slots)
            if (s.renderer != null) b.Encapsulate(s.renderer.bounds);
        return b.center;
    }

    private void SetTransparent(bool on)
    {
        transparent = on;

        if (!on)
        {
            foreach (var pair in originals)
                if (pair.Key != null) pair.Key.sharedMaterials = pair.Value;
            return;
        }

        foreach (var pair in originals)
        {
            if (pair.Key == null) continue;
            Material[] copies = new Material[pair.Value.Length];
            for (int i = 0; i < copies.Length; i++)
            {
                if (pair.Value[i] == null) continue;
                Material m = new Material(pair.Value[i]);
                MakeTransparent(m);
                copies[i] = m;
                instances.Add(m);
            }
            pair.Key.sharedMaterials = copies;
        }
    }

    // Switches a URP Lit material to Transparent at runtime
    private static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    private void OnDestroy()
    {
        foreach (Material m in instances)
            if (m != null) Destroy(m);
    }
}