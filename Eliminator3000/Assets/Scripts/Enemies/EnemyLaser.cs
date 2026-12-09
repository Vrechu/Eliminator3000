using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Laser enemy. Waits, charges up (particles gather and the danger area is shown),
/// then fires one large laser that covers an area for a set time.
/// Based on EnemyShoot: same dummy / closest player aiming, same stop distance.
/// </summary>
public class EnemyLaser : MonoBehaviour
{
    public enum AreaShape { Rectangle, Circle }
    public enum LengthMode { Fixed, ToPlayerPlane }
    private enum State { Idle, Charging, Firing }

    [Header("Timing (seconds)")]
    [Tooltip("Wait before the very first charge")]
    [SerializeField] private float startDelay = 2f;
    [Tooltip("Pause between the end of one laser and the start of the next charge")]
    [SerializeField] private float timeBetweenLasers = 6f;
    [SerializeField] private float chargeTime = 1.5f;
    [SerializeField] private float fireTime = 2.5f;
    [Tooltip("The laser grows to full size in this time")]
    [SerializeField] private float growTime = 0.15f;
    [Tooltip("The laser shrinks away during the last part of the fire time")]
    [SerializeField] private float fadeOutTime = 0.25f;
    [SerializeField] private float stopShootingDistance = 2f;

