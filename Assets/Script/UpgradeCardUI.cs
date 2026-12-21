using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pasang di root kartu (ikut Layout Group). Seluruh tampilan ada di child "visual".
public class UpgradeCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
                             IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button button;
    [SerializeField] private RectTransform visual;
    [SerializeField] private Image accent;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text stackText;

    private const float RiseTime = 0.28f;

    private UpgradeData current;
    private Action<UpgradeCardUI, UpgradeData> onPicked;
    private UpgradeFx fx;
    private CanvasGroup group;
    private Image glow, back, emblem, rays, holdBar;
    private RectTransform shine;
    private string stackLabel;

    // Diatur oleh animasi, digabung dengan hover di LateUpdate
    private Vector2 offset;
    private float scale = 1f, flip, roll, hover, emberTimer, dim, press, raysStrength;
    private Vector2 tilt, pointerTilt;
    private bool hovered, interactable, holding;
    private int pointerUpFrame = -1;

    public int Tier { get; private set; }
    public Color RarityColor { get; private set; }
    public UpgradeData Data => current;
    public Vector3 Center => visual.TransformPoint(visual.rect.center);
    public float ChargeTime => Tier == 3 ? 1.1f : Tier == 2 ? 0.45f : 0f;
    public float ChargeDelay => RiseTime;
    public float HoldProgress { get; private set; }
    public bool HoldToClaim { get; set; }
    public bool Dimmed { get; set; }
    private bool NeedsHold => HoldToClaim && Tier >= 2;
    public event Action<UpgradeCardUI> Hovered;
    public event Action<UpgradeCardUI> Unhovered;

    private void Awake()
    {
        button.onClick.AddListener(OnClicked);
        button.transition = Selectable.Transition.None;

        group = visual.gameObject.AddComponent<CanvasGroup>();

        // Glow di belakang visual
        glow = UpgradeFx.NewImage("Glow", transform, UpgradeFx.Glow, Color.clear);
        glow.transform.SetAsFirstSibling();
        Stretch(glow.rectTransform, -110f);

        // Kilau yang menyapu kartu, dipotong oleh mask
        var mask = UpgradeFx.NewImage("ShineMask", visual, null, Color.white);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Stretch(mask.rectTransform, 0f);

        shine = UpgradeFx.NewImage("Shine", mask.transform, UpgradeFx.Band, new Color(1f, 1f, 1f, 0.35f)).rectTransform;
        shine.sizeDelta = new Vector2(120f, 1200f);
        shine.localEulerAngles = new Vector3(0f, 0f, -25f);

        // Bar "tahan untuk klaim" di bagian bawah kartu
        holdBar = UpgradeFx.NewImage("HoldBar", visual, null, Color.white);
        var h = holdBar.rectTransform;
        h.anchorMin = Vector2.zero;
        h.anchorMax = new Vector2(0f, 0f);
        h.pivot = new Vector2(0.5f, 0f);
        h.offsetMin = Vector2.zero;
        h.offsetMax = new Vector2(0f, 16f);

        // Sisi belakang kartu, bentuknya mengikuti background "visual"
        var bg = visual.GetComponent<Image>();
        back = UpgradeFx.NewImage("Back", visual, bg != null ? bg.sprite : null, Color.black);
        if (bg != null) back.type = bg.type;
        Stretch(back.rectTransform, 0f);

        emblem = UpgradeFx.NewImage("Emblem", back.transform, UpgradeFx.Star, Color.white);
        emblem.rectTransform.sizeDelta = new Vector2(220f, 220f);
        back.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (rays != null) rays.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (rays != null) Destroy(rays.gameObject);
    }

    // Public: dipanggil UpgradeSelectionUI
    public void Setup(UpgradeData upgrade, int ownedStack, Color rarityColor, UpgradeFx effects,
                      Transform backLayer, Action<UpgradeCardUI, UpgradeData> picked)
    {
        current = upgrade;
        onPicked = picked;
        fx = effects;
        RarityColor = rarityColor;
        Tier = upgrade.Rarity == UpgradeRarity.Epic ? 3
             : upgrade.Rarity == UpgradeRarity.Rare ? 2
             : upgrade.Rarity == UpgradeRarity.Uncommon ? 1 : 0;

        nameText.text = upgrade.DisplayName;
        descriptionText.text = upgrade.Description;
        rarityText.text = upgrade.Rarity.ToString().ToUpper();
        rarityText.color = rarityColor;
        accent.color = rarityColor;
        stackLabel = ownedStack > 0 ? $"Dimiliki x{ownedStack}" : "BARU";
        stackText.text = stackLabel;
        icon.gameObject.SetActive(upgrade.Icon != null);
        icon.sprite = upgrade.Icon;

        if (rays == null)
        {
            rays = UpgradeFx.NewImage("Rays", backLayer, UpgradeFx.Rays, Color.clear);
            rays.rectTransform.sizeDelta = new Vector2(900f, 900f);
        }
        rays.gameObject.SetActive(Tier >= 2);
        rays.color = Color.clear;

        StopAllCoroutines();
        hovered = interactable = holding = Dimmed = false;
        hover = roll = dim = press = raysStrength = HoldProgress = 0f;
        tilt = pointerTilt = offset = Vector2.zero;
        scale = 1f;
        flip = 0f;
        group.alpha = 0f;
        glow.color = Color.clear;
        back.gameObject.SetActive(true);
        SetBackColor(Tier >= 2 ? Color.gray : rarityColor);
    }

    // Kartu muncul tertutup, Rare/Epic "mengisi tenaga", lalu berbalik
    public IEnumerator Reveal()
    {
        yield return Tween(RiseTime, k =>
        {
            group.alpha = k;
            offset = Vector2.up * Mathf.LerpUnclamped(-500f, 0f, OutBack(k));
        });

        if (Tier >= 2)
        {
            float charge = ChargeTime;
            fx.Implode(Center, RarityColor, Tier == 3 ? 50 : 20, 550f, charge);
            yield return Tween(charge, k =>
            {
                // Warna asli baru "bocor" sedikit demi sedikit
                SetBackColor(Color.Lerp(Color.gray, RarityColor, k * k));
                roll = Mathf.Sin(k * k * charge * 60f) * k * 6f;
                scale = 1f + 0.15f * k;
                raysStrength = k * 0.6f;
                SetGlow(k);
            });
            roll = 0f;
        }

        float from = scale;
        yield return Tween(0.1f, k => flip = 90f * k);
        back.gameObject.SetActive(false);

        if (Tier >= 2)
        {
            raysStrength = 1f;
            fx.Flash(RarityColor, Tier == 3 ? 0.55f : 0.25f);
            fx.Shockwave(Center, RarityColor, Tier == 3 ? 1100f : 650f);
            fx.Burst(Center, RarityColor, Tier == 3 ? 60 : 24, Tier == 3 ? 1600f : 900f);
        }

        yield return Tween(0.3f, k =>
        {
            flip = Mathf.LerpUnclamped(-90f, 0f, OutBack(k));
            scale = Mathf.Lerp(from, 1f, k);
        });
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        button.interactable = value;
        if (!value)
        {
            hovered = holding = Dimmed = false;
            HoldProgress = 0f;
            SetHoldBar(0f);
            stackText.text = stackLabel;
        }
    }

    public IEnumerator Dismiss()
    {
        float startRoll = UnityEngine.Random.Range(-25f, 25f);
        float startAlpha = group.alpha;
        float startRays = raysStrength;
        yield return Tween(0.35f, k =>
        {
            offset = Vector2.down * (600f * k * k);
            roll = startRoll * k;
            scale = 1f - 0.3f * k;
            group.alpha = startAlpha * (1f - k);
            raysStrength = startRays * (1f - k);
        });
    }

    // Kartu terpilih terbang ke tengah, menyedot energi, hening sesaat, lalu meledak
    public IEnumerator Celebrate(Vector3 worldTarget, Action onImpact)
    {
        group.alpha = 1f;
        Vector2 target = transform.InverseTransformVector(worldTarget - transform.TransformPoint(((RectTransform)transform).rect.center));

        yield return Tween(0.3f, k =>
        {
            float e = 1f - Mathf.Pow(1f - k, 3f);
            offset = target * e;
            scale = Mathf.Lerp(1.08f, 1.2f, e);
        });

        float wind = Tier == 3 ? 0.75f : Tier == 2 ? 0.45f : 0.2f;
        if (Tier >= 2) fx.Implode(Center, RarityColor, Tier * 25, 700f, wind);
        yield return Tween(wind, k =>
        {
            scale = 1.2f - 0.2f * k;
            roll = Mathf.Sin(k * k * wind * 90f) * k * (1f + Tier * 2f);
            SetGlow(1f);
        });
        roll = 0f;

        // Jeda hening sebelum ledakan bikin pukulannya terasa lebih keras
        if (Tier >= 2) yield return new WaitForSecondsRealtime(0.12f);

        onImpact?.Invoke();
        raysStrength = Tier >= 2 ? 1.5f : 0f;
        fx.Flash(Tier >= 2 ? RarityColor : Color.white, 0.25f + Tier * 0.18f);
        fx.Shockwave(Center, RarityColor, 600f + Tier * 300f);
        fx.Burst(Center, RarityColor, 20 + Tier * 30, 900f + Tier * 350f);
        if (Tier >= 2) fx.SlowMo(0.3f, 0.2f);
        if (Tier == 3)
        {
            fx.Shockwave(Center, Color.white, 2200f);
            fx.Confetti(RarityColor, 120);
            fx.Banner("EPIC!", RarityColor, nameText.font);
        }
        else if (Tier == 2) fx.Banner("RARE!", RarityColor, nameText.font);

        yield return Tween(0.25f, k => scale = Mathf.LerpUnclamped(1f, 1.35f, OutBack(k)));
        yield return new WaitForSecondsRealtime(Tier == 3 ? 1.1f : Tier == 2 ? 0.6f : 0.25f);
        float endRays = raysStrength;
        yield return Tween(0.2f, k =>
        {
            scale = 1.35f + 0.2f * k;
            group.alpha = 1f - k;
            raysStrength = endRays * (1f - k);
        });
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float time = Time.unscaledTime;
        float smooth = 1f - Mathf.Exp(-14f * dt);

        hover = Mathf.Lerp(hover, hovered ? 1f : 0f, smooth);
        dim = Mathf.Lerp(dim, Dimmed ? 1f : 0f, smooth);
        press = Mathf.Lerp(press, holding ? 1f : 0f, smooth);
        tilt = Vector2.Lerp(tilt, hovered ? pointerTilt : Vector2.zero, smooth);

        if (interactable && NeedsHold)
        {
            float holdTime = Tier == 3 ? 0.9f : 0.5f;
            HoldProgress = Mathf.Clamp01(HoldProgress + (holding ? dt / holdTime : -dt * 3f));
            SetHoldBar(HoldProgress);
            stackText.text = hovered ? "TAHAN untuk klaim" : stackLabel;
            if (HoldProgress >= 1f)
            {
                holding = false;
                onPicked?.Invoke(this, current);
            }
        }

        float shakeAmount = interactable ? HoldProgress : 0f;
        Vector2 jitter = UnityEngine.Random.insideUnitCircle * (shakeAmount * (Tier == 3 ? 9f : 5f));
        float bob = interactable ? Mathf.Sin(time * 2f + transform.GetSiblingIndex()) * 6f : 0f;

        visual.anchoredPosition = offset + jitter + Vector2.up * (bob + hover * 30f);
        visual.localScale = Vector3.one * (scale * (1f + hover * (0.08f + Tier * 0.015f)
                            - dim * 0.07f - press * 0.05f + shakeAmount * 0.14f));
        visual.localRotation = Quaternion.Euler(tilt.y * 12f, flip - tilt.x * 12f, roll);

        // Kilau: Common/Uncommon hanya saat hover, Rare/Epic berkala
        bool shining = hovered || Tier >= 2;
        shine.gameObject.SetActive(shining);
        float cycle = Mathf.Repeat(time * (hovered ? 1.1f : 0.45f), 1f);
        shine.anchoredPosition = new Vector2(Mathf.Lerp(-500f, 500f, cycle * 1.6f), 0f);

        // Glow ikut posisi, ukuran, dan transparansi kartu di semua fase
        glow.rectTransform.anchoredPosition = visual.anchoredPosition;
        glow.rectTransform.localScale = visual.localScale;
        glow.canvasRenderer.SetAlpha(group.alpha);

        if (rays != null && Tier >= 2)
        {
            rays.rectTransform.position = Center;
            rays.rectTransform.localEulerAngles = new Vector3(0f, 0f, time * (20f + HoldProgress * 160f));
            rays.rectTransform.localScale = Vector3.one * (0.6f + raysStrength * 0.4f + hover * 0.2f + HoldProgress * 0.4f);
            Color c = RarityColor;
            c.a = Mathf.Clamp01(raysStrength * (Tier == 3 ? 0.6f : 0.3f) + HoldProgress * 0.3f) * (1f - dim * 0.7f);
            rays.color = c;
        }

        if (!interactable) return;

        group.alpha = 1f - dim * 0.45f;
        SetGlow(Mathf.Max(hover, Tier >= 2 ? 0.75f : 0f) * (1f - dim * 0.6f) + HoldProgress);

        emberTimer -= dt;
        if (Tier >= 2 && emberTimer <= 0f)
        {
            emberTimer = (Tier == 3 ? 0.06f : 0.18f) * (hovered ? 0.4f : 1f) * (1f - HoldProgress * 0.7f);
            Rect r = visual.rect;
            var local = new Vector3(UnityEngine.Random.Range(r.xMin, r.xMax), UnityEngine.Random.Range(r.yMin, r.center.y));
            fx.Ember(visual.TransformPoint(local), RarityColor);
        }
    }

    private void SetGlow(float strength)
    {
        Color c = RarityColor;
        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * (Tier == 3 ? 7f : 4f));
        c.a = Mathf.Clamp01(strength * pulse * (0.45f + Tier * 0.18f));
        glow.color = c;
    }

    private void SetBackColor(Color c)
    {
        back.color = Color.Lerp(Color.black, c, 0.35f);
        emblem.color = c;
    }

    private void SetHoldBar(float progress) => holdBar.rectTransform.anchorMax = new Vector2(progress, 0f);

    private static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!interactable) return;
        hovered = true;
        Hovered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData e)
    {
        hovered = holding = false;
        Unhovered?.Invoke(this);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (interactable && e.button == PointerEventData.InputButton.Left) holding = true;
    }

    public void OnPointerUp(PointerEventData e)
    {
        holding = false;
        pointerUpFrame = Time.frameCount;
    }

    public void OnPointerMove(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.enterEventCamera, out Vector2 p)) return;
        p -= rt.rect.center;
        pointerTilt = new Vector2(Mathf.Clamp(p.x / (rt.rect.width * 0.5f), -1f, 1f),
                                  Mathf.Clamp(p.y / (rt.rect.height * 0.5f), -1f, 1f));
    }

    private void OnClicked()
    {
        // Klik mouse pada kartu hold diabaikan. Submit keyboard/gamepad tetap langsung memilih.
        if (NeedsHold && pointerUpFrame == Time.frameCount) return;
        if (interactable) onPicked?.Invoke(this, current);
    }

    private static IEnumerator Tween(float duration, Action<float> step)
    {
        for (float t = 0f; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            step(t / duration);
            yield return null;
        }
        step(1f);
    }

    private static float OutBack(float k)
    {
        k -= 1f;
        return 1f + 2.7f * k * k * k + 1.7f * k * k;
    }
}