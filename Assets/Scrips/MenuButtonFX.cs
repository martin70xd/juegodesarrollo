using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Efectos de un botón del menú: se ilumina, crece un poco y muestra una
/// línea neón debajo cuando pasas el mouse o lo seleccionas con teclado.
/// </summary>
[RequireComponent(typeof(Button))]
public class MenuButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Referencias")]
    public Image frame;
    public TextMeshProUGUI label;
    public Image underline;

    [Header("Color")]
    public Color accent = new Color(0.31f, 1f, 0.72f);
    public Color labelIdle = new Color(0.72f, 0.95f, 0.90f);
    public Color labelHover = Color.white;
    [Range(0f, 1f)] public float frameIdle = 0.55f;
    [Range(1f, 2f)] public float frameHover = 1.25f;

    [Header("Movimiento")]
    public float hoverScale = 1.045f;
    public float pressScale = 0.975f;
    public float speed = 10f;
    [Range(0f, 1f)] public float underlineFill = 0.78f;

    private Button button;
    private Vector3 baseScale = Vector3.one;
    private bool hovered;
    private bool pressed;
    private float underlineTarget;
    private float underlineWidth;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        if (underline != null) underlineWidth = underline.rectTransform.sizeDelta.x;
    }

    public void SetPrimary(bool primary)
    {
        frameIdle = primary ? 0.85f : 0.55f;
        frameHover = primary ? 1.25f : 1.05f;
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hovered) AudioManager.Instancia?.SonarHover();
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        AudioManager.Instancia?.SonarClick();
    }
    public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    public void OnSelect(BaseEventData eventData) { hovered = true; }
    public void OnDeselect(BaseEventData eventData) { hovered = false; }

    private void Update()
    {
        if (button != null && !button.interactable) return;

        float dt = Time.unscaledDeltaTime * speed;

        // Color del marco
        if (frame != null)
        {
            float mul = hovered ? frameHover : frameIdle;
            Color target = new Color(accent.r * mul, accent.g * mul, accent.b * mul, 1f);
            frame.color = Color.Lerp(frame.color, target, dt);
        }

        // Color del texto
        if (label != null)
            label.color = Color.Lerp(label.color, hovered ? labelHover : labelIdle, dt);

        // Escala
        Vector3 scale = baseScale * (pressed ? pressScale : (hovered ? hoverScale : 1f));
        transform.localScale = Vector3.Lerp(transform.localScale, scale, dt);

        // Línea inferior
        if (underline != null)
        {
            RectTransform rect = underline.rectTransform;
            float full = ((RectTransform)transform).rect.width * underlineFill;
            underlineTarget = hovered ? full : 0f;
            underlineWidth = Mathf.Lerp(underlineWidth, underlineTarget, dt);
            rect.sizeDelta = new Vector2(underlineWidth, rect.sizeDelta.y);
        }
    }
}
