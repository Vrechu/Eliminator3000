using System.Collections.Generic;
using UnityEngine;

/// Put this on G_Tails_low (or any parent). Bends and sways every tail mesh under it, also in edit mode.
[ExecuteAlways]
public class TentacleSway : MonoBehaviour
{
    public enum Axis { Auto, X, Y, Z }

    [Header("What moves")]
    [Tooltip("Only meshes whose name contains this text move. Empty = all meshes under this object.")]
    [SerializeField] private string nameFilter = "StraightTail";
    [SerializeField] private bool previewInEditor = true;
    [Tooltip("How far each tail is behind the previous one")]
    [SerializeField] private float phaseStep = 0.7f;

    [Header("Bend (the model needs Read/Write enabled)")]
    [SerializeField] private bool bend = true;
    [Tooltip("The long direction of the tail mesh. Auto picks the longest side.")]
    [SerializeField] private Axis lengthAxis = Axis.Auto;
    [Tooltip("Tick this if the wrong end of the tail moves (the end at the body should stay still)")]
    [SerializeField] private bool flipRoot = false;
    [Tooltip("The tail end closest to this object stays fixed. Empty = the parent of this object. Drag the body mesh (e.g. SM_Eye_low) here if tails still come loose.")]
    [SerializeField] private Transform bodyReference;
    [Tooltip("Sideways movement of the tip, as a fraction of the tail length")]
    [Range(0f, 0.6f)][SerializeField] private float bendAmount = 0.15f;
    [Tooltip("How many wave crests fit along one tail")]
    [SerializeField] private float waves = 1.2f;
    [SerializeField] private float bendSpeed = 1.5f;
    [Range(0f, 1f)][SerializeField] private float sideRatio = 0.6f;

    [Header("Whole-tail sway (rotates the tail, optional)")]
    [SerializeField] private bool rotateSway = false;
    [SerializeField] private Vector3 swayDegrees = new Vector3(4f, 8f, 2f);
    [SerializeField] private float swaySpeed = 1.2f;

    private class Tail
    {
        public Transform tr;
        public MeshFilter mf;
        public Mesh original, copy;
        public Vector3[] src, dst;
        public int axis;
        public float min, len;
        public bool flip;
        public Quaternion startRot;
    }

    [System.NonSerialized] private readonly List<Tail> tails = new List<Tail>();

    private void OnEnable()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
        UnityEditor.SceneManagement.PrefabStage.prefabSaving += OnPrefabSaving;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        UnityEditor.SceneManagement.PrefabStage.prefabSaving -= OnPrefabSaving;
#endif
        Restore();
    }

#if UNITY_EDITOR
    // Puts the original meshes back before saving, so the animation never gets saved into the scene
    private void OnSceneSaving(UnityEngine.SceneManagement.Scene s, string path) { Restore(); }
    private void OnPrefabSaving(GameObject go) { Restore(); }
#endif

    private void Setup()
    {
        Restore();
        foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (nameFilter.Length > 0 && !mf.name.Contains(nameFilter)) continue;

            Tail t = new Tail { tr = mf.transform, mf = mf, original = mf.sharedMesh, startRot = mf.transform.localRotation };

            if (bend)
            {
                if (!t.original.isReadable)
                {
                    Debug.LogWarning("TentacleSway: mesh '" + t.original.name + "' is not readable. Select the model file and tick Read/Write, then Apply.", mf);
                }
                else
                {
                    Bounds b = t.original.bounds;
                    Vector3 s = b.size;
                    int ax = lengthAxis == Axis.X ? 0 : lengthAxis == Axis.Y ? 1 : lengthAxis == Axis.Z ? 2
                           : (s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2));
                    t.axis = ax;
                    t.min = b.min[ax];
                    t.len = Mathf.Max(0.0001f, s[ax]);
                    Transform refT = bodyReference != null ? bodyReference : (transform.parent != null ? transform.parent : transform);
                    Vector3 cMin = b.center; cMin[ax] = b.min[ax];
                    Vector3 cMax = b.center; cMax[ax] = b.max[ax];
                    float dMin = (mf.transform.TransformPoint(cMin) - refT.position).sqrMagnitude;
                    float dMax = (mf.transform.TransformPoint(cMax) - refT.position).sqrMagnitude;
                    t.flip = dMax < dMin;
                    if (flipRoot) t.flip = !t.flip;
                    t.src = t.original.vertices;
                    t.dst = new Vector3[t.src.Length];
                    t.copy = Instantiate(t.original);
                    t.copy.hideFlags = HideFlags.HideAndDontSave;
                    t.copy.MarkDynamic();
                    mf.sharedMesh = t.copy;
                }
            }
            tails.Add(t);
        }
    }

    private void Restore()
    {
        foreach (Tail t in tails)
        {
            if (t.mf != null && t.original != null) t.mf.sharedMesh = t.original;
            if (t.tr != null) t.tr.localRotation = t.startRot;
            if (t.copy != null)
            {
                if (Application.isPlaying) Destroy(t.copy); else DestroyImmediate(t.copy);
            }
        }
        tails.Clear();
    }

    private void Update()
    {
        bool running = Application.isPlaying || previewInEditor;
        if (!running) { if (tails.Count > 0) Restore(); return; }
        if (tails.Count == 0) Setup();

        float time = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;

        for (int i = 0; i < tails.Count; i++)
        {
            Tail t = tails[i];
            if (t.tr == null) continue;

            if (rotateSway)
            {
                float p = time * swaySpeed + i * phaseStep;
                t.tr.localRotation = t.startRot * Quaternion.Euler(
                    Mathf.Sin(p) * swayDegrees.x,
                    Mathf.Sin(p * 0.8f + 1.3f) * swayDegrees.y,
                    Mathf.Sin(p * 1.1f + 2.1f) * swayDegrees.z);
            }

            if (bend && t.copy != null) BendTail(t, time * bendSpeed + i * phaseStep);
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }

    private void BendTail(Tail t, float phase)
    {
        int a1 = (t.axis + 1) % 3, a2 = (t.axis + 2) % 3;
        float amp = bendAmount * t.len;

        for (int v = 0; v < t.src.Length; v++)
        {
            Vector3 p = t.src[v];
            float k = Mathf.Clamp01((p[t.axis] - t.min) / t.len);
            if (t.flip) k = 1f - k;

            float w = k * k;                                  // base stays put, tip moves most
            float ph = phase - k * waves * Mathf.PI * 2f;     // wave travels from base to tip
            p[a1] += Mathf.Sin(ph) * amp * w;
            p[a2] += Mathf.Cos(ph * 0.83f + 1f) * amp * sideRatio * w;
            t.dst[v] = p;
        }

        t.copy.vertices = t.dst;
        t.copy.RecalculateBounds();
    }
}