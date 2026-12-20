using UnityEngine;

public class WaterStreamVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LineRenderer line;
    [SerializeField] private ParticleSystem splash;     // percikan di titik tembak
    [SerializeField] private ParticleSystem muzzleSpray; // opsional, cipratan di nozzle

    [Header("Shape")]
    [SerializeField] private int segments = 24;
    [SerializeField] private float arcHeight = 0.5f;      // lengkungan, tinggi busur
    [SerializeField] private float wobbleAmount = 0.06f;  // getaran samping
    [SerializeField] private float wobbleFrequency = 6f;
    [SerializeField] private float wobbleSpeed = 14f;

    [Header("Look")]
    [SerializeField] private float baseWidth = 0.12f;
    [SerializeField] private float widthPulse = 0.04f;
    [SerializeField] private float textureScrollSpeed = 4f;

    private Material lineMat;

    private void Awake()
    {
        line.useWorldSpace = true;
        line.positionCount = segments;
        line.textureMode = LineTextureMode.Tile;
        lineMat = line.material; // instance material
        line.enabled = false;
    }

    public void Show(Vector3 from, Vector3 to)
    {
        if (!line.enabled)
        {
            line.enabled = true;
            if (splash != null) splash.Play();
            if (muzzleSpray != null) muzzleSpray.Play();
        }

        Vector3 dir = to - from;
        float dist = dir.magnitude;
        Vector3 perp = dist > 0.001f
            ? new Vector3(-dir.y, dir.x, 0f) / dist
            : Vector3.up;

        // Busur makin kecil kalau targetnya dekat
        float arc = arcHeight * Mathf.Clamp01(dist / 5f);
        float time = Time.time * wobbleSpeed;

        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            Vector3 p = Vector3.Lerp(from, to, t);

            float envelope = Mathf.Sin(t * Mathf.PI); // 0 di ujung, 1 di tengah
            float curve = envelope * arc;
            float wobble = Mathf.Sin(t * wobbleFrequency + time) * wobbleAmount * envelope;

            p += Vector3.up * curve + perp * wobble;
            p.z = 0f;
            line.SetPosition(i, p);
        }

        // Lebar berdenyut
        line.widthMultiplier = baseWidth + Mathf.Sin(Time.time * 25f) * widthPulse;

        // Tekstur air "mengalir" dari nozzle ke target
        lineMat.mainTextureOffset = new Vector2(-Time.time * textureScrollSpeed, 0f);
        line.material.mainTextureScale = new Vector2(dist * 0.5f, 1f);

        if (splash != null) splash.transform.position = to;
        if (muzzleSpray != null) muzzleSpray.transform.position = from;
    }

    public void Hide()
    {
        if (!line.enabled) return;

        line.enabled = false;
        if (splash != null) splash.Stop();
        if (muzzleSpray != null) muzzleSpray.Stop();
    }
}