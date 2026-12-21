using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Efek UI prosedural (tanpa asset, tanpa package). Semua memakai unscaled time.
[RequireComponent(typeof(RectTransform))]
public class UpgradeFx : MonoBehaviour
{
    private class Particle
    {
        public RectTransform rt;
        public Image img;
        public Vector2 velocity;
        public float life, maxLife, size, spin, gravity, grow;
        public Color color;
        public bool implode, confetti;
        public Vector2 from, to;
    }

    private readonly List<Particle> alive = new List<Particle>();
    private static Sprite glow, star, ring, band, rays;
    private float slowTimer, slowFactor = 1f;

    public static Sprite Glow => glow != null ? glow : glow = Make(128, (x, y) =>
        Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 1.6f));

    public static Sprite Star => star != null ? star : star = Make(64, (x, y) =>
        Mathf.Clamp01((0.45f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y))) * 0.45f) * 8f));

    public static Sprite Ring => ring != null ? ring : ring = Make(128, (x, y) =>
        Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.85f) / 0.1f));

    public static Sprite Band => band != null ? band : band = Make(64, (x, y) =>
        Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x)), 2f));

    public static Sprite Rays => rays != null ? rays : rays = Make(512, (x, y) =>
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float beam = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(y, x) * 7f)), 4f);
        return beam * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 4f);
    });

    private static Sprite Make(int size, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(nx, ny)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f);
    }

    public static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private Particle Spawn(Sprite sprite, Vector3 worldPos, Color color, float size, float life)
    {
        var img = NewImage("fx", transform, sprite, color);
        var p = new Particle { img = img, rt = img.rectTransform, color = color, size = size, life = life, maxLife = life };
        p.rt.position = worldPos;
        p.rt.sizeDelta = Vector2.one * size;
        alive.Add(p);
        return p;
    }

    public void Burst(Vector3 pos, Color color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Color c = Color.Lerp(color, Color.white, Random.value * 0.6f);
            var p = Spawn(Star, pos, c, Random.Range(14f, 44f), Random.Range(0.6f, 1.2f));
            p.velocity = Random.insideUnitCircle.normalized * Random.Range(speed * 0.3f, speed);
            p.spin = Random.Range(-360f, 360f);
            p.gravity = 700f;
        }
    }

    // Bara yang naik pelan di sekitar kartu epic/rare
    public void Ember(Vector3 pos, Color color)
    {
        var p = Spawn(Star, pos, color, Random.Range(8f, 22f), Random.Range(0.7f, 1.3f));
        p.velocity = new Vector2(Random.Range(-30f, 30f), Random.Range(60f, 160f));
        p.spin = Random.Range(-120f, 120f);
    }

    public void Shockwave(Vector3 pos, Color color, float size)
    {
        Spawn(Ring, pos, color, size * 0.2f, 0.55f).grow = size;
    }

    // Partikel tersedot ke satu titik selama "duration"
    public void Implode(Vector3 pos, Color color, int count, float radius, float duration)
    {
        for (int i = 0; i < count; i++)
        {
            var p = Spawn(Star, pos, Color.Lerp(color, Color.white, Random.value * 0.5f),
                          Random.Range(12f, 34f), duration * Random.Range(0.6f, 1f));
            p.implode = true;
            p.to = p.rt.anchoredPosition;
            p.from = p.to + Random.insideUnitCircle.normalized * Random.Range(radius * 0.5f, radius);
            p.rt.anchoredPosition = p.from;
        }
    }

    // Hujan confetti dari atas layar
    public void Confetti(Color color, int count)
    {
        Rect r = ((RectTransform)transform).rect;
        for (int i = 0; i < count; i++)
        {
            var pos = new Vector3(Random.Range(r.xMin, r.xMax), r.yMax + Random.Range(0f, 250f));
            Color c = i % 3 == 0 ? Color.white : i % 3 == 1 ? color : new Color(1f, 0.85f, 0.25f);
            var p = Spawn(null, transform.TransformPoint(pos), c, Random.Range(14f, 26f), Random.Range(2.5f, 3.5f));
            p.confetti = true;
            p.velocity = new Vector2(Random.Range(-250f, 250f), Random.Range(-500f, 100f));
            p.spin = Random.Range(-500f, 500f);
            p.gravity = 700f;
        }
    }

    public void SlowMo(float duration, float factor)
    {
        slowTimer = duration;
        slowFactor = factor;
    }

    public void Banner(string text, Color color, TMP_FontAsset font)
    {
        StartCoroutine(BannerRoutine(text, color, font));
    }

    private IEnumerator BannerRoutine(string text, Color color, TMP_FontAsset font)
    {
        var go = new GameObject("banner", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = 150f;
        label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        var rt = label.rectTransform;
        rt.sizeDelta = new Vector2(1400f, 220f);
        rt.anchoredPosition = new Vector2(0f, ((RectTransform)transform).rect.height * 0.38f);

        for (float t = 0f; label != null && t < 1.5f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float k = Mathf.Clamp01(t / 0.18f);
            rt.localScale = Vector3.one * (Mathf.Lerp(3f, 1f, k * k) + Mathf.Sin(t * 9f) * 0.03f);
            label.color = Color.Lerp(Color.white, color, Mathf.Clamp01((t - 0.18f) * 4f)) * new Color(1f, 1f, 1f, k);
            yield return null;
        }
    }

    public void Flash(Color color, float alpha)
    {
        StartCoroutine(FlashRoutine(color, alpha));
    }

    private IEnumerator FlashRoutine(Color color, float alpha)
    {
        var img = NewImage("flash", transform, null, color);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            color.a = alpha * (1f - t / 0.35f);
            img.color = color;
            yield return null;
        }
        Destroy(img.gameObject);
    }

    public void Clear()
    {
        StopAllCoroutines();
        foreach (Transform child in transform) Destroy(child.gameObject);
        alive.Clear();
        slowTimer = 0f;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            dt *= slowFactor;
        }
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Particle p = alive[i];
            p.life -= dt;
            if (p.life <= 0f)
            {
                Destroy(p.rt.gameObject);
                alive.RemoveAt(i);
                continue;
            }

            float k = p.life / p.maxLife;

            if (p.implode)
            {
                float e = 1f - k;
                p.rt.anchoredPosition = Vector2.Lerp(p.from, p.to, e * e * e);
                p.rt.sizeDelta = Vector2.one * (p.size * Mathf.Lerp(0.4f, 1f, e));
                Color ic = p.color;
                ic.a = Mathf.Clamp01(e * 3f);
                p.img.color = ic;
                continue;
            }
            p.velocity *= Mathf.Exp(-2f * dt);
            p.velocity.y -= p.gravity * dt;
            p.rt.anchoredPosition += p.velocity * dt;
            p.rt.Rotate(0f, 0f, p.spin * dt);
            p.rt.sizeDelta = Vector2.one * (p.grow > 0f ? Mathf.Lerp(p.grow, p.size, k * k * k) : p.size * k);

            if (p.confetti)
                p.rt.sizeDelta = new Vector2(p.size, p.size * 0.6f * Mathf.Abs(Mathf.Cos(p.life * 9f + p.size)));

            Color c = p.color;
            c.a *= p.confetti ? Mathf.Clamp01(k * 3f) : k;
            p.img.color = c;
        }
    }
}