using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Laser enemy. Waits, then holds position while it charges (outline opens and pulses,
/// particles fly inward, a warning sign blinks) and fires one large beam. Moves on when the beam is finished.
/// All visuals are drawn by this script with LaserAdditive.shader, so no materials are needed.
/// The editor preview uses the same drawing code as the game.
/// </summary>
[DefaultExecutionOrder(1000)]   // run after the movement scripts, so holding position wins
public class EnemyLaser : MonoBehaviour
{
    public enum AreaShape { Rectangle, Circle }
    public enum LengthMode { Fixed, ToPlayerPlane }
    public enum PulseStyle { Smooth, Blink, SpeedUp }
    private enum State { Idle, Charging, Firing }

    [Header("Timing (seconds)")]
    [SerializeField] private float startDelay = 2f;
    [SerializeField] private float timeBetweenLasers = 6f;
    [SerializeField] private float chargeTime = 1.5f;
    [SerializeField] private float fireTime = 2.5f;
    [SerializeField] private float growTime = 0.15f;
    [SerializeField] private float fadeOutTime = 0.25f;
    [SerializeField] private float stopShootingDistance = 2f;

    [Header("Hold position while charging and firing")]
    [SerializeField] private bool holdPosition = true;
    [Tooltip("Also switches MoveEnemy off during the attack")]
    [SerializeField] private bool pauseMoveScript = true;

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
    [Tooltip("ToPlayerPlane mode measures the length to the players' Z. If no player is found it uses this Z instead. Set it to the Z your ship flies at.")]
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

    [Header("Beam")]
    [ColorUsage(true, true)][SerializeField] private Color beamColor = new Color(1f, 0.35f, 0.02f, 0.35f);
    [ColorUsage(true, true)][SerializeField] private Color beamCoreColor = new Color(1f, 0.85f, 0.6f, 0.8f);
    [SerializeField] private float beamFlowSpeed = 30f;
    [SerializeField] private float beamPulseSpeed = 18f;
    [Range(0f, 1f)][SerializeField] private float beamPulseAmount = 0.15f;
    [Tooltip("Extra width at the very start of the shot that snaps back, like a blast. 0 = off")]
    [SerializeField] private float blastPunch = 0.5f;
    [Header("Beam sparks (particles coming off the beam)")]
    [ColorUsage(true, true)][SerializeField] private Color sparkColor = new Color(1f, 0.9f, 0.6f, 1f);
    [SerializeField] private int sparkCount = 120;
    [SerializeField] private float sparkSpeed = 6f;
    [SerializeField] private float sparkLength = 1.5f;
    [SerializeField] private float sparkWidth = 0.12f;
    [SerializeField] private int flowCount = 400;

    [Header("Warning outline")]
    [ColorUsage(true, true)][SerializeField] private Color outlineColor = new Color(1f, 0.1f, 0.05f, 1f);
    [SerializeField] private float outlineWidth = 0.12f;
    [Tooltip("Time for the line to open into the full shape (part of the charge time)")]
    [SerializeField] private float outlineOpenTime = 0.35f;
    [SerializeField] private PulseStyle outlinePulseStyle = PulseStyle.SpeedUp;
    [Tooltip("Pulses per second")]
    [SerializeField] private float outlinePulseSpeed = 3f;
    [Range(0f, 1f)][SerializeField] private float outlinePulseAmount = 0.6f;
    [Tooltip("Outline where the players are")]
    [SerializeField] private bool outlineAtPlayer = true;
    [Tooltip("Outline at the enemy")]
    [SerializeField] private bool outlineAtEnemy = false;
    [Tooltip("Lines from the enemy to the player outline")]
    [SerializeField] private bool outlineEdges = true;
    [Range(0f, 1f)][SerializeField] private float warningFill = 0.12f;

    [Header("Warning sign")]
    [Tooltip("Triangle with an exclamation mark and a text, drawn at the player outline while charging")]
    [SerializeField] private bool showWarningSign = true;
    [SerializeField] private string warningText = "WARNING";
    [Tooltip("Height of the sign in world units. Raise it if the text is too small.")]
    [SerializeField] private float warningSignSize = 3f;
    [ColorUsage(true, true)][SerializeField] private Color warningSignColor = new Color(1f, 0.2f, 0.1f, 1f);

    [Header("Charge particles (fly inward)")]
    [ColorUsage(true, true)][SerializeField] private Color chargeColor = new Color(1f, 0.55f, 0.1f, 1f);
    [SerializeField] private int chargeParticleCount = 90;
    [SerializeField] private float chargeRadius = 3f;
    [Tooltip("Time one particle takes to reach the centre")]
    [SerializeField] private float particleLifetime = 0.6f;
    [SerializeField] private float particleWidth = 0.15f;
    [SerializeField] private float particleStretch = 5f;

    [Header("Orb and flare at the enemy")]
    [SerializeField] private float orbSize = 2f;
    [SerializeField] private float flareSize = 3.5f;

    [Header("Sound (names from your sound system, empty = none)")]
    [SerializeField] private string chargeSoundName = "";
    [SerializeField] private string enemyShootSoundName = "Test";

    [Header("Gizmo")]
    [SerializeField] private bool showAreaAlways = false;

    private State state = State.Idle;
    private float idleTimer;
    private float stateTime;
    private float areaScale = 1f;
    private Vector3 beamOrigin;
    private Quaternion beamRot = Quaternion.Euler(0f, 180f, 0f);
    private float beamLength;
    private readonly float[] hitCooldown = new float[8];

    private MoveEnemy moveEnemy;
    private bool holding, moveWasEnabled;
    private Vector3 heldPosition;

    private void Start()
    {
        idleTimer = startDelay;
        if (!TryGetComponent<MoveEnemy>(out moveEnemy))
            Debug.LogWarning("MoveEnemy component not found on " + gameObject.name);
        UpdateOrigin();
        BuildVisuals(false);
    }

    private void Update()
    {
        if (GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameStateManager.GameState.Ingame) return;

        // Cancels a laser that is still going once the enemy is too close or behind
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
                if (stateTime >= chargeTime) StartFire();
                break;

            case State.Firing:
                stateTime += dt;
                areaScale = BeamScale(stateTime);
                UpdateLength();
                DamagePlayers(dt);
                if (stateTime >= fireTime) EndCycle();
                break;
        }
    }

    private void LateUpdate()
    {
        if (holding) transform.position = heldPosition;
        if (state == State.Idle) return;

        UpdateOrigin();
        Render(state == State.Charging, stateTime, beamOrigin, beamRot, beamLength);
    }

    // ---------------------------------------------------------------- cycle

    private void StartCharge()
    {
        state = State.Charging;
        stateTime = 0f;
        areaScale = 1f;
        Hold();
        if (aimAtPlayer) UpdateAim(); else beamRot = Quaternion.Euler(0f, 180f, 0f);
        UpdateLength();
        PlaySound(chargeSoundName);
    }

    private void StartFire()
    {
        state = State.Firing;
        stateTime = 0f;
        areaScale = 0f;
        for (int i = 0; i < hitCooldown.Length; i++) hitCooldown[i] = 0f;
        PlaySound(enemyShootSoundName);
    }

    private void EndCycle()
    {
        state = State.Idle;
        idleTimer = timeBetweenLasers;
        Release();
        if (fx != null) fx.SetActive(false);
    }

    private void Hold()
    {
        if (!holdPosition || holding) return;
        holding = true;
        heldPosition = transform.position;
        if (pauseMoveScript && moveEnemy != null)
        {
            moveWasEnabled = moveEnemy.enabled;
            moveEnemy.enabled = false;
        }
    }

    private void Release()
    {
        if (!holding) return;
        holding = false;
        if (pauseMoveScript && moveEnemy != null) moveEnemy.enabled = moveWasEnabled;
    }

    private float BeamScale(float t)
    {
        float grow = growTime > 0f ? Mathf.Clamp01(t / growTime) : 1f;
        float fade = fadeOutTime > 0f ? Mathf.Clamp01((fireTime - t) / fadeOutTime) : 1f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(grow, fade));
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

    // ---------------------------------------------------------------- visuals (game and preview)

   private static readonly float[] LayerSizes = { 1f, 0.62f, 0.32f };

    private GameObject fx;
    private Material mat;
    private MaterialPropertyBlock mpb;
    private MeshRenderer[] layers;
    private MeshRenderer fill, orb, gather;
    private LineRenderer nearLine, farLine;
    private LineRenderer[] edges;
    private Mesh gatherMesh;
    private MeshRenderer sparks;
    private Mesh sparkMesh;
        private MeshRenderer frontGlow;
    private static Mesh frontMesh;
    private Transform signRoot;
    private LineRenderer signTriangle;
    private TextMesh signBang, signWord;
    private static Font signFont;
    private static Mesh orbMesh;
    private static Texture2D softDot;
    private static Texture2D glowTex;
    private static Mesh glowMesh;
    private static readonly Mesh[] unitMeshes = new Mesh[4];
    private static readonly List<Vector3> pv = new List<Vector3>();
    private static readonly List<Vector2> pu = new List<Vector2>();
    private static readonly List<Color> pc = new List<Color>();
    private static readonly List<int> pt = new List<int>();

    private void BuildVisuals(bool preview)
    {
        Shader shader = Shader.Find("Eliminator/LaserAdditive");
        if (shader == null)
        {
            Debug.LogWarning("EnemyLaser: LaserAdditive.shader not found. Put it in a Resources folder.");
            shader = Shader.Find("Sprites/Default");
        }
        mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        mpb = new MaterialPropertyBlock();
        if (softDot == null) softDot = MakeSoftDot();
        if (glowTex == null) glowTex = MakeGlowTex();

        fx = new GameObject("LaserFX (" + name + ")");
        // Needed so the preview also shows when editing a prefab
        if (preview && gameObject.scene.IsValid())
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fx, gameObject.scene);

        layers = new MeshRenderer[LayerSizes.Length];
        for (int i = 0; i < layers.Length; i++) layers[i] = MakeMesh("Beam" + i);
        fill = MakeMesh("WarningFill");
        orb = MakeMesh("Orb");
        gather = MakeMesh("ChargeParticles");

        if (orbMesh == null) orbMesh = BuildOrbMesh();
        orb.GetComponent<MeshFilter>().sharedMesh = orbMesh;
        gatherMesh = new Mesh { name = "LaserGather", hideFlags = HideFlags.HideAndDontSave };
        gather.GetComponent<MeshFilter>().sharedMesh = gatherMesh;
        sparks = MakeMesh("Sparks");
        sparkMesh = new Mesh { name = "LaserSparks", hideFlags = HideFlags.HideAndDontSave };
        sparks.GetComponent<MeshFilter>().sharedMesh = sparkMesh;
        frontGlow = MakeMesh("FrontGlow");

        nearLine = MakeLine("OutlineNear", true);
        farLine = MakeLine("OutlineFar", true);
        edges = new LineRenderer[4];
        for (int i = 0; i < edges.Length; i++) edges[i] = MakeLine("OutlineEdge" + i, false);

        BuildSign();

        if (preview)
            foreach (Transform t in fx.GetComponentsInChildren<Transform>(true))
                t.gameObject.hideFlags = HideFlags.HideAndDontSave;

        fx.SetActive(false);
    }

    private GameObject MakeChild(string label)
    {
        GameObject go = new GameObject(label);
        go.transform.SetParent(fx.transform, false);
        return go;
    }

    private MeshRenderer MakeMesh(string label)
    {
        GameObject go = MakeChild(label);
        go.AddComponent<MeshFilter>();
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        Setup(r);
        return r;
    }

    private LineRenderer MakeLine(string label, bool loop)
    {
        LineRenderer l = MakeChild(label).AddComponent<LineRenderer>();
        Setup(l);
        l.useWorldSpace = false;
        l.loop = loop;
        l.numCornerVertices = 2;
        l.startColor = l.endColor = Color.white;
        return l;
    }

    private void Setup(Renderer r)
    {
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private void Tint(Renderer r, Color c, Texture tex, float stripes, float time, float len)
    {
        mpb.Clear();
        mpb.SetColor("_Color", c);
        mpb.SetTexture("_MainTex", tex);
        mpb.SetFloat("_Stripes", stripes);
        mpb.SetFloat("_LaserTime", time);
        mpb.SetFloat("_LaserLength", len);
        mpb.SetFloat("_FlowSpeed", beamFlowSpeed);
        r.SetPropertyBlock(mpb);
    }

    // ---------------------------------------------------------------- warning sign

    private void BuildSign()
    {
        if (signFont == null)
            signFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica", "Liberation Sans" }, 64);

        signRoot = MakeChild("WarningSign").transform;

        signTriangle = MakeLine("SignTriangle", true);
        signTriangle.transform.SetParent(signRoot, false);
        signTriangle.positionCount = 3;

        signBang = MakeText("!");
        signWord = MakeText(warningText);
    }

    private TextMesh MakeText(string content)
    {
        GameObject go = new GameObject("SignText");
        go.transform.SetParent(signRoot, false);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.font = signFont;
        tm.fontSize = 64;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.text = content;
        go.GetComponent<MeshRenderer>().sharedMaterial = signFont.material;
        return tm;
    }

    private void DrawSign(float t, float pulse, float z, float len)
    {
        float s = Mathf.Max(0.1f, warningSignSize);

        signRoot.localPosition = new Vector3(0f, 0f, z);
        Camera cam = Camera.main;
        signRoot.rotation = cam != null ? cam.transform.rotation : fx.transform.rotation;

        // pops in quickly, then blinks together with the outline
        Color c = warningSignColor;
        c.a *= Mathf.Clamp01(t / 0.2f) * (1f - 0.7f * pulse);

        signTriangle.SetPosition(0, new Vector3(0f, s * 0.55f, 0f));
        signTriangle.SetPosition(1, new Vector3(-s * 0.62f, -s * 0.45f, 0f));
        signTriangle.SetPosition(2, new Vector3(s * 0.62f, -s * 0.45f, 0f));
        signTriangle.widthMultiplier = s * 0.07f;
        Tint(signTriangle, c, Texture2D.whiteTexture, 0f, 0f, 1f);

        Color tc = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(c.a));

        signBang.transform.localPosition = new Vector3(0f, -s * 0.05f, 0f);
        signBang.characterSize = 0.1f * s * 0.55f;
        signBang.color = tc;

        if (signWord.text != warningText) signWord.text = warningText;
        signWord.transform.localPosition = new Vector3(0f, -s * 0.8f, 0f);
        signWord.characterSize = 0.1f * s * 0.3f;
        signWord.color = tc;
    }

    // Draws one moment of the attack. t = seconds since the charge or the fire started.
    private void Render(bool charging, float t, Vector3 origin, Quaternion rot, float len)
    {
        if (fx == null) return;
        fx.SetActive(true);
        fx.transform.SetPositionAndRotation(origin, rot);

        Texture white = Texture2D.whiteTexture;
        float targetZ = lengthMode == LengthMode.ToPlayerPlane ? Mathf.Max(0.5f, len - extraLength) : len;

        foreach (MeshRenderer r in layers) r.enabled = !charging;
        sparks.enabled = !charging;
        frontGlow.enabled = !charging;
        gather.enabled = charging;
        fill.enabled = charging && warningFill > 0f;
        nearLine.enabled = charging && outlineAtEnemy;
        farLine.enabled = charging && outlineAtPlayer;
        foreach (LineRenderer l in edges) l.enabled = charging && outlineEdges;
        if (signRoot != null) signRoot.gameObject.SetActive(charging && showWarningSign);

        if (charging)
        {
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, chargeTime));
            float open = Mathf.Clamp01(t / Mathf.Max(0.01f, outlineOpenTime));
            float pulse = Pulse(t);                       // 0 = bright, 1 = dim

            // First a line grows sideways, then it opens up into the shape
            float w = size.x * 0.5f * Mathf.SmoothStep(0f, 1f, open / 0.4f);
            float h = Mathf.Max(0.01f, size.y * 0.5f * Mathf.SmoothStep(0f, 1f, (open - 0.4f) / 0.6f));

            Color lc = outlineColor; lc.a *= 1f - outlinePulseAmount * pulse;
            float width = outlineWidth * (1f + outlinePulseAmount * (1f - pulse));

            DrawLoop(nearLine, w, h, 0f, width, lc);
            DrawLoop(farLine, w, h, targetZ, width, lc);

            for (int i = 0; i < edges.Length; i++)
            {
                Vector2 c = shape == AreaShape.Rectangle
                    ? new Vector2(i == 0 || i == 3 ? -w : w, i < 2 ? -h : h)
                    : new Vector2(Mathf.Cos(i * Mathf.PI * 0.5f) * w, Mathf.Sin(i * Mathf.PI * 0.5f) * h);
                edges[i].positionCount = 2;
                edges[i].SetPosition(0, Vector3.zero);
                edges[i].SetPosition(1, new Vector3(c.x, c.y, targetZ));
                edges[i].widthMultiplier = width * 0.5f;
                Color ec = lc; ec.a *= 0.4f;
                Tint(edges[i], ec, white, 0f, t, len);
            }

            fill.GetComponent<MeshFilter>().sharedMesh = GetUnitMesh(shape, true);
            fill.transform.localPosition = Vector3.zero;
            fill.transform.localScale = new Vector3(w * 2f, h * 2f, targetZ);
            Color fc = outlineColor; fc.a = warningFill * p * (1f - 0.5f * pulse);
            Tint(fill, fc, white, 0f, t, len);

            if (signRoot != null && showWarningSign) DrawSign(t, pulse, targetZ, len);

            BuildGather(t, p);
            Tint(gather, chargeColor, softDot, 0f, t, len);

            orb.enabled = orbSize > 0f;
            orb.transform.localScale = Vector3.one * (orbSize * Mathf.Lerp(0.15f, 1f, p));
            Color oc = chargeColor; oc.a *= p;
            Tint(orb, oc, softDot, 0f, t, len);
        }
        else
        {
            float s = BeamScale(t);
            float reach = growTime > 0f ? Mathf.Clamp01(t / growTime) : 1f;
            frontGlow.GetComponent<MeshFilter>().sharedMesh = GetFrontMesh();
            float fgW = (size.x + size.y) * 0.5f * s * 1.6f;
            frontGlow.transform.localScale = new Vector3(fgW, fgW, Mathf.Max(0.01f, len * reach));
            Color fgc = Color.Lerp(beamColor, beamCoreColor, 0.35f);
            fgc.a *= s;
            Tint(frontGlow, fgc, softDot, -1f, t, len);
            BuildSparks(t, s, len);
            Tint(sparks, sparkColor, softDot, 0f, t, len);

            // Hard jumps instead of a smooth wave, plus a blast punch at the start
            float zapStep = Mathf.Floor(t * beamPulseSpeed);
            float zapRand = Mathf.Repeat(Mathf.Sin(zapStep * 12.9898f) * 43758.5453f, 1f);
            float pulse = 1f + (zapRand - 0.5f) * 2f * beamPulseAmount;
            pulse *= 1f + blastPunch * Mathf.Exp(-t * 10f);

            for (int i = 0; i < layers.Length; i++)
            {
                float k = LayerSizes[i] * s * pulse;
                layers[i].GetComponent<MeshFilter>().sharedMesh = GetGlowMesh();
                float w = Mathf.Max(0.001f, (size.x + size.y) * 0.5f * k * 2f);

                layers[i].transform.localScale = new Vector3(w, w, Mathf.Max(0.01f, len * reach));
                Color c = Color.Lerp(beamColor, beamCoreColor, i / (layers.Length - 1f));
                c.a *= s;
                Tint(layers[i], c, glowTex, -1f, t, len);
            }

            orb.enabled = flareSize > 0f;
            orb.transform.localScale = Vector3.one * Mathf.Max(0.001f, flareSize * s * pulse);
            Color oc = beamCoreColor; oc.a = s;
            Tint(orb, oc, softDot, 0f, t, len);
        }
    }

    private float Pulse(float t)
    {
        float cycles = t * outlinePulseSpeed;
        if (outlinePulseStyle == PulseStyle.SpeedUp)      // 1x speed at the start, 3x just before firing
            cycles = outlinePulseSpeed * (t + t * t / Mathf.Max(0.01f, chargeTime));
        float wave = 0.5f - 0.5f * Mathf.Cos(cycles * Mathf.PI * 2f);
        return outlinePulseStyle == PulseStyle.Blink ? (wave > 0.5f ? 1f : 0f) : wave;
    }

    private void DrawLoop(LineRenderer l, float w, float h, float z, float width, Color c)
    {
        int n = shape == AreaShape.Rectangle ? 4 : 48;
        l.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            Vector3 p;
            if (shape == AreaShape.Rectangle)
                p = new Vector3(i == 0 || i == 3 ? -w : w, i < 2 ? -h : h, z);
            else
            {
                float a = Mathf.PI * 2f * i / n;
                p = new Vector3(Mathf.Cos(a) * w, Mathf.Sin(a) * h, z);
            }
            l.SetPosition(i, p);
        }
        l.widthMultiplier = width;
        Tint(l, c, Texture2D.whiteTexture, 0f, 0f, 1f);
    }

    // Streaks that start on a sphere and end in the centre
    private void BuildGather(float t, float progress)
    {
        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        float life = Mathf.Max(0.05f, particleLifetime);
        int count = Mathf.Clamp(chargeParticleCount, 0, 1000);

        for (int i = 0; i < count; i++)
        {
            float f = Mathf.Repeat(t / life + i * 0.618034f, 1f);     // 0 = just born, 1 = at centre
            if (f * life > t) continue;                               // not born yet
            if (Mathf.Repeat(i * 0.754877f, 1f) > Mathf.Lerp(0.25f, 1f, progress)) continue;

            float y = 1f - 2f * (i + 0.5f) / count;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float th = i * 2.399963f;
            Vector3 dir = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);

            Vector3 head = dir * (chargeRadius * (1f - f));
            Vector3 tail = head + dir * (particleWidth * particleStretch * (0.4f + f));
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Color c = new Color(1f, 1f, 1f, Mathf.Clamp01(f * 4f));

            AddQuad(head, tail, side * particleWidth * 0.5f, c);
            AddQuad(head, tail, Vector3.Cross(dir, side) * particleWidth * 0.5f, c);
        }

        gatherMesh.Clear();
        gatherMesh.SetVertices(pv);
        gatherMesh.SetUVs(0, pu);
        gatherMesh.SetColors(pc);
        gatherMesh.SetTriangles(pt, 0);
        gatherMesh.RecalculateBounds();
    }
    // Streaks that shoot off the beam surface outward and forward
    private void BuildSparks(float t, float s, float len)
    {
        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        int count = Mathf.Clamp(sparkCount, 0, 1000);
        float rx = size.x * 0.5f, ry = size.y * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float life = 0.35f + 0.5f * Mathf.Repeat(i * 0.754877f, 1f);
            float ph = t / life + i * 0.618034f;
            float f = Mathf.Repeat(ph, 1f);
            float seed = i * 12.9898f + Mathf.Floor(ph) * 78.233f;
            float rz = Mathf.Repeat(Mathf.Sin(seed) * 43758.5453f, 1f);
            float ra = Mathf.Repeat(Mathf.Sin(seed * 1.7f + 3.1f) * 43758.5453f, 1f) * Mathf.PI * 2f;
            float rr = Mathf.Repeat(Mathf.Sin(seed * 2.3f + 5.7f) * 43758.5453f, 1f);

            Vector3 dir = new Vector3(Mathf.Cos(ra), Mathf.Sin(ra), 0f);
            float startK = (0.6f + 0.4f * rr) * s;
            Vector3 start = new Vector3(dir.x * rx * startK, dir.y * ry * startK, rz * len);
            Vector3 vel = (dir + Vector3.forward * 0.5f).normalized;

            Vector3 head = start + vel * (sparkSpeed * f * life * 2f);
            Vector3 tail = head - vel * (sparkLength * (1f - 0.5f * f));
            Vector3 side = Vector3.Cross(vel, Vector3.up).normalized;
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            Color c = new Color(1f, 1f, 1f, (1f - f) * s);

            AddQuad(head, tail, side * sparkWidth * 0.5f, c);
            AddQuad(head, tail, Vector3.Cross(vel, side) * sparkWidth * 0.5f, c);
        }
        // Small streaks racing down the inside of the beam
        int flow = Mathf.Clamp(flowCount, 0, 1500);
        float fw = Mathf.Max(0.02f, sparkWidth * 0.5f);
        for (int i = 0; i < flow; i++)
        {
            float spd = 0.6f + 0.8f * Mathf.Repeat(i * 0.754877f, 1f);
            float z = Mathf.Repeat(i * 0.618034f + t * sparkSpeed * 6f * spd / Mathf.Max(1f, len), 1f) * len;
            float ang = i * 2.399963f + Mathf.Sin(t * 3f + i) * 0.5f;
            float rad = Mathf.Sqrt(Mathf.Repeat(i * 0.56984f, 1f)) * 0.85f * s;
            Vector3 head = new Vector3(
                Mathf.Cos(ang) * rx * rad + Mathf.Sin(t * 14f + i * 1.7f) * 0.08f,
                Mathf.Sin(ang) * ry * rad + Mathf.Cos(t * 12f + i * 2.3f) * 0.08f, z);
            Vector3 tail = head - Vector3.forward * (sparkLength * 0.8f);
            float al = 0.8f * s * Mathf.Clamp01(z / 2f) * Mathf.Clamp01((len - z) / 2f);
            Color c = new Color(1f, 1f, 1f, al);
            AddQuad(head, tail, Vector3.right * fw, c);
            AddQuad(head, tail, Vector3.up * fw, c);
        }
        sparkMesh.Clear();
        sparkMesh.SetVertices(pv);
        sparkMesh.SetUVs(0, pu);
        sparkMesh.SetColors(pc);
        sparkMesh.SetTriangles(pt, 0);
        sparkMesh.RecalculateBounds();
    }
    // 24 soft round discs stacked along the beam. Solid from the front, edge-on (invisible) from the side.
    private static Mesh GetFrontMesh()
    {
        if (frontMesh != null) return frontMesh;
        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        List<Vector3> nrm = new List<Vector3>();
        const int n = 24;
        for (int i = 0; i < n; i++)
        {
            float z = i / (n - 1f);
            int v = pv.Count;
            pv.Add(new Vector3(-0.5f, -0.5f, z)); pv.Add(new Vector3(0.5f, -0.5f, z));
            pv.Add(new Vector3(0.5f, 0.5f, z)); pv.Add(new Vector3(-0.5f, 0.5f, z));
            pu.Add(new Vector2(0f, 0f)); pu.Add(new Vector2(1f, 0f)); pu.Add(new Vector2(1f, 1f)); pu.Add(new Vector2(0f, 1f));
            for (int k = 0; k < 4; k++) { pc.Add(new Color(1f, 1f, 1f, 0.3f)); nrm.Add(Vector3.forward); }
            Quad(pt, v, v + 1, v + 2, v + 3);
        }
        frontMesh = MakeAsset("LaserFront");
        frontMesh.SetNormals(nrm);
        return frontMesh;
    }
    private static void AddQuad(Vector3 a, Vector3 b, Vector3 half, Color c)
    {
        int n = pv.Count;
        pv.Add(a - half); pv.Add(a + half); pv.Add(b + half); pv.Add(b - half);
        pu.Add(new Vector2(0f, 0f)); pu.Add(new Vector2(0f, 1f)); pu.Add(new Vector2(1f, 1f)); pu.Add(new Vector2(1f, 0f));
        for (int i = 0; i < 4; i++) pc.Add(c);
        Quad(pt, n, n + 1, n + 2, n + 3);
    }

    private void DestroyVisuals()
    {
        Kill(fx); Kill(mat); Kill(gatherMesh); Kill(sparkMesh);
        fx = null; mat = null; gatherMesh = null;
        signRoot = null; signTriangle = null; signBang = null; signWord = null;
    }

    private static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
    // Full, solid body that only softens at the very edge, soft fade at both ends
    private static Texture2D MakeGlowTex()
    {
        const int w = 128, h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.4f);   // wide plateau, soft edge
                float v = (y + 0.5f) / h;
                a *= Mathf.SmoothStep(0f, 1f, v / 0.06f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    // A round tube, 1 wide and 1 long along +Z. The texture is sampled along its length only.
    // Eight flat strips crossed around the beam axis. Each strip carries its own normal
    // so the shader can fade it out when it is seen edge-on.
    private static Mesh GetGlowMesh()
    {
        if (glowMesh != null) return glowMesh;
        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        List<Vector3> nrm = new List<Vector3>();
        for (int k = 0; k < 8; k++)
        {
            float a = Mathf.PI * k / 8f;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;
            Vector3 nn = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            int n = pv.Count;
            pv.Add(-d); pv.Add(d); pv.Add(d + Vector3.forward); pv.Add(-d + Vector3.forward);
            pu.Add(new Vector2(0f, 0f)); pu.Add(new Vector2(1f, 0f)); pu.Add(new Vector2(1f, 1f)); pu.Add(new Vector2(0f, 1f));
            for (int i = 0; i < 4; i++) { pc.Add(Color.white); nrm.Add(nn); }
            Quad(pt, n, n + 1, n + 2, n + 3);
        }
        glowMesh = MakeAsset("LaserGlow");
        glowMesh.SetNormals(nrm);
        return glowMesh;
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

    // Three crossed 1 x 1 squares, so the glow is visible from any side
    private static Mesh BuildOrbMesh()
    {
        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        Vector3 x = Vector3.right * 0.5f, y = Vector3.up * 0.5f, z = Vector3.forward * 0.5f;
        AddQuad(-x, x, y, Color.white);
        AddQuad(-z, z, y, Color.white);
        AddQuad(-x, x, z, Color.white);
        return MakeAsset("LaserOrb");
    }

    // A tube or an end face, 1 wide, 1 tall and 1 long along +Z. Scaled to (width, height, length).
    private static Mesh GetUnitMesh(AreaShape s, bool face)
    {
        int index = (int)s * 2 + (face ? 1 : 0);
        if (unitMeshes[index] != null) return unitMeshes[index];

        pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear();
        int n = s == AreaShape.Rectangle ? 4 : 40;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = Corner(s, i, n), b = Corner(s, i + 1, n);
            int v = pv.Count;
            if (face)
            {
                pv.Add(new Vector3(0f, 0f, 1f)); pv.Add(new Vector3(a.x, a.y, 1f)); pv.Add(new Vector3(b.x, b.y, 1f));
                pu.Add(Vector2.zero); pu.Add(Vector2.zero); pu.Add(Vector2.zero);
                for (int k = 0; k < 3; k++) pc.Add(Color.white);
                pt.Add(v); pt.Add(v + 1); pt.Add(v + 2);
            }
            else
            {
                pv.Add(new Vector3(a.x, a.y, 0f)); pv.Add(new Vector3(b.x, b.y, 0f));
                pv.Add(new Vector3(b.x, b.y, 1f)); pv.Add(new Vector3(a.x, a.y, 1f));
                float u0 = (float)i / n, u1 = (float)(i + 1) / n;
                pu.Add(new Vector2(u0, 0f)); pu.Add(new Vector2(u1, 0f)); pu.Add(new Vector2(u1, 1f)); pu.Add(new Vector2(u0, 1f));
                for (int k = 0; k < 4; k++) pc.Add(Color.white);
                Quad(pt, v, v + 1, v + 2, v + 3);
            }
        }
        unitMeshes[index] = MakeAsset("LaserUnit" + index);
        return unitMeshes[index];
    }

    private static Vector2 Corner(AreaShape s, int i, int n)
    {
        i %= n;
        if (s == AreaShape.Rectangle)
            return new Vector2(i == 0 || i == 3 ? -0.5f : 0.5f, i < 2 ? -0.5f : 0.5f);
        float a = Mathf.PI * 2f * i / n;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f;
    }

    private static Mesh MakeAsset(string label)
    {
        Mesh m = new Mesh { name = label, hideFlags = HideFlags.HideAndDontSave };
        m.SetVertices(pv);
        m.SetUVs(0, pu);
        m.SetColors(pc);
        m.SetTriangles(pt, 0);
        m.RecalculateBounds();
        return m;
    }

    private static void Quad(List<int> t, int a, int b, int c, int d)
    {
        t.Add(a); t.Add(b); t.Add(c);
        t.Add(a); t.Add(c); t.Add(d);
    }

    // ---------------------------------------------------------------- editor preview

#if UNITY_EDITOR
    [System.NonSerialized] public bool previewActive;
    private double previewStart;

    public void StartPreview()
    {
        StopPreview();
        BuildVisuals(true);
        previewStart = UnityEditor.EditorApplication.timeSinceStartup;
        previewActive = true;
        PreviewTick();
    }

    public void StopPreview()
    {
        if (!previewActive) return;
        previewActive = false;
        DestroyVisuals();
    }

    // Loops: charge, fire, one second pause
    public void PreviewTick()
    {
        if (!previewActive || fx == null) return;

        Vector3 origin = muzzle != null ? muzzle.position + originOffset : transform.position + originOffset;
        Quaternion rot = Quaternion.Euler(0f, 180f, 0f);
        float len = Mathf.Max(0.5f, length);
        float charge = Mathf.Max(0.01f, chargeTime);
        float t = (float)((UnityEditor.EditorApplication.timeSinceStartup - previewStart) % (charge + fireTime + 1f));

        if (t < charge) Render(true, t, origin, rot, len);
        else if (t < charge + fireTime) Render(false, t - charge, origin, rot, len);
        else fx.SetActive(false);
    }
#endif

    private void OnDrawGizmos() { if (showAreaAlways) DrawAreaGizmo(); }
    private void OnDrawGizmosSelected() { if (!showAreaAlways) DrawAreaGizmo(); }

    private void DrawAreaGizmo()
    {
        Vector3 origin = muzzle != null ? muzzle.position + originOffset : transform.position + originOffset;
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.6f);
        Gizmos.matrix = Matrix4x4.TRS(origin, Quaternion.Euler(0f, 180f, 0f), new Vector3(size.x, size.y, length));
        Gizmos.DrawWireMesh(GetUnitMesh(shape, false));
        Gizmos.matrix = Matrix4x4.identity;
    }

    // ---------------------------------------------------------------- cleanup

    private void OnDisable()
    {
        if (!Application.isPlaying) return;
        if (state != State.Idle) EndCycle();
    }

    private void OnDestroy()
    {
        if (Application.isPlaying) DestroyVisuals();
    }
}

