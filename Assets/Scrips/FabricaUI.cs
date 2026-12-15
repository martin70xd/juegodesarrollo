using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Fábrica de UI en tiempo de ejecución. Los paneles de pausa y opciones se
/// construyen desde código (con las mismas formas y colores del menú) para no
/// depender de tener la escena armada a mano.
/// </summary>
public static class FabricaUI
{
    public static readonly Color Acento = new Color(0.31f, 1f, 0.72f);
    public static readonly Color AcentoAlt = new Color(1f, 0.24f, 0.85f);
    public static readonly Color TextoPrincipal = new Color(0.90f, 0.99f, 1f);
    public static readonly Color TextoSuave = new Color(0.62f, 0.86f, 0.88f);
    public static readonly Color PanelOscuro = new Color(0.035f, 0.055f, 0.085f, 0.98f);
    public static readonly Color Velo = new Color(0.015f, 0.008f, 0.035f, 0.88f);

    private static Sprite marco;
    private static Sprite punto;
    private static Sprite degradado;
    private static TMP_FontAsset fuente;

    // ---------------------------------------------------------------- recursos

    public static TMP_FontAsset Fuente()
    {
        if (fuente != null) return fuente;

        fuente = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        if (fuente == null && TMP_Settings.defaultFontAsset != null)
            fuente = TMP_Settings.defaultFontAsset;

        return fuente;
    }

