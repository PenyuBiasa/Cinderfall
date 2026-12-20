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
    [SerializeField] private WaterSwipeVFX waterVFX;

    // Public (read-only): dibaca HUD
    public float Charge01 { get; private set; }
    public bool IsReady => Charge01 >= 1f;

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
        float damage = damageToLargeFires + upgrades.BurstDamageBonus;

        // Salin daftar dulu karena api bisa padam saat kita loop
        List<Fire> targets = new List<Fire>(Fire.Active);

        if (waterVFX != null)
        {
            waterVFX.Play();
            foreach (Fire fire in targets)
            {
                if (fire != null)
                    StartCoroutine(HitAfter(fire, damage, waterVFX.HitDelay(fire.transform.position)));
            }
        }
        else
        {
            foreach (Fire fire in targets)
            {
                if (fire != null)
                    fire.ApplyBurst(damage);
            }
        }
    }

    // Api baru terkena saat air tiba di posisinya
    private IEnumerator HitAfter(Fire fire, float damage, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (fire != null)
            fire.ApplyBurst(damage);
    }
}