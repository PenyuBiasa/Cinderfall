using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Fire))]
public class FireVFX : MonoBehaviour
{
    [Header("Material")]
    [SerializeField] private Material material;          // material dengan shader Cinderfall/FireVFX
    [SerializeField] private int sortingOrder = 3;

    [Header("Ukuran")]
    [SerializeField] private float scale = 0.5f;
    [SerializeField] private float smallMul = 1f;
    [SerializeField] private float mediumMul = 1.4f;
    [SerializeField] private float bossMul = 2.2f;
    [SerializeField] private bool shrinkWithHP = true;
    [SerializeField] private float minHpScale = 0.55f;
    [SerializeField] private bool hideSprites = true;

    [Header("Emisi")]
    [SerializeField] private float intensity = 1f;
    [SerializeField] private float bodyRate = 42f;
    [SerializeField] private float chunkRate = 5f;
    [SerializeField] private float sparkRate = 26f;

    [Header("Warna (HDR)")]
    [ColorUsage(true, true)] [SerializeField] private Color rim   = new Color(0.9f, 0.24f, 0.04f);
    [ColorUsage(true, true)] [SerializeField] private Color body  = new Color(0.8f, 0.5f, 0.12f);
    [ColorUsage(true, true)] [SerializeField] private Color core  = new Color(0.55f, 0.5f, 0.28f);
    [ColorUsage(true, true)] [SerializeField] private Color spark = new Color(1f, 0.5f, 0.15f);

    [Header("Noise / Threshold")]
    [SerializeField] private float noiseScale = 1.6f;
    [SerializeField] private float warp = 0.9f;
    [SerializeField] private float threshold = 0f;
    [SerializeField] private float dissolve = 0.85f;
    [SerializeField] private float scrollSpeed = 1.2f;

    [Header("Flash saat kena air")]
    [SerializeField] private float flashHold = 0.15f;
    [SerializeField] private float blinkHz = 14f;
    [SerializeField] [Range(0f, 1f)] private float flashDim = 0.2f;
    [SerializeField] private float flashStrength = 1f;
    [ColorUsage(true, true)] [SerializeField] private Color flashColor = new Color(1.6f, 1.5f, 1.2f);

    private static readonly int RimId = Shader.PropertyToID("_RimColor");
    private static readonly int BodyId = Shader.PropertyToID("_BodyColor");
    private static readonly int CoreId = Shader.PropertyToID("_CoreColor");
    private static readonly int SparkId = Shader.PropertyToID("_SparkColor");
    private static readonly int FlashColId = Shader.PropertyToID("_FlashColor");
    private static readonly int NoiseId = Shader.PropertyToID("_NoiseScale");
    private static readonly int WarpId = Shader.PropertyToID("_Warp");
    private static readonly int ThId = Shader.PropertyToID("_Threshold");
    private static readonly int DisId = Shader.PropertyToID("_Dissolve");
    private static readonly int ScrId = Shader.PropertyToID("_ScrollSpeed");
    private static readonly int FlashId = Shader.PropertyToID("_Flash");
    private static readonly int IsSparkId = Shader.PropertyToID("_IsSpark");

    private Fire fire;
    private Transform root;
    private readonly List<ParticleSystem> systems = new List<ParticleSystem>();
    private ParticleSystemRenderer bodyR, chunkR, sparkR;
    private MaterialPropertyBlock mpbFire, mpbSpark;

    private float flashTimer;
    private float flash;
    private float baseScale = 1f;

    private void Awake()
    {
        fire = GetComponent<Fire>();

        if (material == null)
        {
            Shader sh = Shader.Find("Cinderfall/FireVFX");
            if (sh == null)
            {
                Debug.LogError("FireVFX: shader Cinderfall/FireVFX tidak ditemukan.", this);
                enabled = false;
                return;
            }
            material = new Material(sh);
        }

        if (hideSprites)
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
                sr.enabled = false;
        }

        float k = scale * (fire.Size == FireSize.Boss ? bossMul :
                           fire.Size == FireSize.Medium ? mediumMul : smallMul);

        root = new GameObject("FireVFX").transform;
        root.SetParent(transform, false);
        root.gameObject.layer = gameObject.layer;

        // badan api: besar, lambat naik, hidup singkat
        ParticleSystem bodyPS = Build("Body", bodyRate * intensity, new Vector2(0.55f, 0.9f),
            new Vector2(0.25f, 0.7f) * k, new Vector2(0.7f, 1.15f) * k * 3.2f, false, k, out bodyR);

