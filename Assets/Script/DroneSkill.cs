using UnityEngine;

public class DroneSkill : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private KeyCode skillKey = KeyCode.E;
    [SerializeField] private float cooldown = 20f;

    [Header("References")]
    [SerializeField] private Drone dronePrefab;
    [SerializeField] private Transform spawnPoint;   // titik di depan player

    // Public (read-only): dibaca HUD
    public float Charge01 { get; private set; }
    public bool IsReady => Charge01 >= 1f;

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        if (Time.timeScale == 0f) return;

        if (!IsReady)
        {
            Charge01 = Mathf.Min(1f, Charge01 + Time.deltaTime / cooldown);
            return;
        }

        // Kalau tidak ada api, skill tidak terpakai (cooldown tidak terbuang)
        if (Input.GetKeyDown(skillKey) && Fire.Active.Count > 0)
        {
            Charge01 = 0f;
            Instantiate(dronePrefab, spawnPoint.position, Quaternion.identity);
        }
    }
}
