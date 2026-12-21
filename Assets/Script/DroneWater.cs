using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Efek guyuran air drone. Simulasi dalam piksel (y ke bawah), sama seperti prototipe HTML.
public class DroneWater : MonoBehaviour
{
    [Header("Shader")]
    [SerializeField] private Shader densityShader;
    [SerializeField] private Shader compositeShader;

    [Header("Warna")]
    [SerializeField] private Color outline = new Color(0.07f, 0.25f, 0.55f);
    [SerializeField] private Color body = new Color(0.2f, 0.58f, 0.95f);
    [SerializeField] private Color rim = new Color(0.62f, 0.9f, 1f);

    [Header("Kucuran (satuan piksel)")]
    [SerializeField] private float pourWidth = 70f;
    [SerializeField] private float particlesPerSecond = 220f;
    [SerializeField] private float particleWidth = 22f;
    [SerializeField] private float startSpeed = 350f;
    [SerializeField] private float gravity = 1000f;
    [SerializeField] private float spread = 0.5f;
    [SerializeField] private float splash = 1f;
    [SerializeField] private float smoke = 1f;

    [Header("Tampilan")]
    [SerializeField] private int sortingOrder = 11;
    [SerializeField] private float simFps = 30f;

    private const int Size = 512;          // ukuran render texture
    private const float PixelsPerUnit = 128f;
    private const int MaxParticles = 1500;

    private class Particle
    {
        public int type;                   // 0 = untaian, 1 = tetes, 3 = asap
        public float x, y, vx, vy, w, seed, age, life, startY, groundY;
    }

    private readonly List<Particle> particles = new List<Particle>();
    private readonly List<Vector3> verts = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<Vector3> data = new List<Vector3>();
    private readonly List<int> tris = new List<int>();

    private RenderTexture rt;
    private Material densityMat, compositeMat;
    private Mesh particleMesh, quadMesh;
    private CommandBuffer cmd;

    private bool placed, pouring, stopped;
    private Vector2 nozzle;
    private float ground, clock, accumulator, spawnCount;

    private void Awake()
    {
        rt = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        rt.Create();
        densityMat = new Material(densityShader);
        compositeMat = new Material(compositeShader) { mainTexture = rt };
        particleMesh = new Mesh();
        cmd = new CommandBuffer();

        float h = Size / PixelsPerUnit / 2f;
        quadMesh = new Mesh
        {
            vertices = new[] { new Vector3(-h, -h), new Vector3(h, -h), new Vector3(h, h), new Vector3(-h, h) },
            uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
            triangles = new[] { 0, 2, 1, 0, 3, 2 }
        };
        gameObject.AddComponent<MeshFilter>().sharedMesh = quadMesh;
        MeshRenderer view = gameObject.AddComponent<MeshRenderer>();
        view.sharedMaterial = compositeMat;
        view.sortingOrder = sortingOrder;

        Draw();   // kosongkan render texture
    }

    // Dipanggil Drone tiap frame selama menyiram
    public void Pour(Vector3 from, float groundY)
    {
        float half = Size / PixelsPerUnit / 2f;
        if (!placed)
        {
            // Area efek dikunci di sini, sedikit di atas nozzle
            transform.position = new Vector3(from.x, from.y + 0.75f - half, 0f);
            placed = true;
        }

        nozzle = ToPixel(from);
        ground = ToPixel(new Vector3(from.x, groundY, 0f)).y;
        pouring = true;
    }

    // Berhenti menuang; air yang sudah jatuh tetap diselesaikan
    public void StopPouring()
    {
        pouring = false;
        stopped = true;
    }

    private Vector2 ToPixel(Vector3 world)
    {
        Vector3 d = world - transform.position;
        return new Vector2(Size / 2f + d.x * PixelsPerUnit, Size / 2f - d.y * PixelsPerUnit);
    }

    private void LateUpdate()
    {
        accumulator += Time.deltaTime;     // 0 saat game dijeda
        float stepTime = 1f / simFps;
        if (accumulator < stepTime) return;

        float dt = Mathf.Min(accumulator, 0.1f);
        accumulator = 0f;
        Step(dt);
        Draw();

        if (stopped && particles.Count == 0) Destroy(gameObject);
    }

