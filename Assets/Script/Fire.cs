using System;
using System.Collections.Generic;
using UnityEngine;

public enum FireSize { Small, Medium, Boss }

public class Fire : MonoBehaviour
{
    private static readonly List<Fire> active = new List<Fire>();

    // Public (read-only): dibaca GameManager dan BurstController
    public static IReadOnlyList<Fire> Active => active;

    [Header("Stats")]
    [SerializeField] private FireSize size = FireSize.Small;
    [SerializeField] private float maxHP = 20f;

    [Header("Forest Impact")]
    [SerializeField] private float burnRate = 0.3f;        // % hutan terbakar per detik
    [SerializeField] private float forestRecovery = 0.5f;  // % hutan pulih saat api padam

    private float hp;
    private bool isDead;

    // Public: dibaca GameManager
    public float BurnRate => burnRate;

    // Public (read-only): dibaca BossHealthBar dan FireVFX
    public FireSize Size => size;
    public float HP01 => Mathf.Clamp01(hp / maxHP);

    // Public: di-subscribe WaveSpawner
    public event Action<Fire> Died;

    // Public: di-subscribe FireVFX (flash saat kena air)
    public event Action<float> Damaged;

    private void Awake()
    {
        hp = maxHP;
    }

    private void OnEnable()
    {
        active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    // Public: dipanggil WaterCannon
    public void TakeDamage(float amount)
    {
        if (isDead) return;

        hp -= amount;
        Damaged?.Invoke(amount);
        if (hp <= 0f) Die();
    }

    // Public: dipanggil BurstController
    public void ApplyBurst(float damageToLargeFires)
    {
        if (size == FireSize.Small)
            Die();
        else
            TakeDamage(damageToLargeFires);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Died?.Invoke(this);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayFireExtinguished(size == FireSize.Boss);

        if (GameManager.Instance != null)
        {
            float recovery = forestRecovery;
            if (UpgradeManager.Instance != null)
                recovery *= UpgradeManager.Instance.RecoveryMultiplier;

            GameManager.Instance.ReduceBurn(recovery);
        }

        Destroy(gameObject);
    }
}