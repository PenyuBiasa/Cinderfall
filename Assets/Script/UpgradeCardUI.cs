using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeCardUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image accent;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text stackText;

    private UpgradeData current;
    private Action<UpgradeData> onPicked;

    private void Awake()
    {
        button.onClick.AddListener(OnClicked);
    }

    // Public: dipanggil UpgradeSelectionUI
    public void Setup(UpgradeData upgrade, int ownedStack, Color rarityColor, Action<UpgradeData> picked)
    {
        current = upgrade;
        onPicked = picked;

        nameText.text = upgrade.DisplayName;
        descriptionText.text = upgrade.Description;

        rarityText.text = upgrade.Rarity.ToString().ToUpper();
        rarityText.color = rarityColor;
        accent.color = rarityColor;

        stackText.text = ownedStack > 0 ? $"Dimiliki x{ownedStack}" : "BARU";

        icon.gameObject.SetActive(upgrade.Icon != null);
        icon.sprite = upgrade.Icon;
    }

    private void OnClicked()
    {
        onPicked?.Invoke(current);
    }
}