        // lidah api: lebih kecil, naik cepat
        ParticleSystem chunkPS = Build("Chunk", chunkRate * intensity, new Vector2(0.9f, 1.5f),
            new Vector2(1.1f, 2.2f) * k, new Vector2(0.34f, 0.7f) * k * 3.2f, false, k, out chunkR);

        // percikan: elips kecil, berkedip
        ParticleSystem sparkPS = Build("Spark", sparkRate * intensity, new Vector2(0.6f, 1.5f),
            new Vector2(1.2f, 3f) * k, new Vector2(0.05f, 0.09f) * k * 2f, true, k, out sparkR);

        mpbFire = new MaterialPropertyBlock();
        mpbSpark = new MaterialPropertyBlock();
        PushProps();

        bodyPS.Play();
        chunkPS.Play();
        sparkPS.Play();
    }

    private void OnEnable()
    {
        if (fire == null) fire = GetComponent<Fire>();
        fire.Damaged += OnDamaged;
        fire.Died += OnDied;
    }

    private void OnDisable()
    {
        if (fire == null) return;
        fire.Damaged -= OnDamaged;
        fire.Died -= OnDied;
    }

    private ParticleSystem Build(string name, float rate, Vector2 life, Vector2 speed, Vector2 size,
                                 bool isSpark, float k, out ParticleSystemRenderer rend)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.layer = gameObject.layer;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startRotation = 0f;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 300;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.rotation = new Vector3(-90f, 0f, 0f);          // arah emisi ke atas (+Y)
        if (isSpark)
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.3f * k;
            shape.position = new Vector3(0f, 0.2f * k, 0f);
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.6f * k, 0.1f * k, 0.01f);
        }

        rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = material;
        rend.sortingOrder = sortingOrder;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        if (isSpark)
        {
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 2f;
            rend.velocityScale = 0.04f;
        }
        else
        {
            rend.renderMode = ParticleSystemRenderMode.Billboard;
        }

        // Stream yang dibaca shader: uv.xy, age01 (uv.z), seed (uv.w)
        rend.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position,
            ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.AgePercent,
            ParticleSystemVertexStream.StableRandomX
        });

        systems.Add(ps);
        return ps;
    }

    private void OnDamaged(float amount)
    {
        flashTimer = flashHold;
    }

    private void Update()
    {
        if (root == null) return;

        // Kedip terang selama api sedang disemprot
        float target = 0f;
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            bool on = Mathf.Repeat(Time.time * blinkHz, 1f) < 0.5f;
            target = (on ? 1f : flashDim) * flashStrength;
        }
        flash = target > flash ? target : Mathf.MoveTowards(flash, target, Time.deltaTime * 10f);

        // Api mengecil seiring HP berkurang
        if (shrinkWithHP)
        {
            float s = Mathf.Lerp(minHpScale, 1f, fire.HP01);
            baseScale = Mathf.MoveTowards(baseScale, s, Time.deltaTime * 2f);
            root.localScale = Vector3.one * baseScale;
        }

        PushProps();
    }

    private void PushProps()
    {
        Fill(mpbFire, 0f);
        Fill(mpbSpark, 1f);
        bodyR.SetPropertyBlock(mpbFire);
        chunkR.SetPropertyBlock(mpbFire);
        sparkR.SetPropertyBlock(mpbSpark);
    }

    private void Fill(MaterialPropertyBlock b, float isSpark)
    {
        b.SetColor(RimId, rim);
        b.SetColor(BodyId, body);
        b.SetColor(CoreId, core);
        b.SetColor(SparkId, spark);
        b.SetColor(FlashColId, flashColor);
        b.SetFloat(NoiseId, noiseScale);
        b.SetFloat(WarpId, warp);
        b.SetFloat(ThId, threshold);
        b.SetFloat(DisId, dissolve);
        b.SetFloat(ScrId, scrollSpeed);
        b.SetFloat(FlashId, Mathf.Clamp01(flash));
        b.SetFloat(IsSparkId, isSpark);
    }

    // Api padam: lepas VFX dari objek, biarkan partikel yang tersisa memudar dulu
    private void OnDied(Fire f)
    {
        if (root == null) return;

        foreach (ParticleSystem ps in systems)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        root.SetParent(null, true);
        Destroy(root.gameObject, 1.6f);
        root = null;
    }
}