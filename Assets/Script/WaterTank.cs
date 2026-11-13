using UnityEngine;

public class WaterTank : MonoBehaviour
{
    [Header("Capacity")]
    [SerializeField] private float capacity = 100f;
    [SerializeField] private float drainPerSecond = 25f;

    [Header("Refill")]
    [SerializeField] private float refillPerSecond = 20f;
    [SerializeField] private float refillDelay = 0.5f;
    [Range(0f, 1f)]
    [SerializeField] private float resumeThreshold = 0.3f;

    [Header("References")]
    [SerializeField] private UpgradeManager upgrades;

    private float level;
    private float idleTimer;

    // Kapasitas dan kecepatan refill setelah dikali upgrade
    private float Capacity => capacity + (upgrades != null ? upgrades.TankCapacityBonus : 0f);
    private float RefillRate => refillPerSecond * (upgrades != null ? upgrades.ReloadSpeedMultiplier : 1f);

    // Public (read-only): dibaca HUD
    public float Level01 => level / Capacity;
    public bool IsReloading { get; private set; }

    private void Awake()
    {
        level = capacity;
    }

    // Public: dipanggil WaterCannon tiap frame.
    // Mengembalikan true kalau pemain boleh menyemprot di frame ini.
    public bool Tick(bool wantsToSpray, float deltaTime)
    {
        // Reload paksa: tangki habis, tunggu terisi sampai batas minimum
        if (IsReloading)
        {
            level = Mathf.Min(Capacity, level + RefillRate * deltaTime);

            if (level >= Capacity * resumeThreshold)
                IsReloading = false;

            return false;
        }

        if (wantsToSpray)
        {
            idleTimer = 0f;
            level -= drainPerSecond * deltaTime;

            if (level <= 0f)
            {
                level = 0f;
                IsReloading = true;
                return false;
            }

            return true;
        }

        // Tidak menyemprot: isi ulang setelah jeda singkat
        idleTimer += deltaTime;
        if (idleTimer >= refillDelay)
            level = Mathf.Min(Capacity, level + RefillRate * deltaTime);

        return false;
    }
}