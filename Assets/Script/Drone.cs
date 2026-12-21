using UnityEngine;

public class Drone : MonoBehaviour
{
    private enum State { Launch, Approach, Spray, Leave }

    [Header("Gerak")]
    [SerializeField] private Vector2 launchOffset = new Vector2(2f, 2f);  // ke atas kanan
    [SerializeField] private float launchSpeed = 5f;
    [SerializeField] private float smoothTime = 0.35f;
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float hoverHeight = 1.5f;                    // jarak di atas api

    [Header("Semprot")]
    [SerializeField] private float damagePerSecond = 60f;
    [SerializeField] private float sprayDuration = 2.5f;
    [SerializeField] private DroneWater waterPrefab;
    [SerializeField] private Transform nozzle;            // titik keluar air (child drone)
    [SerializeField] private float groundOffset = -0.3f;  // dasar api relatif ke posisi api

    [Header("Pergi")]
    [SerializeField] private float exitY = 7f;

    private State state = State.Launch;
    private Vector3 launchPoint;
    private Vector3 velocity;
    private Fire target;
    private float sprayTimer;
    private DroneWater water;

    private void Start()
    {
        launchPoint = transform.position + (Vector3)launchOffset;
    }

    private void Update()
    {
        // Ikut berhenti saat game dijeda atau game over
        if (Time.timeScale == 0f) return;

        switch (state)
        {
            case State.Launch: UpdateLaunch(); break;
            case State.Approach: UpdateApproach(); break;
            case State.Spray: UpdateSpray(); break;
            case State.Leave: UpdateLeave(); break;
        }
    }

    private void UpdateLaunch()
    {
        transform.position = Vector3.MoveTowards(transform.position, launchPoint, launchSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, launchPoint) < 0.05f)
            state = State.Approach;
    }

    private void UpdateApproach()
    {
        // Target keburu padam (misal oleh water cannon): cari target lain
        if (target == null) target = FindTarget();

        if (target == null)
        {
            state = State.Leave;
            return;
        }

        Vector3 hover = HoverPoint();
        transform.position = Vector3.SmoothDamp(transform.position, hover, ref velocity, smoothTime, maxSpeed);

        if (Vector3.Distance(transform.position, hover) < 0.15f)
            state = State.Spray;
    }

    private void UpdateSpray()
    {
        sprayTimer += Time.deltaTime;

        // Drone hanya menyiram 1 api: selesai kalau api padam atau waktu habis
        if (target == null || sprayTimer >= sprayDuration)
        {
            StopWater();
            state = State.Leave;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, HoverPoint(), ref velocity, smoothTime, maxSpeed);

        if (water == null) water = Instantiate(waterPrefab);
        Vector3 from = nozzle != null ? nozzle.position : transform.position;
        water.Pour(from, target.transform.position.y + groundOffset);

        target.TakeDamage(damagePerSecond * Time.deltaTime);
    }

    private void UpdateLeave()
    {
        transform.position += Vector3.up * launchSpeed * Time.deltaTime;

        if (transform.position.y > exitY)
            Destroy(gameObject);
    }

    // Air yang sudah jatuh tetap diselesaikan, lalu DroneWater menghapus dirinya
    private void StopWater()
    {
        if (water == null) return;
        water.StopPouring();
        water = null;
    }

    private void OnDestroy()
    {
        StopWater();
    }

    private Vector3 HoverPoint()
    {
        return target.transform.position + Vector3.up * hoverHeight;
    }

    // Prioritas: Boss > Medium > Small. Kalau ukurannya sama, pilih yang terdekat.
    private Fire FindTarget()
    {
        Fire best = null;
        float bestDistance = float.MaxValue;

        foreach (Fire fire in Fire.Active)
        {
            float distance = Vector2.Distance(transform.position, fire.transform.position);

            bool better = best == null
                || fire.Size > best.Size
                || (fire.Size == best.Size && distance < bestDistance);

            if (better)
            {
                best = fire;
                bestDistance = distance;
            }
        }

        return best;
    }
}