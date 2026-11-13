using UnityEngine;

public class WaterCannon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform nozzle;
    [SerializeField] private Transform crosshair;
    [SerializeField] private LineRenderer stream;
    [SerializeField] private LayerMask fireLayer;
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private WaterTank tank;

    [Header("Spray Stats")]
    [SerializeField] private float damagePerSecond = 15f;
    [SerializeField] private float sprayRadius = 0.6f;

    // Public (read-only): dibaca CoverController
    public bool IsSpraying { get; private set; }

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        Cursor.visible = false;
        stream.useWorldSpace = true;
        stream.positionCount = 2;
        stream.enabled = false;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            IsSpraying = false;
            stream.enabled = false;
            return;
        }

        // Game dijeda (misal sedang pilih upgrade): jangan bidik atau semprot
        if (Time.timeScale == 0f)
        {
            IsSpraying = false;
            stream.enabled = false;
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
        stream.enabled = IsSpraying;

        if (!IsSpraying) return;

        stream.SetPosition(0, nozzle.position);
        stream.SetPosition(1, mouse);

        float damage = damagePerSecond * upgrades.DamageMultiplier;
        float radius = sprayRadius;

        Collider2D[] hits = Physics2D.OverlapCircleAll(mouse, radius, fireLayer);
        foreach (Collider2D hit in hits)
        {
            Fire fire = hit.GetComponent<Fire>();
            if (fire != null)
                fire.TakeDamage(damage * Time.deltaTime);
        }
    }
}