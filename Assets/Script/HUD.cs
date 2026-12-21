using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private Slider burnBar;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text reasonText;

    [Header("Drone")]
    [SerializeField] private DroneSkill drone;
    [SerializeField] private TMP_Text droneText;
    [SerializeField] private Slider droneGauge;

    [Header("Burst")]
    [SerializeField] private BurstController burst;
    [SerializeField] private Slider burstGauge;
    [SerializeField] private TMP_Text burstText;

    [Header("Water Tank")]
    [SerializeField] private WaterTank tank;
    [SerializeField] private Slider waterGauge;
    [SerializeField] private Image waterFill;
    [SerializeField] private Color normalColor = new Color(0.3f, 0.7f, 1f);
    [SerializeField] private Color reloadColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("References")]
    [SerializeField] private WaveSpawner spawner;


    private void Start()
    {
        gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;

        livesText.text = $"Nyawa : {gm.Lives}/{gm.MaxLives}";
        waveText.text = $"Wave {Mathf.Max(1, spawner.CurrentWave)}";
        burnBar.value = gm.Burn01;

        burstGauge.value = burst.Charge01;
        burstText.text = burst.IsReady ? "BURST SIAP [Q]" : $"Burst {burst.Charge01 * 100f:0}%";

        if (drone != null)
        {
            if (droneGauge != null)
                droneGauge.value = drone.Charge01;

            if (droneText != null)
                droneText.text = drone.IsReady ? "DRONE SIAP [E]" : $"Drone {drone.Charge01 * 100f:0}%";
        }

        waterGauge.value = tank.Level01;
        waterFill.color = tank.IsReloading ? reloadColor : normalColor;

        if (gm.IsGameOver && !gameOverPanel.activeSelf)
        {
            gameOverPanel.SetActive(true);
            reasonText.text = gm.GameOverReason + "\nTekan R untuk main lagi";
        }
    }

}