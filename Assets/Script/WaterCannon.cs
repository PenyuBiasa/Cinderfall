using UnityEngine;

public class WaterCannon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform nozzle;
    [SerializeField] private Transform crosshair;
    [SerializeField] private WaterStreamVisual visual;
    [SerializeField] private LayerMask fireLayer;
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private WaterTank tank;

    [Header("Spray Stats")]
    [SerializeField] private float damagePerSecond = 15f;
    [SerializeField] private float sprayRadius = 0.6f;

    [Header("Audio")]
    [SerializeField] private AudioSource sprayLoop;   // loop suara semprotan
    [SerializeField] private AudioSource sizzleLoop;  // loop api kena air
    [Range(0f, 1f)] [SerializeField] private float sprayVolume = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float sizzleVolume = 0.6f;
    [SerializeField] private float audioFadeSpeed = 8f;

    // Public (read-only): dibaca CoverController
    public bool IsSpraying { get; private set; }

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        Cursor.visible = false;

        if (sprayLoop != null) { sprayLoop.loop = true; sprayLoop.volume = 0f; }
        if (sizzleLoop != null) { sizzleLoop.loop = true; sizzleLoop.volume = 0f; }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            IsSpraying = false;
            visual.Hide();
            FadeLoop(sprayLoop, false, sprayVolume, dt);
            FadeLoop(sizzleLoop, false, sizzleVolume, dt);
            return;
        }

        // Game dijeda (misal sedang pilih upgrade): jangan bidik atau semprot
        if (Time.timeScale == 0f)
        {
            IsSpraying = false;
            visual.Hide();
            FadeLoop(sprayLoop, false, sprayVolume, dt);
            FadeLoop(sizzleLoop, false, sizzleVolume, dt);
            return;
        }

        // Posisi mouse di dunia game
        Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
        mouse.z = 0f;
        crosshair.position = mouse;

        // Putar nozzle ke arah mouse
        Vector2 dir = mouse - nozzle.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        nozzle.rotation = Quaternion.Euler(0f, 0f, angle);

        // Tahan klik kiri untuk menyemprot
        IsSpraying = tank.Tick(Input.GetMouseButton(0), Time.deltaTime);

        if (!IsSpraying)
        {
            visual.Hide();
            FadeLoop(sprayLoop, false, sprayVolume, dt);
            FadeLoop(sizzleLoop, false, sizzleVolume, dt);
            return;
        }

        visual.Show(nozzle.position, mouse);

        float damage = damagePerSecond * upgrades.DamageMultiplier;
        float radius = sprayRadius;

        bool hitAnyFire = false;
        Collider2D[] hits = Physics2D.OverlapCircleAll(mouse, radius, fireLayer);
        foreach (Collider2D hit in hits)
        {
            Fire fire = hit.GetComponent<Fire>();
            if (fire != null)
            {
                fire.TakeDamage(damage * Time.deltaTime);
                hitAnyFire = true;
            }
        }

        FadeLoop(sprayLoop, true, sprayVolume, dt);
        FadeLoop(sizzleLoop, hitAnyFire, sizzleVolume, dt);
    }

    private void FadeLoop(AudioSource src, bool on, float maxVolume, float dt)
    {
        if (src == null) return;

        if (on && !src.isPlaying) src.Play();

        float sfx = AudioManager.Instance != null ? AudioManager.Instance.SfxSetting : 1f;
        float target = on ? maxVolume * sfx : 0f;
        src.volume = Mathf.MoveTowards(src.volume, target, audioFadeSpeed * dt);

        if (!on && src.volume <= 0f && src.isPlaying) src.Stop();
    }
}