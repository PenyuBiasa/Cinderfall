using System.Collections.Generic;
using UnityEngine;

public class UpgradeSelectionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaveSpawner spawner;
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private GameObject panel;
    [SerializeField] private UpgradeCardUI[] cards;

    [Header("Rarity Colors")]
    [SerializeField] private Color commonColor = new Color(0.35f, 0.8f, 0.4f);
    [SerializeField] private Color uncommonColor = new Color(0.3f, 0.6f, 1f);
    [SerializeField] private Color rareColor = new Color(0.65f, 0.4f, 0.95f);
    [SerializeField] private Color epicColor = new Color(1f, 0.5f, 0.15f);

    // Public (read-only): dibaca WaveSpawner
    public bool IsSelecting { get; private set; }

    private void OnEnable()
    {
        spawner.WaveCompleted += OnWaveCompleted;
    }

    private void OnDisable()
    {
        spawner.WaveCompleted -= OnWaveCompleted;
    }

    private void Start()
    {
        panel.SetActive(false);
    }

    private void OnWaveCompleted(int wave)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        List<UpgradeData> choices = upgrades.GetChoices();
        if (choices.Count == 0) return;

        for (int i = 0; i < cards.Length; i++)
        {
            bool hasChoice = i < choices.Count;
            cards[i].gameObject.SetActive(hasChoice);
            if (!hasChoice) continue;

            UpgradeData choice = choices[i];
            cards[i].Setup(choice, upgrades.GetStack(choice.Type), ColorOf(choice.Rarity), OnPicked);
        }

        IsSelecting = true;
        panel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.visible = true;
    }

    private void OnPicked(UpgradeData chosen)
    {
        upgrades.Apply(chosen);

        panel.SetActive(false);
        IsSelecting = false;
        Time.timeScale = 1f;
        Cursor.visible = false;
    }

    private Color ColorOf(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Common: return commonColor;
            case UpgradeRarity.Uncommon: return uncommonColor;
            case UpgradeRarity.Rare: return rareColor;
            default: return epicColor;
        }
    }
}