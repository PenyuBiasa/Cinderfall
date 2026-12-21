using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeSelectionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaveSpawner spawner;
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private GameObject panel;
    [SerializeField] private UpgradeCardUI[] cards;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private RectTransform cardContainer; // yang diguncang
    [SerializeField] private UpgradeFx fx;

    [Header("Rarity Colors")]
    [SerializeField] private Color commonColor = new Color(0.35f, 0.8f, 0.4f);
    [SerializeField] private Color uncommonColor = new Color(0.3f, 0.6f, 1f);
    [SerializeField] private Color rareColor = new Color(0.65f, 0.4f, 0.95f);
    [SerializeField] private Color epicColor = new Color(1f, 0.5f, 0.15f);

    [Header("Feel")]
    [SerializeField] private bool holdToClaim = true; // Rare/Epic harus ditahan

    private AudioSource audioSource, riserSource, humSource;
    private AudioClip riser, boom;
    private RectTransform backLayer;
    private Image dimmer;
    private float dimTarget;
    private readonly AudioClip[] chimes = new AudioClip[4];
    private AudioClip tick;
    private Vector2 containerHome;
    private Coroutine shake;

    // Public (read-only): dibaca WaveSpawner
    public bool IsSelecting { get; private set; }

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.ignoreListenerPause = true;
        riserSource = NewSource();
        humSource = NewSource();
        humSource.loop = true;
        humSource.clip = Hum();
        riser = Riser(1.1f);
        boom = Boom(1.2f);

        // Layer di belakang semua kartu: untuk menggelapkan layar dan sinar Rare/Epic
        var layer = new GameObject("BackLayer", typeof(RectTransform), typeof(LayoutElement));
        layer.GetComponent<LayoutElement>().ignoreLayout = true;
        backLayer = (RectTransform)layer.transform;
        backLayer.SetParent(cardContainer.parent, false);
        backLayer.SetSiblingIndex(cardContainer.GetSiblingIndex());
        backLayer.anchorMin = Vector2.zero;
        backLayer.anchorMax = Vector2.one;
        backLayer.offsetMin = backLayer.offsetMax = Vector2.zero;

        dimmer = UpgradeFx.NewImage("Dimmer", backLayer, null, Color.clear);
        dimmer.rectTransform.anchorMin = Vector2.zero;
        dimmer.rectTransform.anchorMax = Vector2.one;
        dimmer.rectTransform.offsetMin = new Vector2(-4000f, -4000f);
        dimmer.rectTransform.offsetMax = new Vector2(4000f, 4000f);

        tick = Synth(0.05f, 880f);
        chimes[0] = Synth(0.25f, 523f, 659f);
        chimes[1] = Synth(0.35f, 523f, 659f, 784f);
        chimes[2] = Synth(0.6f, 523f, 659f, 784f, 1047f);
        chimes[3] = Synth(1f, 392f, 523f, 659f, 784f, 1047f, 1319f);

        containerHome = cardContainer.anchoredPosition;
        foreach (var card in cards)
        {
            card.Hovered += OnHovered;
            card.Unhovered += OnUnhovered;
        }
    }

    private AudioSource NewSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
        return source;
    }

    private void Update()
    {
        if (!IsSelecting) return;

        float hold = 0f;
        foreach (var card in cards)
            if (card.gameObject.activeSelf) hold = Mathf.Max(hold, card.HoldProgress);

        // Dengung yang makin tinggi selama kartu ditahan
        if (hold > 0f && !humSource.isPlaying) humSource.Play();
        else if (hold <= 0f && humSource.isPlaying) humSource.Stop();
        humSource.pitch = 1f + hold * 2f;
        humSource.volume = hold * 0.5f;

        Color c = dimmer.color;
        c.a = Mathf.Lerp(c.a, Mathf.Max(dimTarget, hold * 0.7f), 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        dimmer.color = c;
    }

    private void OnEnable() => spawner.WaveCompleted += OnWaveCompleted;
    private void OnDisable() => spawner.WaveCompleted -= OnWaveCompleted;
    private void Start() => panel.SetActive(false);

    private void OnWaveCompleted(int wave)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        List<UpgradeData> choices = upgrades.GetChoices();
        if (choices.Count == 0) return;

        IsSelecting = true;
        Time.timeScale = 0f;
        Cursor.visible = true;
        panel.SetActive(true);
        fx.Clear();
        dimTarget = 0.35f;
        dimmer.color = Color.clear;

        var shown = new List<UpgradeCardUI>();
        for (int i = 0; i < cards.Length; i++)
        {
            bool hasChoice = i < choices.Count;
            cards[i].gameObject.SetActive(hasChoice);
            if (!hasChoice) continue;

            UpgradeData choice = choices[i];
            cards[i].Setup(choice, upgrades.GetStack(choice.Type), ColorOf(choice.Rarity), fx, backLayer, OnPicked);
            cards[i].HoldToClaim = holdToClaim;
            cards[i].SetInteractable(false);
            shown.Add(cards[i]);
        }

        StartCoroutine(Intro(shown));
    }

    private IEnumerator Intro(List<UpgradeCardUI> shown)
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            panelGroup.alpha = t / 0.25f;
            yield return null;
        }
        panelGroup.alpha = 1f;

        // Rarity rendah dibuka dulu, Epic jadi klimaks
        var order = new List<UpgradeCardUI>(shown);
        order.Sort((a, b) => a.Tier.CompareTo(b.Tier));

        // Kartu biasa muncul berurutan cepat, Rare/Epic ditunggu satu per satu
        foreach (var card in order)
        {
            if (card.Tier >= 2)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                yield return RevealOne(card);
            }
            else
            {
                StartCoroutine(RevealOne(card));
                yield return new WaitForSecondsRealtime(0.15f);
            }
        }
        yield return new WaitForSecondsRealtime(0.4f);

        // Baru bisa memilih setelah semua terbuka, supaya Epic tidak terlewat
        foreach (var card in shown) card.SetInteractable(true);
    }

    private IEnumerator RevealOne(UpgradeCardUI card)
    {
        Coroutine reveal = StartCoroutine(card.Reveal());
        if (card.Tier >= 2)
        {
            yield return new WaitForSecondsRealtime(card.ChargeDelay);
            dimTarget = card.Tier == 3 ? 0.8f : 0.55f;
            riserSource.pitch = riser.length / card.ChargeTime;
            riserSource.PlayOneShot(riser, 0.6f);
        }
        yield return reveal;

        audioSource.PlayOneShot(chimes[card.Tier], 0.5f);
        if (card.Tier >= 2)
        {
            audioSource.PlayOneShot(boom, card.Tier == 3 ? 0.8f : 0.4f);
            Shake(card.Tier == 3 ? 24f : 10f, card.Tier == 3 ? 0.45f : 0.25f);
            dimTarget = 0.45f;
        }
    }

    private void OnHovered(UpgradeCardUI card)
    {
        foreach (var other in cards) other.Dimmed = other != card;
        audioSource.pitch = 1f + card.Tier * 0.15f;
        audioSource.PlayOneShot(tick, 0.3f);
        audioSource.pitch = 1f;
    }

    private void OnUnhovered(UpgradeCardUI card)
    {
        foreach (var other in cards) other.Dimmed = false;
    }

    private void OnPicked(UpgradeCardUI picked, UpgradeData chosen)
    {
        // Kunci semua input supaya tidak bisa memilih dua kali
        StopAllCoroutines();
        shake = null;
        humSource.Stop();
        riserSource.Stop();
        foreach (var card in cards)
        {
            card.StopAllCoroutines();
            card.SetInteractable(false);
        }
        StartCoroutine(Outro(picked, chosen));
    }

    private IEnumerator Outro(UpgradeCardUI picked, UpgradeData chosen)
    {
        audioSource.PlayOneShot(tick);
        foreach (var card in cards)
            if (card != picked && card.gameObject.activeSelf) StartCoroutine(card.Dismiss());

        dimTarget = picked.Tier >= 2 ? 0.85f : 0.5f;
        if (picked.Tier >= 2)
        {
            riserSource.pitch = riser.length / (picked.Tier == 3 ? 1.05f : 0.75f);
            riserSource.PlayOneShot(riser, 0.7f);
        }

        yield return picked.Celebrate(cardContainer.TransformPoint(cardContainer.rect.center), () =>
        {
            riserSource.Stop();
            audioSource.PlayOneShot(chimes[picked.Tier]);
            if (picked.Tier >= 2) audioSource.PlayOneShot(boom, picked.Tier == 3 ? 1f : 0.6f);
            if (picked.Tier >= 1) Shake(picked.Tier * 14f, 0.25f + picked.Tier * 0.12f);
        });

        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
        {
            panelGroup.alpha = 1f - t / 0.2f;
            yield return null;
        }

        upgrades.Apply(chosen);
        fx.Clear();
        cardContainer.anchoredPosition = containerHome;
        panel.SetActive(false);
        IsSelecting = false;
        Time.timeScale = 1f;
        Cursor.visible = false;
    }

    private void Shake(float strength, float duration)
    {
        if (shake != null) StopCoroutine(shake);
        shake = StartCoroutine(ShakeRoutine(strength, duration));
    }

    private IEnumerator ShakeRoutine(float strength, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            cardContainer.anchoredPosition = containerHome + Random.insideUnitCircle * (strength * (1f - t / duration));
            yield return null;
        }
        cardContainer.anchoredPosition = containerHome;
    }

    // Nada naik + desis, untuk membangun ketegangan
    private static AudioClip Riser(float duration)
    {
        var data = new float[(int)(44100 * duration)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float k = i / (float)data.Length;
            phase += 2f * Mathf.PI * Mathf.Lerp(120f, 900f, k * k) / 44100f;
            float fade = Mathf.Min(1f, (data.Length - i) / 500f);
            data[i] = (Mathf.Sin(phase) * 0.25f + Random.Range(-0.12f, 0.12f) * k) * k * fade;
        }
        return ToClip("riser", data);
    }

    // Dentuman bass untuk momen ledakan
    private static AudioClip Boom(float duration)
    {
        var data = new float[(int)(44100 * duration)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / 44100f;
            phase += 2f * Mathf.PI * (40f + 100f * Mathf.Exp(-t * 12f)) / 44100f;
            float fade = Mathf.Min(1f, (data.Length - i) / 500f);
            data[i] = (Mathf.Sin(phase) * 0.7f * Mathf.Exp(-t * 4f)
                       + Random.Range(-0.3f, 0.3f) * Mathf.Exp(-t * 25f)) * fade;
        }
        return ToClip("boom", data);
    }

    // Loop 1 detik (frekuensi bulat, jadi sambungannya mulus)
    private static AudioClip Hum()
    {
        var data = new float[44100];
        for (int i = 0; i < data.Length; i++)
        {
            float a = 2f * Mathf.PI * i / 44100f;
            data[i] = Mathf.Sin(a * 110f) * 0.3f + Mathf.Sin(a * 220f) * 0.12f + Mathf.Sin(a * 331f) * 0.08f;
        }
        return ToClip("hum", data);
    }

    private static AudioClip ToClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Arpeggio sederhana sebagai pengganti file audio
    private static AudioClip Synth(float duration, params float[] notes)
    {
        const int rate = 44100;
        var data = new float[(int)(rate * duration)];
        float step = duration * 0.5f / notes.Length;

        for (int n = 0; n < notes.Length; n++)
        {
            int start = (int)(n * step * rate);
            for (int i = start; i < data.Length; i++)
            {
                float t = (i - start) / (float)rate;
                float envelope = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 5f / duration);
                float fade = Mathf.Min(1f, (data.Length - i) / 500f);
                data[i] += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * envelope * fade * 0.22f;
            }
        }

        var clip = AudioClip.Create("chime", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private Color ColorOf(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Common: return commonColor;
            case UpgradeRarity.Uncommon: return uncommonColor;
            case UpgradeRarity.Rare: return rareColor;
            default: return epicColor;
        }
    }
}