using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class AimMarker : MonoBehaviour
{
    public enum AimStyle { Laser, Dot, Both }
    public enum LinePattern { Solid, Dashed, Dotted }
    public enum LineShape { Flat, Cylinder }

    [Header("What to show")]
    [SerializeField] private AimStyle style = AimStyle.Laser;
    [SerializeField] private LinePattern pattern = LinePattern.Dashed;
    [SerializeField] private LineShape shape = LineShape.Cylinder;
    [Tooltip("Empty = all guns")]
    [SerializeField] private GameObject[] onlyForProjectiles;
    [SerializeField] private bool clusterCenterLineOnly = false;

    [Header("Hit detection")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float bulletRadius = 0.3f;

    [Header("Looks")]
    [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.3f);
    [SerializeField] private Color hitColor = new Color(1f, 0.1f, 0.1f, 0.6f);
    [SerializeField] private float laserWidth = 0.08f;
    [SerializeField] private float dotSize = 0.4f;

    [Header("Dashed / Dotted")]
    [SerializeField] private float dashLength = 1f;
    [SerializeField] private float gapLength = 0.7f;
    [SerializeField] private float dotSpacing = 1f;
    [SerializeField] private bool animate = true;
    [SerializeField] private float slideSpeed = 4f;

    [Header("Editor preview")]
    [SerializeField] private Vector3 previewPosition = new Vector3(0f, 5f, 0f);
    [SerializeField] private GameObject previewProjectile;
    [SerializeField] private int previewRows = 1;
    [SerializeField] private int previewColumns = 1;
    [SerializeField] private float previewAngle = 10f;

    [System.Serializable]
    private class ProjectileData { public float speed; public float lifeSeconds; }

    private SetGunType setGunType;
    private Beam beam;

    private void Start()
    {
        setGunType = GetComponent<SetGunType>();
        beam = new Beam("Aim (" + name + ")");
    }

    private void LateUpdate()
    {
        beam.Clear();

        if (setGunType != null && GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameStateManager.GameState.Ingame)
        {
            var gun = setGunType.GetCurrentGunProfile();

            if (gun != null && gun.ProjectilePrefab != null && IsAllowed(gun.ProjectilePrefab))
            {
                float range = ReadRange(gun.ProjectilePrefab);

                if (!gun.Cluster || clusterCenterLineOnly)
                    DrawAim(beam, transform.position, Vector3.forward, range, Time.time);
                else
                    // Same angles as ShootCluster in Shoot.cs
                    for (int row = 0; row < gun.Rows; row++)
                        for (int column = 0; column < gun.Columns; column++)
                            DrawAim(beam, transform.position,
                                Quaternion.Euler(
                                    -gun.Angle * gun.Rows / 2f + gun.Angle * row,
                                    -gun.Angle * gun.Columns / 2f + gun.Angle * column,
                                    0) * Vector3.forward,
                                range, Time.time);
            }
        }

        beam.Apply();
    }

    private bool IsAllowed(GameObject prefab)
    {
        if (onlyForProjectiles == null || onlyForProjectiles.Length == 0) return true;
        return System.Array.IndexOf(onlyForProjectiles, prefab) >= 0;
    }

    // Reads speed and lifetime without changing MoveProjectile
    private static float ReadRange(GameObject prefab)
    {
        if (prefab == null || !prefab.TryGetComponent(out MoveProjectile move)) return 60f;
        ProjectileData data = JsonUtility.FromJson<ProjectileData>(JsonUtility.ToJson(move));
        return data.speed * data.lifeSeconds;
    }

    private void DrawAim(Beam target, Vector3 origin, Vector3 direction, float range, float time)
    {
        bool hit = Physics.SphereCast(origin, bulletRadius, direction,
            out RaycastHit info, range, enemyLayer, QueryTriggerInteraction.Collide);

        float length = hit ? info.distance : range;
        Color color = hit ? hitColor : idleColor;

        // Fades out toward the end when nothing is hit
        Color At(float d)
        {
            Color c = color;
            if (!hit) c.a *= 1f - Mathf.Clamp01(d / range);
            return c;
        }

        void Segment(float a, float b)
        {
            target.AddLine(origin + direction * a, origin + direction * b,
                laserWidth, At(a), At(b), shape == LineShape.Cylinder);
        }

        if (style != AimStyle.Dot)
        {
            if (pattern == LinePattern.Solid)
            {
                Segment(0f, length);
            }
            else if (pattern == LinePattern.Dashed)
            {
                float dash = Mathf.Max(0.1f, dashLength);
                float period = dash + Mathf.Max(0.1f, gapLength);
                float offset = animate ? Mathf.Repeat(time * slideSpeed, period) : 0f;

                for (float s = offset - period; s < length; s += period)
                {
                    float a = Mathf.Max(s, 0f);
                    float b = Mathf.Min(s + dash, length);
                    if (b > a) Segment(a, b);
                }
            }
            else
            {
                float period = Mathf.Max(0.2f, dotSpacing);
                float offset = animate ? Mathf.Repeat(time * slideSpeed, period) : 0f;

                for (float s = offset; s < length; s += period)
                    target.AddSphere(origin + direction * s, laserWidth, At(s));
            }
        }

        if (style != AimStyle.Laser)
            target.AddSphere(origin + direction * length, dotSize * 0.5f, color);
    }

    private void OnDisable() { beam?.Clear(); beam?.Apply(); }
    private void OnDestroy() { beam?.Destroy(); }

    // Builds all lines and dots into one mesh
    private class Beam
    {
        private readonly GameObject go;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        public Beam(string name)
        {
            go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            material = new Material(Shader.Find("Sprites/Default"));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Clear() { points.Clear(); colors.Clear(); triangles.Clear(); }

        public void Apply()
        {
            if (mesh == null) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        public void AddLine(Vector3 a, Vector3 b, float width, Color ca, Color cb, bool cylinder)
        {
            Vector3 dir = (b - a).normalized;

            if (!cylinder)
            {
                Camera cam = Camera.main;
                Vector3 view = cam != null ? cam.transform.position - a : Vector3.up;
                Vector3 side = Vector3.Cross(dir, view).normalized * width * 0.5f;
                int i = points.Count;
                Add(a - side, ca); Add(a + side, ca);
                Add(b - side, cb); Add(b + side, cb);
                Quad(i, i + 1, i + 3, i + 2);
                return;
            }

            Ring(a, dir, width * 0.5f, ca);
            Ring(b, dir, width * 0.5f, cb);
            Connect(points.Count - 16);
        }

        public void AddSphere(Vector3 center, float radius, Color color)
        {
            for (int r = 0; r <= 6; r++)
            {
                float angle = Mathf.PI * r / 6f;
                Ring(center - Vector3.forward * Mathf.Cos(angle) * radius,
                    Vector3.forward, Mathf.Sin(angle) * radius, color);
                if (r > 0) Connect(points.Count - 16);
            }
        }

        private void Ring(Vector3 center, Vector3 dir, float radius, Color color)
        {
            Vector3 u = Vector3.Cross(dir, Vector3.up).normalized;
            Vector3 v = Vector3.Cross(dir, u);
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.PI * 2f * i / 8f;
                Add(center + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * radius, color);
            }
        }

        private void Connect(int start)
        {
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                Quad(start + i, start + next, start + 8 + next, start + 8 + i);
            }
        }

        private void Add(Vector3 p, Color c) { points.Add(p); colors.Add(c); }

        private void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }

        public void Destroy()
        {
            Kill(go); Kill(mesh); Kill(material);
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(AimMarker))]
    private class AimMarkerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            GUILayout.Space(10);

            AimMarker marker = (AimMarker)target;

            if (GUILayout.Button("Show Aim Preview", GUILayout.Height(30)))
                marker.ShowPreview();

            if (GUILayout.Button("Hide Aim Preview"))
                HidePreview();
        }
    }
    private static AimMarker previewSource;
    private static Beam previewBeam;

    [ContextMenu("Show Aim Preview")]
    private void ShowPreview()
    {
        if (Application.isPlaying) return;
        HidePreview();
        previewSource = this;
        previewBeam = new Beam("Aim Preview (temporary)");
        EditorApplication.update += UpdatePreview;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += HidePreview;
    }

    [ContextMenu("Hide Aim Preview")]
    private void HidePreviewMenu() => HidePreview();

    private static void OnPlayModeChanged(PlayModeStateChange change) => HidePreview();

    private static void HidePreview()
    {
        EditorApplication.update -= UpdatePreview;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= HidePreview;
        previewBeam?.Destroy();
        previewBeam = null;
        previewSource = null;
    }

    private static void UpdatePreview()
    {
        AimMarker m = previewSource;
        if (m == null) { HidePreview(); return; }

        previewBeam.Clear();
        float range = ReadRange(m.previewProjectile);
        bool single = m.previewRows <= 1 && m.previewColumns <= 1;

        for (int row = 0; row < m.previewRows; row++)
            for (int column = 0; column < m.previewColumns; column++)
            {
                Quaternion rotation = single ? Quaternion.identity : Quaternion.Euler(
                    -m.previewAngle * m.previewRows / 2f + m.previewAngle * row,
                    -m.previewAngle * m.previewColumns / 2f + m.previewAngle * column,
                    0);
                m.DrawAim(previewBeam, m.previewPosition, rotation * Vector3.forward,
                    range, (float)EditorApplication.timeSinceStartup);
            }

        previewBeam.Apply();
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }
#endif
}