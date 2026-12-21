using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HeatWaveManager : MonoBehaviour
{
    public enum HeatPhase { None, Warning, Impact }
    public HeatPhase Phase { get; private set; } = HeatPhase.None;

    [Header("Timing")]
    [SerializeField] private float minInterval = 8f;
    [SerializeField] private float maxInterval = 15f;
    [SerializeField] private float warningDuration = 2f;

    [Header("Damage")]
    [SerializeField] private int damage = 1;

    [Header("References")]
    [SerializeField] private CoverController cover;
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private Image overlay;
    [SerializeField] private TMP_Text warningText;

    [Header("Visual")]
    [SerializeField] private float flashSpeed = 6f;
    [SerializeField] private float warningMaxAlpha = 0.35f;
    [SerializeField] private float hitAlpha = 0.7f;
    [SerializeField] private float hitFlashDuration = 0.4f;

    private void Start()
    {
        SetOverlayAlpha(0f);
        if (warningText != null) warningText.gameObject.SetActive(false);
        StartCoroutine(HeatWaveLoop());
    }

    private IEnumerator HeatWaveLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            Phase = HeatPhase.Warning;
            yield return StartCoroutine(Warning());

            Phase = HeatPhase.Impact;
            yield return StartCoroutine(Impact());

            Phase = HeatPhase.None;
        }
    }

    private IEnumerator Warning()
    {
        if (warningText != null) warningText.gameObject.SetActive(true);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHeatWarning();
            AudioManager.Instance.PlayHeatWind();
        }

        float t = 0f;
        while (t < warningDuration)
        {
            t += Time.deltaTime;
            float pulse = Mathf.PingPong(t * flashSpeed, 1f);
            SetOverlayAlpha(pulse * warningMaxAlpha);
            yield return null;
        }

        if (warningText != null) warningText.gameObject.SetActive(false);
    }

    private IEnumerator Impact()
    {
        bool hit = !cover.IsInCover;

        if (!hit)
        {
            SetOverlayAlpha(0f);
            yield break;
        }

        // Imun: tahan serangan, nyawa tidak berkurang
        if (upgrades != null && upgrades.TryConsumeHeatImmunity())
        {
            SetOverlayAlpha(0f);
            yield break;
        }

        GameManager.Instance.LoseLife(damage);

        float t = 0f;
        while (t < hitFlashDuration)
        {
            t += Time.deltaTime;
            SetOverlayAlpha(Mathf.Lerp(hitAlpha, 0f, t / hitFlashDuration));
            yield return null;
        }

        SetOverlayAlpha(0f);
    }

    private void SetOverlayAlpha(float alpha)
    {
        Color c = overlay.color;
        c.a = alpha;
        overlay.color = c;
    }
}