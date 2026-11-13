using UnityEngine;

public enum UpgradeCategory { Offensive, Utility, Defensive, ForestProtection }
public enum UpgradeRarity { Common, Uncommon, Rare, Epic }

public enum UpgradeType
{
    HighPressure,
    QuickReload,
    ExpandedTank,
    HeatResistance,
    HeavyPayload,
    RapidDeployment,
    EmergencyRecovery,
    FieldMedic,
    FireSuppression,
    EfficientExtinguishing
}

[CreateAssetMenu(fileName = "Upgrade_", menuName = "Cinderfall/Upgrade")]
public class UpgradeData : ScriptableObject
{
    [Header("Info")]
    [SerializeField] private string displayName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;

    [Header("Klasifikasi")]
    [SerializeField] private UpgradeType type;
    [SerializeField] private UpgradeCategory category;
    [SerializeField] private UpgradeRarity rarity;

    [Header("Efek")]
    [Tooltip("Berapa kali upgrade ini boleh diambil.")]
    [SerializeField] private int maxStack = 5;
    [Tooltip("Besar efek per 1 stack. Arti angkanya tergantung tipe upgrade.")]
    [SerializeField] private float valuePerStack = 1f;

    // Public (read-only): dibaca UpgradeManager dan UI kartu
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public UpgradeType Type => type;
    public UpgradeCategory Category => category;
    public UpgradeRarity Rarity => rarity;
    public int MaxStack => maxStack;
    public float ValuePerStack => valuePerStack;
}