#if UNITY_EDITOR
/// <summary>Adds the preview button to the EnemyLaser inspector.</summary>
[UnityEditor.CustomEditor(typeof(EnemyLaser))]
public class EnemyLaserEditor : UnityEditor.Editor
{
    private void OnEnable()
    {
        UnityEditor.EditorApplication.update += Tick;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.update -= Tick;
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayMode;
        Stop();
    }

    private void OnPlayMode(UnityEditor.PlayModeStateChange change) { Stop(); }

    private void Stop()
    {
        EnemyLaser l = target as EnemyLaser;
        if (l != null) l.StopPreview();
    }

    private void Tick()
    {
        EnemyLaser l = target as EnemyLaser;
        if (l == null || !l.previewActive) return;
        l.PreviewTick();
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();   // refreshes the Game view
        UnityEditor.SceneView.RepaintAll();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EnemyLaser l = (EnemyLaser)target;
        GUILayout.Space(8);
        if (Application.isPlaying)
        {
            UnityEditor.EditorGUILayout.HelpBox("The preview is for edit mode.", UnityEditor.MessageType.Info);
            return;
        }
        if (!l.gameObject.scene.IsValid())
        {
            UnityEditor.EditorGUILayout.HelpBox("Open the prefab (or select the enemy in a scene) to preview.", UnityEditor.MessageType.Info);
            return;
        }

        if (GUILayout.Button(l.previewActive ? "Stop preview" : "Preview charge + laser", GUILayout.Height(28)))
        {
            if (l.previewActive) l.StopPreview(); else l.StartPreview();
            UnityEditor.SceneView.RepaintAll();
        }
    }
}
#endif