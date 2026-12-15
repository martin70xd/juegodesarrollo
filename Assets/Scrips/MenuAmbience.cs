using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Le da vida al menú: fundido de entrada, zoom lento del fondo,
/// la moneda flotando, el brillo del título y polvo digital subiendo.
/// No necesita configuración: si un campo está vacío simplemente se ignora.
/// </summary>
public class MenuAmbience : MonoBehaviour
{
    [Header("Fundido de entrada")]
    public CanvasGroup rootGroup;
    public CanvasGroup[] staggerGroups;
    public float fadeDuration = 0.45f;
    public float staggerDelay = 0.11f;
    public float staggerDuration = 0.35f;

    [Header("Fondo")]
    public RectTransform background;
    public float zoomBase = 1.06f;
    public float zoomAmount = 0.035f;
    public float zoomSpeed = 0.035f;
    public float panAmplitude = 16f;
    public float panSpeed = 0.045f;

    [Header("Moneda")]
    public RectTransform coin;
    public float coinBob = 12f;
    public float coinBobSpeed = 0.45f;
    public float coinSway = 5f;
    public float coinSwaySpeed = 0.3f;

    [Header("Título")]
    public TextMeshProUGUI title;
    public Color titleGlow = new Color(0.25f, 1f, 0.72f, 0.55f);
    public float glowPulseSpeed = 0.35f;
    [Range(0f, 1f)] public float glowPulseAmount = 0.45f;
    public float titlePunch = 1.06f;

    [Header("Polvo digital")]
    public RectTransform dustRoot;
    public Sprite dustSprite;
    public int dustCount = 40;
    public Color[] dustColors =
    {
        new Color(0.31f, 1f, 0.72f, 0.5f),
        new Color(1f, 0.24f, 0.85f, 0.4f),
        new Color(0.70f, 0.95f, 1f, 0.35f),
    };
    public Vector2 dustSpeedRange = new Vector2(16f, 56f);
    public Vector2 dustSizeRange = new Vector2(2f, 5f);

    private Material titleMaterial;
    private Color titleGlowBase;
    private Vector2 coinStart;
    private Vector3 titleStartScale = Vector3.one;
    private float intro;
    private float elapsed;
    private readonly List<Dust> dusts = new List<Dust>();

    private class Dust
    {
        public RectTransform rect;
        public Image image;
        public float speed;
        public float swayAmplitude;
        public float swaySpeed;
        public float phase;
        public float baseX;
    }

    private void Start()
    {
        if (rootGroup != null) rootGroup.alpha = 0f;
        if (staggerGroups != null)
            foreach (CanvasGroup group in staggerGroups)
                if (group != null) group.alpha = 0f;

        if (coin != null) coinStart = coin.anchoredPosition;
        if (title != null) titleStartScale = title.rectTransform.localScale;

        if (title != null)
        {
            titleMaterial = title.fontMaterial;
            if (titleMaterial != null && titleMaterial.HasProperty("_UnderlayColor"))
            {
                titleMaterial.SetColor("_UnderlayColor", titleGlow);
                titleGlowBase = titleGlow;
            }
            else
            {
                titleMaterial = null;
            }
        }

        SpawnDust();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        intro += dt;

        AnimateIntro();
        AnimateBackground();
        AnimateCoin();
        AnimateTitle();
        AnimateDust(dt);
    }

    private void AnimateIntro()
    {
        if (rootGroup != null)
            rootGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(intro / Mathf.Max(0.01f, fadeDuration)));

