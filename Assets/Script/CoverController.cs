using UnityEngine;

public class CoverController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaterCannon cannon;
    [SerializeField] private Animator animator;

    // Public (read-only): dibaca HeatWaveManager
    public bool IsInCover => !cannon.IsSpraying;

    private static readonly int IsSprayingHash = Animator.StringToHash("IsSpraying");

    private void Update()
    {
        animator.SetBool(IsSprayingHash, cannon.IsSpraying);
    }
}