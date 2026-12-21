using Cinemachine;
using UnityEngine;

public class CameraShakeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineVirtualCamera vcam;
    [SerializeField] private WaterCannon cannon;
    [SerializeField] private HeatWaveManager heatWave;

    [Header("Idle")]
    [SerializeField] private float idleAmplitude = 0.3f;
    [SerializeField] private float idleFrequency = 0.5f;

    [Header("Spraying")]
    [SerializeField] private float sprayAmplitude = 0.8f;
    [SerializeField] private float sprayFrequency = 1.8f;

    [Header("Heat Wave - Warning")]
    [SerializeField] private float warningAmplitude = 1.5f;
    [SerializeField] private float warningFrequency = 2.5f;

    [Header("Heat Wave - Impact")]
    [SerializeField] private float impactAmplitude = 3f;
    [SerializeField] private float impactFrequency = 4f;

    [Header("Smoothing")]
    [SerializeField] private float blendSpeed = 6f;

    private CinemachineBasicMultiChannelPerlin noise;

    private void Awake()
    {
        noise = vcam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
    }

    private void Update()
    {
        float targetAmp = idleAmplitude;
        float targetFreq = idleFrequency;

        bool paused = Time.timeScale == 0f;
        bool gameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;

        if (!paused && !gameOver)
        {
            if (heatWave != null && heatWave.Phase == HeatWaveManager.HeatPhase.Impact)
            {
                targetAmp = impactAmplitude;
                targetFreq = impactFrequency;
            }
            else if (heatWave != null && heatWave.Phase == HeatWaveManager.HeatPhase.Warning)
            {
                targetAmp = warningAmplitude;
                targetFreq = warningFrequency;
            }
            else if (cannon != null && cannon.IsSpraying)
            {
                targetAmp = sprayAmplitude;
                targetFreq = sprayFrequency;
            }
        }

        float t = blendSpeed * Time.unscaledDeltaTime;
        noise.m_AmplitudeGain = Mathf.Lerp(noise.m_AmplitudeGain, targetAmp, t);
        noise.m_FrequencyGain = Mathf.Lerp(noise.m_FrequencyGain, targetFreq, t);
    }
}