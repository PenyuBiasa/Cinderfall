using UnityEngine;

public class WaterSwipeVFX : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private string vfxLayer = "WaterVFX";
    [SerializeField] private Shader densityShader;       // Cinderfall/WaterDensity
    [SerializeField] private Shader compositeShader;     // Cinderfall/WaterComposite
    [SerializeField] private int sortingOrder = 6;       // di atas api (3), di bawah StoneCover (9)
    [SerializeField] private int rtHeight = 640;
    [SerializeField] private float groundY = -3.5f;      // tinggi tanah (world Y) tempat air jatuh
    [SerializeField] private int maxParticles = 2500;

    [Header("Swipe")]
    [SerializeField] private float duration = 0.7f;
    [SerializeField] private float flow = 1f;
    [SerializeField] private float width = 70f;
    [SerializeField] private float startFallSpeed = 650f;
    [SerializeField] private float gravity = 1000f;
    [SerializeField] private float inheritSwipe = 0f;
    [SerializeField] private float wind = 0f;
    [SerializeField] private float spread = 0.7f;
    [SerializeField] private float breakup = 0.8f;
    [SerializeField] private float splash = 1f;
    [SerializeField] private float smoke = 1f;
    [SerializeField] private int simFps = 30;

    [Header("Shader")]
    [SerializeField] private float noiseScroll = 1.6f;
    [SerializeField] private float noiseScale = 1.4f;
    [SerializeField] private float noiseWarp = 0.6f;
    [SerializeField] private float threshold = 0f;
    [SerializeField] private float dissolve = 0.3f;
    [SerializeField] private float outlineWidth = 0.06f;

    [Header("Warna")]
    [SerializeField] private Color outlineColor = new Color(0.07f, 0.25f, 0.55f);
    [SerializeField] private Color bodyColor = new Color(0.2f, 0.58f, 0.95f);
    [SerializeField] private Color rimColor = new Color(0.62f, 0.9f, 1f);

    private struct P
    {
        public int k;                 // 0 aliran, 1 tetes, 3 asap
        public float x, y, vx, vy, w, size, seed, age, life, y0, gy;
    }

    private P[] ps;
    private int count;

    // layout (koordinat virtual 640 tinggi, y ke bawah, seperti prototype)
    private float scale, vw, left, top, gy;

    private Camera cam, dcam;
    private RenderTexture rt;
    private Material densityMat, compMat;
    private Mesh mesh;
    private GameObject meshGO, camGO, quad;

    private Vector3[] verts;
    private Vector4[] uv0;
    private Vector2[] uv1;
    private int[] tris;

    private float swT = -1f, aW, acc;
    private bool active;

    private static readonly Vector2[] Corn =
    {
        new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1)
    };

    private static float R(float a, float b) { return Random.Range(a, b); }
    private static float G() { return (Random.value + Random.value + Random.value - 1.5f) / 1.5f; }

    private void Awake()
    {
        cam = mainCamera != null ? mainCamera : Camera.main;
        int layer = LayerMask.NameToLayer(vfxLayer);
        if (cam == null || layer < 0)
        {
            Debug.LogError("WaterSwipeVFX: buat Layer bernama '" + vfxLayer + "' dulu (Edit > Project Settings > Tags and Layers).", this);
            enabled = false;
            return;
        }

        if (densityShader == null) densityShader = Shader.Find("Cinderfall/WaterDensity");
        if (compositeShader == null) compositeShader = Shader.Find("Cinderfall/WaterComposite");
        if (densityShader == null || compositeShader == null)
        {
            Debug.LogError("WaterSwipeVFX: shader belum ditemukan. Drag kedua shader ke Inspector.", this);
            enabled = false;
            return;
        }

        densityMat = new Material(densityShader);
        compMat = new Material(compositeShader);

        ps = new P[maxParticles + 8];
        verts = new Vector3[(maxParticles + 8) * 4];
        uv0 = new Vector4[verts.Length];
        uv1 = new Vector2[verts.Length];
        tris = new int[(maxParticles + 8) * 6];
        for (int i = 0; i < maxParticles + 8; i++)
        {
            int v = i * 4, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
            tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }

        // mesh partikel (koordinat world, tanpa parent)
        meshGO = new GameObject("WaterDensityMesh");
        meshGO.layer = layer;
        mesh = new Mesh();
        mesh.MarkDynamic();
        meshGO.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = meshGO.AddComponent<MeshRenderer>();
        mr.sharedMaterial = densityMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // kamera density: hanya merender layer VFX ke RenderTexture
        camGO = new GameObject("WaterDensityCam");
        camGO.transform.SetParent(cam.transform, false);
        dcam = camGO.AddComponent<Camera>();
        dcam.CopyFrom(cam);
        dcam.cullingMask = 1 << layer;
        dcam.clearFlags = CameraClearFlags.SolidColor;
        dcam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        dcam.depth = cam.depth - 10f;
        dcam.allowHDR = false;
        dcam.allowMSAA = false;
        dcam.enabled = false;
        cam.cullingMask &= ~(1 << layer);   // kamera utama tidak menggambar density mentah

        // quad layar: membaca RT lalu menggambar hasil akhir
        quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "WaterComposite";
        Destroy(quad.GetComponent<Collider>());
        MeshRenderer qr = quad.GetComponent<MeshRenderer>();
        qr.sharedMaterial = compMat;
        qr.sortingOrder = sortingOrder;
        qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        qr.receiveShadows = false;
        quad.SetActive(false);
    }

    private void OnDestroy()
    {
        if (rt != null) { rt.Release(); Destroy(rt); }
        if (meshGO != null) Destroy(meshGO);
        if (camGO != null) Destroy(camGO);
        if (quad != null) Destroy(quad);
    }

    // Public: dipanggil BurstController
    public void Play()
    {
        if (!enabled) return;
        Layout();
        EnsureRT();
        swT = 0f;
        aW = 0f;
        acc = 0f;
        active = true;
        dcam.enabled = true;
        quad.SetActive(true);
    }

    // Public: berapa detik sampai air tiba di posisi ini (dipakai BurstController untuk menunda damage)
    public float HitDelay(Vector3 worldPos)
    {
        Layout();
        float xv = (worldPos.x - left) / scale;
        float yv = (top - worldPos.y) / scale;
        float x0 = -50f, x1 = vw + 50f;
        float u = Mathf.Clamp01((xv - x0) / (x1 - x0));
        float d = Mathf.Max(0f, yv + 55f);
        float fall = (-startFallSpeed + Mathf.Sqrt(startFallSpeed * startFallSpeed + 2f * gravity * d)) / gravity;
        return u * duration + fall;
    }

    private void Layout()
    {
        float h = 2f * cam.orthographicSize;
        float w = h * cam.aspect;
        scale = h / 640f;
        vw = w / scale;
        left = cam.transform.position.x - w * 0.5f;
        top = cam.transform.position.y + h * 0.5f;
        gy = (top - groundY) / scale;
    }

    private void EnsureRT()
    {
        int h = rtHeight;
        int w = Mathf.Max(16, Mathf.RoundToInt(h * cam.aspect));
        if (rt != null && rt.width == w && rt.height == h) return;

        if (rt != null) { dcam.targetTexture = null; rt.Release(); Destroy(rt); }

        rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        rt.filterMode = FilterMode.Bilinear;
        rt.wrapMode = TextureWrapMode.Clamp;
        rt.Create();
        dcam.targetTexture = rt;
        compMat.SetTexture("_DensityTex", rt);
        compMat.SetVector("_Px", new Vector4(1f / w, 1f / h, 0f, 0f));
    }

    private void LateUpdate()
    {
        if (!active) return;

        Layout();
        EnsureRT();

        // simulasi dengan FPS "stepped"
        acc += Mathf.Min(Time.deltaTime, 0.1f);
        float st = 1f / Mathf.Max(1, simFps);
        if (acc >= st)
        {
            int k = Mathf.FloorToInt(acc / st);
            acc -= k * st;
            Step(Mathf.Min(k * st, 0.1f));
        }

        if (swT < 0f && count == 0)
        {
            active = false;
            dcam.enabled = false;
            quad.SetActive(false);
            return;
        }

        // kamera density & quad mengikuti kamera utama
        dcam.orthographicSize = cam.orthographicSize;
        float h = 2f * cam.orthographicSize, w = h * cam.aspect;
        quad.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        quad.transform.localScale = new Vector3(w, h, 1f);

        densityMat.SetFloat("_NoiseScale", noiseScale);
        densityMat.SetFloat("_Warp", noiseWarp);
        densityMat.SetFloat("_Threshold", threshold);
        densityMat.SetFloat("_ScrollSpeed", noiseScroll);
        densityMat.SetFloat("_Dissolve", dissolve);

        compMat.SetColor("_C0", outlineColor);
        compMat.SetColor("_C1", bodyColor);
        compMat.SetColor("_C2", rimColor);
        compMat.SetFloat("_Outline", outlineWidth);

        BuildMesh();
    }

    // ---------------- simulasi ----------------
    private float Fall(ref P p)
    {
        return Mathf.Clamp01((p.y - p.y0) / (p.gy - p.y0));
    }

    private bool Add(P p)
    {
        if (count >= maxParticles) return false;
        ps[count++] = p;
        return true;
    }

    private void SpawnStream(float x, float y, float vx, float w)
    {
        Add(new P { k = 0, x = x, y = y, vx = vx, vy = startFallSpeed * R(0.85f, 1.15f), w = w,
                    seed = Random.value, age = 0f, life = 9f, y0 = y, gy = gy + R(0f, 40f) });
    }

    private void SpawnDrop(float x, float y, float vx, float vy, float w, float life, float ground)
    {
        Add(new P { k = 1, x = x, y = y, vx = vx, vy = vy, w = w, seed = Random.value, age = 0f, life = life, gy = ground });
    }

    private void SpawnSmoke(float x, float y, float vx)
    {
        Add(new P { k = 3, x = x, y = y, vx = vx + R(-110f, 110f), vy = -R(40f, 120f),
                    size = R(34f, 70f), seed = Random.value, age = 0f, life = R(0.6f, 1.1f) });
    }

    private void Land(float x, float ground, float vx)
    {
        if (Random.value < 0.7f * splash && count < maxParticles - 20)
        {
            float a = R(-Mathf.PI * 0.9f, -Mathf.PI * 0.1f), v = R(100f, 380f);
            SpawnDrop(x, ground - 3f, Mathf.Cos(a) * v * 0.7f + vx * 0.2f, Mathf.Sin(a) * v,
                      R(4f, 9f), R(0.5f, 1f), ground + R(0f, 3f));
        }
        if (Random.value < 0.13f * smoke && count < maxParticles - 20)
            SpawnSmoke(x + R(-12f, 12f), ground - R(0f, 8f), vx * 0.25f);
    }

    private void Step(float dt)
    {
        if (swT >= 0f)
        {
            float u0 = Mathf.Clamp01(swT / duration);
            swT += dt;
            float u1 = Mathf.Clamp01(swT / duration);
            float X0 = -50f, X1 = vw + 50f;
            float x0 = X0 + (X1 - X0) * u0, x1 = X0 + (X1 - X0) * u1;
            float evx = (X1 - X0) / duration;
            float wm = 0.45f + 0.55f * Mathf.Sin(Mathf.PI * (u0 + u1) * 0.5f);

            aW += 520f * flow * (vw / 560f) * dt;
            while (aW >= 1f && count < maxParticles - 60)
            {
                aW -= 1f;
                float f = Random.value;
                SpawnStream(x0 + (x1 - x0) * f, -40f + R(-30f, 0f), evx * inheritSwipe + G() * 12f,
                            width * 0.5f * wm * R(0.85f, 1.1f));
            }
            if (aW > 8f) aW = 0f;
            if (swT >= duration) swT = -1f;
        }

        for (int i = count - 1; i >= 0; i--)
        {
            ref P p = ref ps[i];
            p.age += dt;

            if (p.k < 2)
            {
                p.vy += gravity * dt;
                float tt = p.k == 0 ? Fall(ref p) : 0f;
                p.vx += ((wind - p.vx) * (p.k == 1 ? 1.2f : 0.8f) + G() * spread * 300f * (0.2f + tt)) * dt;
                p.x += p.vx * dt;
                p.y += p.vy * dt;

                if (p.k == 0)
                {
                    if (tt > 0.3f && Random.value < breakup * 0.9f * dt && count < maxParticles - 80)
                        SpawnDrop(p.x + G() * p.w * 0.4f, p.y, p.vx + G() * 70f, p.vy * 0.9f,
                                  R(5f, 11f), R(0.8f, 1.4f), p.gy);

                    if (p.y >= p.gy)
                    {
                        Land(p.x, p.gy, p.vx);
                        ps[i] = ps[--count];
                        continue;
                    }
                }
                else if (p.age >= p.life || (p.vy > 0f && p.y >= p.gy))
                {
                    ps[i] = ps[--count];
                    continue;
                }
            }
            else
            {
                if (p.age >= p.life) { ps[i] = ps[--count]; continue; }
                p.vx *= Mathf.Pow(0.3f, dt);
                p.vy *= Mathf.Pow(0.5f, dt);
                p.x += p.vx * dt;
                p.y += p.vy * dt;
            }
        }
    }

    // ---------------- mesh ----------------
    private int vi;

    private void Emit(float x, float y, float hx, float hy, float us, float rot, float t, float seed, float ty)
    {
        float c = Mathf.Cos(rot), s = Mathf.Sin(rot);
        for (int i = 0; i < 4; i++)
        {
            float cx = Corn[i].x, cy = Corn[i].y;
            float lx = cx * hx, ly = cy * hy;
            float px = x + lx * c - ly * s;
            float py = y + lx * s + ly * c;
            verts[vi] = new Vector3(left + px * scale, top - py * scale, 0f);
            uv0[vi] = new Vector4(cx * us, cy * us, t, seed);
            uv1[vi] = new Vector2(ty, 0f);
            vi++;
        }
    }

    private void BuildMesh()
    {
        vi = 0;
        for (int n = 0; n < count; n++)
        {
            ref P p = ref ps[n];
            if (p.k < 2)
            {
                float sp = Mathf.Sqrt(p.vx * p.vx + p.vy * p.vy);
                float t, w, l;
                if (p.k == 0)
                {
                    t = Fall(ref p);
                    w = p.w * (1f - 0.25f * t);
                    l = w * Mathf.Min(6f, 1.5f + sp / 150f);
                }
                else
                {
                    t = p.age / p.life;
                    w = p.w * (1f - 0.3f * t);
                    l = w * Mathf.Min(3.5f, 1.3f + sp / 240f);
                }
                Emit(p.x, p.y, w * 1.5f, l * 1.5f, 1.5f, Mathf.Atan2(-p.vx, p.vy), t, p.seed, p.k);
            }
            else
            {
                float t = p.age / p.life;
                float sz = p.size * (1f + t * 0.7f);
                Emit(p.x, p.y, sz * 1.5f, sz * 1.5f, 1.5f, 0f, t, p.seed, 3f);
            }
        }

        mesh.Clear();
        if (vi == 0) return;
        mesh.SetVertices(verts, 0, vi);
        mesh.SetUVs(0, uv0, 0, vi);
        mesh.SetUVs(1, uv1, 0, vi);
        mesh.SetIndices(tris, 0, (vi / 4) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
    }
}