        if (staggerGroups == null) return;
        for (int i = 0; i < staggerGroups.Length; i++)
        {
            CanvasGroup group = staggerGroups[i];
            if (group == null) continue;
            float start = fadeDuration * 0.6f + i * staggerDelay;
            float k = Mathf.Clamp01((intro - start) / Mathf.Max(0.01f, staggerDuration));
            group.alpha = Mathf.SmoothStep(0f, 1f, k);
        }
    }

    private void AnimateBackground()
    {
        if (background == null) return;
        float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI * 2f * zoomSpeed);
        float scale = zoomBase + zoomAmount * wave;
        background.localScale = new Vector3(scale, scale, 1f);
        background.anchoredPosition = new Vector2(
            Mathf.Sin(elapsed * Mathf.PI * 2f * panSpeed) * panAmplitude,
            0f);
    }

    private void AnimateCoin()
    {
        if (coin == null) return;
        coin.anchoredPosition = coinStart + new Vector2(
            Mathf.Sin(elapsed * Mathf.PI * 2f * coinSwaySpeed) * coinSway,
            Mathf.Sin(elapsed * Mathf.PI * 2f * coinBobSpeed) * coinBob);
    }

    private void AnimateTitle()
    {
        if (title == null) return;

        // Pequeño golpe de entrada con rebote
        float punch = Mathf.Clamp01((intro - 0.08f) / 0.55f);
        float overshoot = 1f + (titlePunch - 1f) * Mathf.Sin(punch * Mathf.PI);
        float baseScale = Mathf.LerpUnclamped(0.92f, 1f, EaseOutBack(punch)) * overshoot;
        title.rectTransform.localScale = titleStartScale * baseScale;

        // Pulso del brillo neón
        if (titleMaterial != null)
        {
            float pulse = 1f + glowPulseAmount * Mathf.Sin(elapsed * Mathf.PI * 2f * glowPulseSpeed);
            titleMaterial.SetColor("_UnderlayColor", new Color(
                titleGlowBase.r, titleGlowBase.g, titleGlowBase.b,
                Mathf.Clamp01(titleGlowBase.a * pulse)));
        }
    }

    private void AnimateDust(float dt)
    {
        if (dusts.Count == 0) return;
        float halfHeight = dustRoot.rect.height * 0.5f;
        float halfWidth = dustRoot.rect.width * 0.5f;

        foreach (Dust dust in dusts)
        {
            Vector2 pos = dust.rect.anchoredPosition;
            pos.y += dust.speed * dt;
            pos.x = dust.baseX + Mathf.Sin(elapsed * dust.swaySpeed + dust.phase) * dust.swayAmplitude;

            if (pos.y > halfHeight + 12f)
            {
                pos.y = -halfHeight - 12f;
                pos.x = Random.Range(-halfWidth, halfWidth);
                dust.baseX = pos.x;
            }

            dust.rect.anchoredPosition = pos;
        }
    }

    private void SpawnDust()
    {
        if (dustRoot == null || dustSprite == null || dustCount <= 0) return;

        // Esperamos a que el layout tenga tamaño real
        Canvas.ForceUpdateCanvases();

        float halfWidth = dustRoot.rect.width * 0.5f;
        float halfHeight = dustRoot.rect.height * 0.5f;
        if (halfWidth < 1f) halfWidth = 960f;
        if (halfHeight < 1f) halfHeight = 540f;

        for (int i = 0; i < dustCount; i++)
        {
            GameObject go = new GameObject("Dust", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(dustRoot, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            float size = Random.Range(dustSizeRange.x, dustSizeRange.y);
            rect.sizeDelta = new Vector2(size, size);

            float x = Random.Range(-halfWidth, halfWidth);
            float y = Random.Range(-halfHeight, halfHeight);
            rect.anchoredPosition = new Vector2(x, y);

            Image image = go.GetComponent<Image>();
            image.sprite = dustSprite;
            image.raycastTarget = false;
            image.color = dustColors.Length > 0
                ? dustColors[Random.Range(0, dustColors.Length)]
                : new Color(1f, 1f, 1f, 0.4f);
            Color c = image.color;
            c.a *= Random.Range(0.5f, 1f);
            image.color = c;

            dusts.Add(new Dust
            {
                rect = rect,
                image = image,
                speed = Random.Range(dustSpeedRange.x, dustSpeedRange.y),
                swayAmplitude = Random.Range(4f, 26f),
                swaySpeed = Random.Range(0.15f, 0.5f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                baseX = x
            });
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