    [Header("Aim")]
    [Tooltip("Off = straight down the track. On = aims at a dummy, otherwise the closest player. The aim is locked when firing starts.")]
    [SerializeField] private bool aimAtPlayer = false;
    [Tooltip("Optional: where the laser starts. Empty = this object.")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private Vector3 originOffset = Vector3.zero;

    [Header("Laser area")]
    [SerializeField] private AreaShape shape = AreaShape.Rectangle;
    [Tooltip("Width and height. For a circle these are the two diameters (equal = round).")]
    [SerializeField] private Vector2 size = new Vector2(8f, 6f);
    [SerializeField] private LengthMode lengthMode = LengthMode.ToPlayerPlane;
    [Tooltip("Fixed length. In ToPlayerPlane mode this is only used for the editor preview.")]
    [SerializeField] private float length = 40f;
    [Tooltip("How far the laser reaches past the player plane")]
    [SerializeField] private float extraLength = 2f;
    [Tooltip("Z of the player plane if no player is found")]
    [SerializeField] private float fallbackPlaneZ = 0f;

    [Header("Damage")]
    [SerializeField] private int damage = 1;
    [SerializeField] private int scoreLoss = 30;
    [Tooltip("A player standing in the laser is hit again after this many seconds")]
    [SerializeField] private float damageInterval = 0.5f;
    [Tooltip("On = each player is hit once per laser")]
    [SerializeField] private bool damageOnlyOnce = false;
    [Tooltip("Extra forgiveness or strictness around the ship")]
    [SerializeField] private float playerHitRadius = 0.6f;

    [Header("Laser looks")]
    [Tooltip("Optional. Empty = simple transparent material. Use a Particles/Unlit material (Additive) for a glow.")]
    [SerializeField] private Material beamMaterial;
    [SerializeField] private Color outerColor = new Color(0.2f, 0.9f, 1f, 0.25f);
    [SerializeField] private Color coreColor = new Color(1f, 1f, 1f, 0.6f);
    [Range(0.05f, 1f)]
    [SerializeField] private float coreSize = 0.35f;
    [Tooltip("A flat face at the end of the laser, so the area looks filled")]
    [SerializeField] private bool showEndCap = true;
    [SerializeField] private float pulseSpeed = 12f;
    [Range(0f, 1f)]
    [SerializeField] private float pulseAmount = 0.25f;

    [Header("Warning while charging")]
    [SerializeField] private bool showWarningArea = true;
    [SerializeField] private Color warningColor = new Color(1f, 0.15f, 0.1f, 0.18f);

    [Header("Charge-up particles")]
    [Tooltip("Optional. Your own particle prefab. Empty = built-in particles configured below.")]
    [SerializeField] private GameObject chargeParticlesPrefab;
    [SerializeField] private Material particleMaterial;
    [SerializeField] private float chargeRadius = 3f;
    [Tooltip("Particles per second at the start of the charge")]
    [SerializeField] private float emissionStart = 5f;
    [Tooltip("Particles per second at the end of the charge")]
    [SerializeField] private float emissionEnd = 120f;
    [SerializeField] private float particleLifetime = 0.6f;
    [SerializeField] private Vector2 particleSize = new Vector2(0.1f, 0.3f);
    [SerializeField] private Color particleColor = new Color(0.4f, 1f, 1f, 1f);

    [Header("Sound (names from your sound system, empty = none)")]
    [SerializeField] private string chargeSoundName = "";
    [SerializeField] private string enemyShootSoundName = "Test";

    [Header("Editor preview")]
    [Tooltip("On = always drawn in the Scene view. Off = only when selected. Gizmos must be on.")]
    [SerializeField] private bool showAreaAlways = true;

    // ---- runtime state
    private State state = State.Idle;
    private float idleTimer;
    private float stateTime;
    private float areaScale = 1f;
    private Vector3 beamOrigin;
    private Quaternion beamRot = Quaternion.Euler(0f, 180f, 0f);
    private float beamLength;
    private readonly float[] hitCooldown = new float[8];

    private MoveEnemy moveEnemy;

    // ---- visuals
    private GameObject outerGO, coreGO;
    private MeshRenderer outerR, coreR;
    private Material fallbackBeamMat, fallbackParticleMat;
    private MaterialPropertyBlock mpb;
    private GameObject particleRoot;
    private ParticleSystem[] chargeSystems;
    private bool defaultParticles;
    private static Texture2D softDot;
    private static readonly Mesh[] unitMeshes = new Mesh[4];

    private void Start()
    {
        idleTimer = startDelay;
        mpb = new MaterialPropertyBlock();
        if (!TryGetComponent<MoveEnemy>(out moveEnemy))
            Debug.LogWarning("MoveEnemy component not found on " + gameObject.name);

        UpdateOrigin();
        BuildBeamVisuals();
        BuildParticles();
        HideAll();
    }

    private void Update()
    {
        if (GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameStateManager.GameState.Ingame) return;

        // Same rule as EnemyShoot, and it also cancels a laser that is still going
        if (moveEnemy != null && moveEnemy.DistanceBehindPlayer() < stopShootingDistance)
        {
            if (state != State.Idle) EndCycle();
            return;
        }

        float dt = Time.deltaTime;
        UpdateOrigin();

        switch (state)
        {
            case State.Idle:
                idleTimer -= dt;
                if (idleTimer <= 0f) StartCharge();
                break;

            case State.Charging:
                stateTime += dt;
                if (aimAtPlayer) UpdateAim();
                UpdateLength();
                SetParticleRate(Mathf.Clamp01(stateTime / Mathf.Max(0.01f, chargeTime)));
                if (stateTime >= chargeTime) StartFire();
                break;

            case State.Firing:
                stateTime += dt;
                float grow = growTime > 0f ? Mathf.Clamp01(stateTime / growTime) : 1f;
                float fade = fadeOutTime > 0f ? Mathf.Clamp01((fireTime - stateTime) / fadeOutTime) : 1f;
                areaScale = Mathf.SmoothStep(0f, 1f, Mathf.Min(grow, fade));
                UpdateLength();
                DamagePlayers(dt);
                if (stateTime >= fireTime) EndCycle();
                break;
        }
    }

    // ---------------------------------------------------------------- cycle

    private void StartCharge()
    {
        state = State.Charging;
        stateTime = 0f;
        areaScale = 1f;
        if (aimAtPlayer) UpdateAim(); else beamRot = Quaternion.Euler(0f, 180f, 0f);
        UpdateLength();
        PlaySound(chargeSoundName);
        PlayParticles();
    }

    private void StartFire()
    {
        state = State.Firing;
        stateTime = 0f;
        areaScale = 0f;
        for (int i = 0; i < hitCooldown.Length; i++) hitCooldown[i] = 0f;
        StopParticles();
        PlaySound(enemyShootSoundName);
    }

    private void EndCycle()
    {
        state = State.Idle;
        idleTimer = timeBetweenLasers;
        StopParticles();
        HideAll();
    }

    // ---------------------------------------------------------------- aiming and area

    private void UpdateOrigin()
    {
        beamOrigin = muzzle != null ? muzzle.position + originOffset : transform.position + originOffset;
    }

    private void UpdateAim()
    {
        if (!TryGetAimPoint(out Vector3 point)) return;
        Vector3 dir = point - beamOrigin;
        if (dir.sqrMagnitude > 0.01f) beamRot = Quaternion.LookRotation(dir, Vector3.up);
    }

    private void UpdateLength()
    {
        if (lengthMode == LengthMode.Fixed) { beamLength = length; return; }

        Vector3 forward = beamRot * Vector3.forward;
        float l = length;
        if (forward.z < -0.05f) l = (GetPlayerPlaneZ() - beamOrigin.z) / forward.z;
        beamLength = Mathf.Clamp(l + extraLength, 0.5f, 300f);
    }

    private bool IsInsideBeam(Vector3 worldPos, float scale)
    {
        Vector3 local = Quaternion.Inverse(beamRot) * (worldPos - beamOrigin);
        if (local.z < -playerHitRadius || local.z > beamLength + playerHitRadius) return false;

        float halfW = size.x * 0.5f * scale + playerHitRadius;
        float halfH = size.y * 0.5f * scale + playerHitRadius;

        if (shape == AreaShape.Rectangle)
            return Mathf.Abs(local.x) <= halfW && Mathf.Abs(local.y) <= halfH;

        float nx = local.x / halfW, ny = local.y / halfH;
        return nx * nx + ny * ny <= 1f;
    }

    // ---------------------------------------------------------------- players (same data as EnemyShoot)

    private Transform GetAvatar(PlayerProfileManager pm, int i)
    {
        if (!pm.PlayersJoined[i]) return null;
        if (!pm.PlayerProfiles[i].AliveInLevel) return null;
        var avatar = pm.PlayerProfiles[i].IngameAvatar;
        return avatar != null ? avatar.transform : null;
    }

    private bool TryGetAimPoint(out Vector3 point)
    {
        point = Vector3.zero;

        // A dummy always wins, like in EnemyShoot
        DummyManager dm = DummyManager.Instance;
        if (dm != null && dm.DummiesUp != null)
        {
            for (int i = 0; i < dm.DummiesUp.Length; i++)
            {
                if (dm.DummiesUp[i]) { point = dm.DummyPosition; return true; }
            }
        }

        PlayerProfileManager pm = PlayerProfileManager.Instance;
        if (pm == null) return false;

        float best = float.MaxValue;
        bool found = false;
        for (int i = 0; i < pm.PlayerProfiles.Length; i++)
        {
            Transform t = GetAvatar(pm, i);
            if (t == null) continue;
            float d = (t.position - beamOrigin).sqrMagnitude;
            if (d < best) { best = d; point = t.position; found = true; }
        }
        return found;
    }

    private float GetPlayerPlaneZ()
    {
        PlayerProfileManager pm = PlayerProfileManager.Instance;
        if (pm == null) return fallbackPlaneZ;

        float sum = 0f;
        int count = 0;
        for (int i = 0; i < pm.PlayerProfiles.Length; i++)
        {
            Transform t = GetAvatar(pm, i);
            if (t == null) continue;
            sum += t.position.z;
            count++;
        }
        return count > 0 ? sum / count : fallbackPlaneZ;
    }

    private void DamagePlayers(float dt)
    {
        PlayerProfileManager pm = PlayerProfileManager.Instance;
        if (pm == null) return;

        for (int i = 0; i < pm.PlayerProfiles.Length && i < hitCooldown.Length; i++)
        {
            hitCooldown[i] -= dt;

            Transform t = GetAvatar(pm, i);
            if (t == null) continue;
            if (!IsInsideBeam(t.position, areaScale)) continue;
            if (hitCooldown[i] > 0f) continue;

            EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(i, damage, scoreLoss));
            hitCooldown[i] = damageOnlyOnce ? float.MaxValue : damageInterval;
        }
    }