    /// Marco con esquinas cortadas (9-slice), igual al de los botones del menú.
    public static Sprite Marco()
    {
        if (marco != null) return marco;

        const int lado = 128;
        const int corte = 9;
        const int borde = 2;

        var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        textura.name = "MarcoNeon";
        var pixeles = new Color32[lado * lado];

        bool Adentro(int x, int y)
        {
            if (x < 0 || y < 0 || x >= lado || y >= lado) return false;
            if (x + y < corte) return false;
            if ((lado - 1 - x) + y < corte) return false;
            if (x + (lado - 1 - y) < corte) return false;
            if ((lado - 1 - x) + (lado - 1 - y) < corte) return false;
            return true;
        }

        Color32 relleno = new Color32(12, 14, 24, 246);
        Color32 contorno = new Color32(255, 255, 255, 255);
        Color32 vacio = new Color32(0, 0, 0, 0);

        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                Color32 color = vacio;

                if (Adentro(x, y))
                {
                    bool esBorde = false;

                    for (int dy = -borde + 1; dy < borde && !esBorde; dy++)
                        for (int dx = -borde + 1; dx < borde && !esBorde; dx++)
                            if (!Adentro(x + dx, y + dy)) esBorde = true;

                    color = esBorde ? contorno : relleno;
                }

                pixeles[y * lado + x] = color;
            }
        }

        textura.SetPixels32(pixeles);
        textura.Apply();

        marco = Sprite.Create(textura, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(30f, 30f, 30f, 30f));
        marco.name = "MarcoNeon";
        return marco;
    }

    /// Punto blanco: sirve de barra, línea y relleno de sliders.
    public static Sprite Punto()
    {
        if (punto != null) return punto;

        var textura = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        textura.name = "Punto";
        var pixeles = new Color32[64];

        for (int i = 0; i < pixeles.Length; i++) pixeles[i] = new Color32(255, 255, 255, 255);

        textura.SetPixels32(pixeles);
        textura.Apply();

        punto = Sprite.Create(textura, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(2f, 2f, 2f, 2f));
        punto.name = "Punto";
        return punto;
    }

    /// Degradado vertical transparente → oscuro, para el fondo de los paneles.
    public static Sprite Degradado()
    {
        if (degradado != null) return degradado;

        const int ancho = 4;
        const int alto = 128;
        var textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        textura.name = "Degradado";
        var pixeles = new Color32[ancho * alto];

        for (int y = 0; y < alto; y++)
        {
            float t = y / (float)(alto - 1);
            float alfa = Mathf.Lerp(0f, 1f, Mathf.SmoothStep(0f, 1f, t));
            var color = new Color(0.02f, 0.005f, 0.05f, alfa * 0.9f);

            for (int x = 0; x < ancho; x++) pixeles[y * ancho + x] = color;
        }

        textura.SetPixels32(pixeles);
        textura.Apply();

        degradado = Sprite.Create(textura, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.zero);
        degradado.name = "Degradado";
        return degradado;
    }

    // ------------------------------------------------------------- primitivas

    public static RectTransform Rect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    public static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static RectTransform Colocar(RectTransform rect, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        return rect;
    }

    public static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, Vector2 posicion,
        Vector2 tamano)
    {
        RectTransform rect = Colocar(Rect(nombre, padre), posicion, tamano);

        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.color = color;
        imagen.raycastTarget = false;

        if (sprite != null && sprite.border != Vector4.zero) imagen.type = Image.Type.Sliced;

        return imagen;
    }

    public static TextMeshProUGUI Texto(string nombre, Transform padre, string contenido, float tamano,
        Color color, Vector2 posicion, Vector2 tamanoRect, TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        RectTransform rect = Colocar(Rect(nombre, padre), posicion, tamanoRect);

        var texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = Fuente();
        texto.text = contenido;
        texto.fontSize = tamano;
        texto.color = color;
        texto.alignment = alineacion;
        texto.raycastTarget = false;
        texto.richText = true;

        return texto;
    }

    /// Botón con marco neón y etiqueta centrada (mismo estilo que el menú).
    public static Button Boton(string nombre, Transform padre, string etiqueta, Vector2 posicion, Vector2 tamano,
        Color acento, float tamanoTexto, UnityAction alHacerClick, bool acentoRelleno = false)
    {
        var imagen = Imagen(nombre, padre, Marco(), acentoRelleno ? acento : Color.white, posicion, tamano);
        imagen.raycastTarget = true;

        var boton = imagen.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        boton.transition = Selectable.Transition.ColorTint;

        var colores = boton.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colores.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colores.selectedColor = Color.white;
        colores.fadeDuration = 0.08f;
        boton.colors = colores;

        var etiquetaTexto = Texto("Label", imagen.transform, etiqueta, tamanoTexto,
            acentoRelleno ? new Color(0.02f, 0.05f, 0.04f) : TextoPrincipal, Vector2.zero, Vector2.zero);
        Estirar(etiquetaTexto.rectTransform);
        etiquetaTexto.fontStyle = FontStyles.Bold;
        etiquetaTexto.characterSpacing = 6f;

        // Sonido de interfaz: hover/selección por componente, click por el evento
        // (antes de la acción, para que suene aunque la acción cierre el panel).
        imagen.gameObject.AddComponent<SonidoBoton>();
        boton.onClick.AddListener(() => AudioManager.Instancia?.SonarClick());

        if (alHacerClick != null) boton.onClick.AddListener(alHacerClick);

        return boton;
    }

    /// Barra deslizante horizontal con relleno de acento.
    public static Slider Barra(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, float valor,
        Color acento, UnityAction<float> alCambiar)
    {
        RectTransform raiz = Colocar(Rect(nombre, padre), posicion, tamano);

        var fondo = Imagen("Fondo", raiz, Punto(), new Color(1f, 1f, 1f, 0.12f), Vector2.zero, tamano);
        Estirar(fondo.rectTransform);
        fondo.rectTransform.sizeDelta = new Vector2(0f, 10f);
        fondo.raycastTarget = true; // para poder hacer clic en cualquier punto de la barra

        RectTransform areaRelleno = Rect("AreaRelleno", raiz);
        areaRelleno.anchorMin = new Vector2(0f, 0.5f);
        areaRelleno.anchorMax = new Vector2(1f, 0.5f);
        areaRelleno.offsetMin = new Vector2(8f, -5f);
        areaRelleno.offsetMax = new Vector2(-8f, 5f);

        var relleno = Imagen("Relleno", areaRelleno, Punto(), acento, Vector2.zero, Vector2.zero);
        Estirar(relleno.rectTransform);

        RectTransform areaMando = Rect("AreaMando", raiz);
        areaMando.anchorMin = new Vector2(0f, 0.5f);
        areaMando.anchorMax = new Vector2(1f, 0.5f);
        areaMando.offsetMin = new Vector2(8f, -5f);
        areaMando.offsetMax = new Vector2(-8f, 5f);

        var mando = Imagen("Mando", areaMando, Punto(), Color.white, Vector2.zero, new Vector2(22f, 22f));
        mando.raycastTarget = true;
        mando.rectTransform.sizeDelta = new Vector2(22f, 22f);

        var slider = raiz.gameObject.AddComponent<Slider>();
        slider.fillRect = relleno.rectTransform;
        slider.handleRect = mando.rectTransform;
        slider.targetGraphic = mando;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.transition = Selectable.Transition.None;
        slider.value = valor;

        if (alCambiar != null) slider.onValueChanged.AddListener(alCambiar);

        return slider;
    }

    /// Línea fina de separación.
    public static Image Linea(string nombre, Transform padre, Vector2 posicion, float ancho, Color color)
    {
        return Imagen(nombre, padre, Punto(), color, posicion, new Vector2(ancho, 2f));
    }
}
