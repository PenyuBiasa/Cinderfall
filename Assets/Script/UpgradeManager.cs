using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaveSpawner spawner;

    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeData[] allUpgrades;
    [SerializeField] private int choiceCount = 3;

    [Header("Rarity Weights")]
    [SerializeField] private float commonWeight = 50f;
    [SerializeField] private float uncommonWeight = 30f;
    [SerializeField] private float rareWeight = 15f;
    [SerializeField] private float epicWeight = 5f;

    [Header("Field Medic")]
    [SerializeField] private int fieldMedicInterval = 5;

    private readonly Dictionary<UpgradeType, int> stacks = new Dictionary<UpgradeType, int>();
    private readonly Dictionary<UpgradeType, UpgradeData> dataByType = new Dictionary<UpgradeType, UpgradeData>();

    // Public (read-only): dibaca WaterCannon
    public float DamageMultiplier => 1f + Total(UpgradeType.HighPressure);

    // Public (read-only): dibaca WaterTank
    public float ReloadSpeedMultiplier => 1f + Total(UpgradeType.QuickReload);
    public float TankCapacityBonus => Total(UpgradeType.ExpandedTank);

    // Public (read-only): dibaca BurstController
    public float BurstDamageBonus => Total(UpgradeType.HeavyPayload);
    public float BurstCooldownReduction => Total(UpgradeType.RapidDeployment);

    // Public (read-only): dibaca Fire
    public float RecoveryMultiplier
    {
        get
        {
            int stack = GetStack(UpgradeType.EfficientExtinguishing);
            return stack == 0 ? 1f : Mathf.Pow(ValueOf(UpgradeType.EfficientExtinguishing), stack);
        }
    }

    // Public (read-only): dibaca HeatWaveManager dan HUD
    public int HeatImmunityCharges { get; private set; }

    // Public: di-subscribe HUD
    public event System.Action<UpgradeData> UpgradeApplied;

        // Public: diakses Fire lewat UpgradeManager.Instance
    public static UpgradeManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;

        foreach (UpgradeData upgrade in allUpgrades)
        {
            if (upgrade == null) continue;

            if (dataByType.ContainsKey(upgrade.Type))
            {
                Debug.LogWarning("UpgradeManager: tipe " + upgrade.Type + " terdaftar lebih dari sekali.", this);
                continue;
            }

            dataByType.Add(upgrade.Type, upgrade);
        }
    }

    private void OnEnable()
    {
        spawner.WaveCompleted += OnWaveCompleted;
    }

    private void OnDisable()
    {
        spawner.WaveCompleted -= OnWaveCompleted;
    }

    // Public: dibaca UI kartu (untuk teks "stack ke-berapa")
    public int GetStack(UpgradeType type)
    {
        return stacks.TryGetValue(type, out int count) ? count : 0;
    }

    // Public: dipanggil HeatWaveManager. true = serangan ditahan, nyawa tidak berkurang.
    public bool TryConsumeHeatImmunity()
    {
        if (HeatImmunityCharges <= 0) return false;

        HeatImmunityCharges--;
        return true;
    }

    // Public: dipanggil UI kartu, mengembalikan beberapa pilihan acak (tanpa kembar)
    public List<UpgradeData> GetChoices()
    {
        List<UpgradeData> pool = new List<UpgradeData>();
        foreach (UpgradeData upgrade in allUpgrades)
        {
            if (upgrade != null && IsAvailable(upgrade))
                pool.Add(upgrade);
        }

        List<UpgradeData> result = new List<UpgradeData>();
        while (result.Count < choiceCount && pool.Count > 0)
        {
            UpgradeRarity rarity = RollRarity(pool);
            List<UpgradeData> candidates = pool.FindAll(u => u.Rarity == rarity);

            UpgradeData picked = candidates[Random.Range(0, candidates.Count)];
            result.Add(picked);
            pool.Remove(picked);
        }

        return result;
    }

    // Public: dipanggil UI kartu saat pemain memilih
    public void Apply(UpgradeData upgrade)
    {
        if (upgrade == null) return;

        stacks[upgrade.Type] = GetStack(upgrade.Type) + 1;

        switch (upgrade.Type)
        {
            case UpgradeType.HeatResistance:
                HeatImmunityCharges += Mathf.RoundToInt(upgrade.ValuePerStack);
                break;

            case UpgradeType.EmergencyRecovery:
                if (GameManager.Instance != null)
                    GameManager.Instance.Heal(Mathf.RoundToInt(upgrade.ValuePerStack));
                break;

            case UpgradeType.FireSuppression:
                if (GameManager.Instance != null)
                    GameManager.Instance.ReduceBurn(upgrade.ValuePerStack);
                break;
        }

        UpgradeApplied?.Invoke(upgrade);
    }

    private void OnWaveCompleted(int wave)
    {
        int medicStack = GetStack(UpgradeType.FieldMedic);
        if (medicStack <= 0 || wave % fieldMedicInterval != 0) return;

        if (GameManager.Instance != null)
            GameManager.Instance.Heal(Mathf.RoundToInt(medicStack * ValueOf(UpgradeType.FieldMedic)));
    }

    private bool IsAvailable(UpgradeData upgrade)
    {
        if (GetStack(upgrade.Type) >= upgrade.MaxStack) return false;

        // Emergency Recovery tidak ditawarkan kalau nyawa sudah penuh
        if (upgrade.Type == UpgradeType.EmergencyRecovery &&
            GameManager.Instance != null &&
            GameManager.Instance.Lives >= GameManager.Instance.MaxLives)
            return false;

        return true;
    }

    // Pilih rarity berdasarkan bobot, hanya dari rarity yang masih ada di pool
    private UpgradeRarity RollRarity(List<UpgradeData> pool)
    {
        UpgradeRarity[] all =
        {
            UpgradeRarity.Common, UpgradeRarity.Uncommon,
            UpgradeRarity.Rare, UpgradeRarity.Epic
        };

        float total = 0f;
        foreach (UpgradeRarity r in all)
        {
            if (pool.Exists(u => u.Rarity == r))
                total += WeightOf(r);
        }

        float roll = Random.Range(0f, total);
        foreach (UpgradeRarity r in all)
        {
            if (!pool.Exists(u => u.Rarity == r)) continue;

            roll -= WeightOf(r);
            if (roll <= 0f) return r;
        }

        return pool[0].Rarity;
    }

    private float WeightOf(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Common: return commonWeight;
            case UpgradeRarity.Uncommon: return uncommonWeight;
            case UpgradeRarity.Rare: return rareWeight;
            default: return epicWeight;
        }
    }

    private float ValueOf(UpgradeType type)
    {
        return dataByType.TryGetValue(type, out UpgradeData data) ? data.ValuePerStack : 0f;
    }

    private float Total(UpgradeType type)
    {
        return GetStack(type) * ValueOf(type);
    }

    [ContextMenu("Debug: Undi 3 Pilihan")]
    private void DebugDraw()
    {
        foreach (UpgradeData upgrade in GetChoices())
            Debug.Log(upgrade.Rarity + " - " + upgrade.DisplayName);
    }
}