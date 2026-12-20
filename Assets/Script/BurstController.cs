using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BurstController : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private KeyCode burstKey = KeyCode.Q;
    [SerializeField] private float cooldown = 30f;
    [SerializeField] private float damageToLargeFires = 40f;
    [SerializeField] private float minCooldown = 10f;

    [Header("References")]
    [SerializeField] private UpgradeManager upgrades;

    [Header("Visual")]
    [SerializeField] private Transform waterSheet;
    [SerializeField] private float sweepDuration = 0.8f;
    [SerializeField] private float startY = 8f;
    [SerializeField] private float endY = -8f;

    // Public (read-only): dibaca HUD
    public float Charge01 { get; private set; }
    public bool IsReady => Charge01 >= 1f;

    private void Start()
    {
        waterSheet.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;

        if (Time.timeScale == 0f)
            return;

        if (!IsReady)
        {
            float effectiveCooldown = Mathf.Max(minCooldown, cooldown - upgrades.BurstCooldownReduction);
            Charge01 = Mathf.Min(1f, Charge01 + Time.deltaTime / effectiveCooldown);
            return;
        }

        if (Input.GetKeyDown(burstKey))
            Activate();
    }

    private void Activate()
    {
        Charge01 = 0f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBurst();

        // Salin daftar dulu karena api bisa padam saat kita loop
        List<Fire> targets = new List<Fire>(Fire.Active);
        foreach (Fire fire in targets)
        {
            if (fire != null)
                fire.ApplyBurst(damageToLargeFires + upgrades.BurstDamageBonus);
        }

        StartCoroutine(Sweep());
    }

    private IEnumerator Sweep()
    {
        waterSheet.gameObject.SetActive(true);

        float t = 0f;
        while (t < sweepDuration)
        {
            t += Time.deltaTime;
            Vector3 p = waterSheet.position;
            p.y = Mathf.Lerp(startY, endY, t / sweepDuration);
            waterSheet.position = p;
            yield return null;
        }

        waterSheet.gameObject.SetActive(false);
    }
}