    private void PlaySound(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return;
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(soundName, gameObject));
    }

    // ---------------------------------------------------------------- visuals

    private void BuildBeamVisuals()
    {
        Material mat = beamMaterial;
        if (mat == null)
        {
            fallbackBeamMat = new Material(Shader.Find("Sprites/Default")) { name = "LaserBeamFallback" };
            mat = fallbackBeamMat;
        }

        outerGO = MakeBeamObject("LaserOuter", mat, out outerR);
        coreGO = MakeBeamObject("LaserCore", mat, out coreR);
    }

    private GameObject MakeBeamObject(string objectName, Material mat, out MeshRenderer r)
    {
        GameObject go = new GameObject(objectName + " (" + name + ")");
        go.AddComponent<MeshFilter>().sharedMesh = GetUnitMesh(shape, showEndCap);
        r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(false);
        return go;
    }

    private void LateUpdate()
    {
        if (outerGO == null) return;

        if (state == State.Idle) return;

        UpdateOrigin();
        if (particleRoot != null) particleRoot.transform.position = beamOrigin;

        bool charging = state == State.Charging;
        bool firing = state == State.Firing;

        outerGO.SetActive(firing || (charging && showWarningArea));
        coreGO.SetActive(firing);

        outerGO.transform.SetPositionAndRotation(beamOrigin, beamRot);
        coreGO.transform.SetPositionAndRotation(beamOrigin, beamRot);

        if (charging)
        {
            float progress = Mathf.Clamp01(stateTime / Mathf.Max(0.01f, chargeTime));
            Color c = warningColor;
            c.a *= progress * (0.75f + 0.25f * Mathf.Sin(Time.time * 20f));
            outerGO.transform.localScale = new Vector3(size.x, size.y, beamLength);
            Tint(outerR, c);
        }
        else
        {
            float pulse = 1f - pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));

            outerGO.transform.localScale = new Vector3(size.x * areaScale, size.y * areaScale, beamLength);
            Color oc = outerColor; oc.a *= areaScale * pulse;
            Tint(outerR, oc);

            coreGO.transform.localScale = new Vector3(size.x * areaScale * coreSize, size.y * areaScale * coreSize, beamLength);
            Color cc = coreColor; cc.a *= areaScale * pulse;
            Tint(coreR, cc);
        }
    }

    private void Tint(MeshRenderer r, Color c)
    {
        r.GetPropertyBlock(mpb);
        mpb.SetColor("_Color", c);
        mpb.SetColor("_BaseColor", c);
        r.SetPropertyBlock(mpb);
    }

    private void HideAll()
    {
        if (outerGO != null) outerGO.SetActive(false);
        if (coreGO != null) coreGO.SetActive(false);
    }

    // ---------------------------------------------------------------- particles

    private void BuildParticles()
    {
        if (chargeParticlesPrefab != null)
        {
            particleRoot = Instantiate(chargeParticlesPrefab, beamOrigin, Quaternion.identity);
            chargeSystems = particleRoot.GetComponentsInChildren<ParticleSystem>(true);
            defaultParticles = false;
            StopParticles();
            return;
        }

        defaultParticles = true;
        particleRoot = new GameObject("LaserCharge (" + name + ")");
        particleRoot.transform.position = beamOrigin;

        ParticleSystem ps = particleRoot.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // must be stopped before it is configured

        float life = Mathf.Max(0.05f, particleLifetime);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;   // follows the enemy
        main.startLifetime = life;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize.x, particleSize.y);
        main.startColor = particleColor;
        main.maxParticles = 1000;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionStart;

        // Spawn on the surface of a sphere...
        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = Mathf.Max(0.05f, chargeRadius);
        sh.radiusThickness = 0f;

        // ...and fly to the centre, arriving exactly when they die
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);
        vel.radial = new ParticleSystem.MinMaxCurve(-chargeRadius / life);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f),
                new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f)
            });
        col.color = g;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer pr = particleRoot.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Material mat = particleMaterial;
        if (mat == null)
        {
            if (softDot == null) softDot = MakeSoftDot();
            fallbackParticleMat = new Material(Shader.Find("Sprites/Default")) { name = "LaserParticleFallback", mainTexture = softDot };
            mat = fallbackParticleMat;
        }
        pr.sharedMaterial = mat;

        chargeSystems = new[] { ps };
    }

    private void PlayParticles()
    {
        if (chargeSystems == null) return;
        if (particleRoot != null) particleRoot.transform.position = beamOrigin;
        foreach (ParticleSystem ps in chargeSystems)
        {
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }
        SetParticleRate(0f);
    }

    private void StopParticles()
    {
        if (chargeSystems == null) return;
        foreach (ParticleSystem ps in chargeSystems)
            if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void SetParticleRate(float progress)
    {
        if (!defaultParticles || chargeSystems == null || chargeSystems.Length == 0 || chargeSystems[0] == null) return;
        var emission = chargeSystems[0].emission;
        emission.rateOverTime = Mathf.Lerp(emissionStart, emissionEnd, progress);
    }

    private static Texture2D MakeSoftDot()
    {
        const int n = 32;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        return tex;
    }

    // ---------------------------------------------------------------- meshes

    // A tube (and optional end cap) 1 unit wide, 1 unit tall and 1 unit long along +Z.
    // Scale it to (width, height, length).
    private static Mesh GetUnitMesh(AreaShape s, bool cap)
    {
        int i = (int)s * 2 + (cap ? 1 : 0);
        if (unitMeshes[i] == null) unitMeshes[i] = BuildUnitMesh(s, cap);
        return unitMeshes[i];
    }

    private static Mesh BuildUnitMesh(AreaShape s, bool cap)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();

        if (s == AreaShape.Rectangle)
        {
            Vector2[] c = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            for (int i = 0; i < 4; i++) v.Add(new Vector3(c[i].x, c[i].y, 0f));
            for (int i = 0; i < 4; i++) v.Add(new Vector3(c[i].x, c[i].y, 1f));
            for (int i = 0; i < 4; i++) { int n = (i + 1) % 4; Quad(t, i, n, 4 + n, 4 + i); }
            if (cap)
            {
                for (int i = 0; i < 4; i++) v.Add(new Vector3(c[i].x, c[i].y, 1f));
                Quad(t, 8, 9, 10, 11);
            }
        }
        else
        {
            const int N = 40;
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.PI * 2f * i / N;
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0f));
            }
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.PI * 2f * i / N;
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 1f));
            }
            for (int i = 0; i < N; i++) { int n = (i + 1) % N; Quad(t, i, n, N + n, N + i); }
            if (cap)
            {
                int centre = v.Count;
                v.Add(new Vector3(0f, 0f, 1f));
                for (int i = 0; i < N; i++)
                {
                    float a = Mathf.PI * 2f * i / N;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 1f));
                }
                for (int i = 0; i < N; i++)
                {
                    int n = (i + 1) % N;
                    t.Add(centre); t.Add(centre + 1 + i); t.Add(centre + 1 + n);
                }
            }
        }

        // Visible from both sides
        int count = t.Count;
        for (int i = 0; i < count; i += 3) { t.Add(t[i]); t.Add(t[i + 2]); t.Add(t[i + 1]); }

        Mesh m = new Mesh { name = "LaserUnit" + s + (cap ? "Cap" : ""), hideFlags = HideFlags.DontSave };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    private static void Quad(List<int> t, int a, int b, int c, int d)
    {
        t.Add(a); t.Add(b); t.Add(c);
        t.Add(a); t.Add(c); t.Add(d);
    }

    // ---------------------------------------------------------------- editor preview

    private void OnDrawGizmos() { if (showAreaAlways) DrawPreview(); }
    private void OnDrawGizmosSelected() { if (!showAreaAlways) DrawPreview(); }

    private void DrawPreview()
    {
        bool live = Application.isPlaying && state != State.Idle;

        Vector3 origin = live ? beamOrigin
            : (muzzle != null ? muzzle.position + originOffset : transform.position + originOffset);
        Quaternion rot = live ? beamRot : Quaternion.Euler(0f, 180f, 0f);
        float len = Mathf.Max(0.01f, live ? beamLength : length);
        float s = live && state == State.Firing ? areaScale : 1f;
        Vector3 scale = new Vector3(Mathf.Max(0.001f, size.x * s), Mathf.Max(0.001f, size.y * s), len);

        // Filled area
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.12f);
        Gizmos.DrawMesh(GetUnitMesh(shape, showEndCap), origin, rot, scale);

        // Outline
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(origin, rot, scale);

        if (shape == AreaShape.Rectangle)
        {
            Gizmos.DrawWireCube(new Vector3(0f, 0f, 0.5f), Vector3.one);
        }
        else
        {
            const int N = 32;
            for (int z = 0; z <= 1; z++)
            {
                Vector3 prev = new Vector3(0.5f, 0f, z);
                for (int i = 1; i <= N; i++)
                {
                    float a = Mathf.PI * 2f * i / N;
                    Vector3 next = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, z);
                    Gizmos.DrawLine(prev, next);
                    prev = next;
                }
            }
            Gizmos.DrawLine(new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 0f, 1f));
            Gizmos.DrawLine(new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f));
            Gizmos.DrawLine(new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.5f, 1f));
            Gizmos.DrawLine(new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.5f, 1f));
        }
        Gizmos.matrix = old;

        // Where the charge-up particles gather
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(origin, chargeRadius);
    }

    // ---------------------------------------------------------------- cleanup

    private void OnDisable()
    {
        if (state != State.Idle) EndCycle();
        else { StopParticles(); HideAll(); }
    }

    private void OnDestroy()
    {
        if (outerGO != null) Destroy(outerGO);
        if (coreGO != null) Destroy(coreGO);
        if (particleRoot != null) Destroy(particleRoot);
        if (fallbackBeamMat != null) Destroy(fallbackBeamMat);
        if (fallbackParticleMat != null) Destroy(fallbackParticleMat);
    }
}