    private void Step(float dt)
    {
        clock += dt;

        if (pouring)
        {
            spawnCount += particlesPerSecond * dt;
            while (spawnCount >= 1f && particles.Count < MaxParticles)
            {
                spawnCount--;
                float rx = (Random.value + Random.value - 1f) * pourWidth / 2f;
                float edge = Mathf.Abs(rx) / (pourWidth / 2f);
                float y = nozzle.y + Random.Range(-12f, 6f);
                particles.Add(new Particle
                {
                    type = 0, x = nozzle.x + rx * 0.4f, y = y, startY = y, groundY = ground + Random.Range(0f, 14f),
                    vx = rx * 1.5f + Noise() * 10f, vy = startSpeed * Random.Range(0.8f, 1.2f),
                    w = particleWidth * (1f - 0.4f * edge) * Random.Range(0.8f, 1.15f),
                    seed = Random.value, life = 9f
                });
            }
        }

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            Particle p = particles[i];
            p.age += dt;

            if (p.type == 3)
            {
                if (p.age >= p.life) { particles.RemoveAt(i); continue; }
                p.vx *= Mathf.Pow(0.3f, dt);
                p.vy *= Mathf.Pow(0.5f, dt);
            }
            else
            {
                float t = p.type == 0 ? Fall(p) : 0f;
                p.vy += gravity * dt;
                p.vx += (-p.vx * (p.type == 0 ? 0.8f : 1.2f) + Noise() * spread * 300f * (0.2f + t)) * dt;
            }

            p.x += p.vx * dt;
            p.y += p.vy * dt;

            if (p.type == 0 && p.y >= p.groundY)
            {
                particles.RemoveAt(i);
                Land(p);
            }
            else if (p.type == 1 && (p.age >= p.life || (p.vy > 0f && p.y >= p.groundY)))
            {
                particles.RemoveAt(i);
            }
        }
    }

    private void Land(Particle p)
    {
        if (particles.Count >= MaxParticles - 2) return;

        if (Random.value < 0.5f * splash)
        {
            float a = Random.Range(-Mathf.PI * 0.9f, -Mathf.PI * 0.1f);
            float v = Random.Range(80f, 260f);
            particles.Add(new Particle
            {
                type = 1, x = p.x, y = p.groundY - 3f, groundY = p.groundY + Random.Range(0f, 3f),
                vx = Mathf.Cos(a) * v * 0.7f, vy = Mathf.Sin(a) * v,
                w = Random.Range(3f, 7f), seed = Random.value, life = Random.Range(0.5f, 1f)
            });
        }

        if (Random.value < 0.08f * smoke)
        {
            particles.Add(new Particle
            {
                type = 3, x = p.x + Random.Range(-12f, 12f), y = p.groundY - Random.Range(0f, 8f),
                vx = Random.Range(-80f, 80f), vy = -Random.Range(30f, 90f),
                w = Random.Range(20f, 40f), seed = Random.value, life = Random.Range(0.5f, 0.9f)
            });
        }
    }

    private static float Fall(Particle p) => Mathf.Clamp01((p.y - p.startY) / Mathf.Max(1f, p.groundY - p.startY));
    private static float Noise() => (Random.value + Random.value + Random.value - 1.5f) / 1.5f;

    private void Draw()
    {
        verts.Clear(); uvs.Clear(); data.Clear(); tris.Clear();

        foreach (Particle p in particles)
        {
            if (p.type == 3)
            {
                float k = p.age / p.life;
                float s = p.w * (1f + k * 0.7f) * 1.5f;
                Emit(p.x, p.y, s, s, 0f, k, p.seed, 3);
                continue;
            }

            float speed = new Vector2(p.vx, p.vy).magnitude;
            float t = p.type == 0 ? Fall(p) : p.age / p.life;
            float w = p.w * (1f - (p.type == 0 ? 0.25f : 0.3f) * t);
            float length = w * (p.type == 0 ? Mathf.Min(6f, 1.5f + speed / 150f)
                                            : Mathf.Min(3.5f, 1.3f + speed / 240f));
            Emit(p.x, p.y, w * 1.5f, length * 1.5f, Mathf.Atan2(-p.vx, p.vy), t, p.seed, p.type);
        }

        particleMesh.Clear();
        particleMesh.SetVertices(verts);
        particleMesh.SetUVs(0, uvs);
        particleMesh.SetUVs(1, data);
        particleMesh.SetTriangles(tris, 0);

        densityMat.SetFloat("_T", clock);
        densityMat.SetFloat("_Ns", 1.4f);
        densityMat.SetFloat("_Warp", 0.6f);
        densityMat.SetFloat("_Th", 0f);
        densityMat.SetFloat("_Scr", 1.6f);
        densityMat.SetFloat("_Dis", 0.3f);

        cmd.Clear();
        cmd.SetRenderTarget(rt);
        cmd.ClearRenderTarget(false, true, Color.clear);
        cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, Size, 0, Size, -1, 1));
        cmd.DrawMesh(particleMesh, Matrix4x4.identity, densityMat);
        Graphics.ExecuteCommandBuffer(cmd);

        compositeMat.SetVector("_C0", outline);
        compositeMat.SetVector("_C1", body);
        compositeMat.SetVector("_C2", rim);
        compositeMat.SetFloat("_Ot", 0.06f);
    }

    private void Emit(float x, float y, float hx, float hy, float rot, float t, float seed, int type)
    {
        float c = Mathf.Cos(rot), s = Mathf.Sin(rot);
        int first = verts.Count;

        for (int i = 0; i < 4; i++)
        {
            float cx = (i == 1 || i == 2) ? 1f : -1f;
            float cy = i >= 2 ? 1f : -1f;
            float lx = cx * hx, ly = cy * hy;
            verts.Add(new Vector3(x + lx * c - ly * s, Size - (y + lx * s + ly * c), 0f));
            uvs.Add(new Vector2(cx * 1.5f, cy * 1.5f));
            data.Add(new Vector3(t, seed, type));
        }

        tris.Add(first); tris.Add(first + 1); tris.Add(first + 2);
        tris.Add(first); tris.Add(first + 2); tris.Add(first + 3);
    }

    private void OnDestroy()
    {
        if (rt != null) rt.Release();
        Destroy(rt);
        Destroy(densityMat);
        Destroy(compositeMat);
        Destroy(particleMesh);
        Destroy(quadMesh);
        cmd?.Release();
    }
}
