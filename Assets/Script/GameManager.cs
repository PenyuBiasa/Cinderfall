using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // Public: diakses semua script lewat GameManager.Instance
    public static GameManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private int maxLives = 5;
    [SerializeField] private float maxBurn = 100f;

    // Public (read-only): dibaca HUD, WaterCannon, dan script lain
    public int MaxLives => maxLives;
    public int Lives { get; private set; }
    public float BurnPercent { get; private set; }
    public float Burn01 => BurnPercent / maxBurn;
    public bool IsGameOver { get; private set; }
    public string GameOverReason { get; private set; }

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Lives = maxLives;
    }

    private void Update()
    {
        if (IsGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) Restart();
            return;
        }

        // Semua api yang hidup membakar hutan
        float rate = 0f;
        for (int i = 0; i < Fire.Active.Count; i++)
            rate += Fire.Active[i].BurnRate;

        BurnPercent = Mathf.Clamp(BurnPercent + rate * Time.deltaTime, 0f, maxBurn);

        if (BurnPercent >= maxBurn)
            GameOver("Hutan habis terbakar");
    }

    // Public: dipanggil Fire
    public void ReduceBurn(float amount)
    {
        BurnPercent = Mathf.Max(0f, BurnPercent - amount);
    }

    // Public: dipanggil HeatWaveManager
    public void LoseLife(int amount = 1)
    {
        if (IsGameOver) return;

        Lives = Mathf.Max(0, Lives - amount);
        if (Lives <= 0)
            GameOver("Nyawa habis");
    }

        // Public: dipanggil UpgradeManager
    public void Heal(int amount)
    {
        if (IsGameOver) return;

        Lives = Mathf.Min(maxLives, Lives + amount);
    }

    private void GameOver(string reason)
    {
        IsGameOver = true;
        GameOverReason = reason;
        Time.timeScale = 0f;
        Cursor.visible = true;
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}