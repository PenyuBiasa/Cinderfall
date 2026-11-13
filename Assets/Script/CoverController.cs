using UnityEngine;

public class CoverController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaterCannon cannon;
    [SerializeField] private Transform playerVisual;

    [Header("Visual")]
    [SerializeField] private Vector3 coverOffset = new Vector3(0f, -0.6f, 0f);

    // Public (read-only): dibaca HeatWaveManager
    public bool IsInCover => !cannon.IsSpraying;

    private Vector3 standingPosition;

    private void Awake()
    {
        standingPosition = playerVisual.localPosition;
    }

    private void Update()
    {
        playerVisual.localPosition = IsInCover ? standingPosition + coverOffset : standingPosition;
    }
}