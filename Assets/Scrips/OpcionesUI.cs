using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Panel de Opciones: volumen de sonido, volumen de música y teclas
/// configurables. Se arma la primera vez que se abre y queda vivo entre
/// escenas (cuelga del objeto persistente de los paneles).
/// Lo abren el botón OPCIONES del menú y el menú de pausa.
/// </summary>
public class OpcionesUI : MonoBehaviour
{
    public static OpcionesUI Instancia { get; private set; }

    private Canvas canvas;
    private bool construido;
    private bool abierto;

    private readonly Dictionary<KeyBinds.Accion, TextMeshProUGUI> etiquetasTecla =
        new Dictionary<KeyBinds.Accion, TextMeshProUGUI>();

    private KeyBinds.Accion? capturando;
    private TextMeshProUGUI etiquetaEnCaptura;
    private TextMeshProUGUI valorSonido;
    private TextMeshProUGUI valorMusica;
    private Slider barraSonido;
    private Slider barraMusica;

    private Selectable primero;
    private GameObject seleccionPrevia;
    private readonly List<Selectable> navegables = new List<Selectable>();

    public bool Abierta => abierto;
    public bool CapturandoTecla => capturando.HasValue;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // ------------------------------------------------------------ abrir/cerrar

    public void Abrir()
    {
        if (!construido) Construir();

        abierto = true;
        canvas.gameObject.SetActive(true);

        RefrescarValores();
        RefrescarTeclas();

        if (EventSystem.current != null)
        {
            seleccionPrevia = EventSystem.current.currentSelectedGameObject;
            if (primero != null) EventSystem.current.SetSelectedGameObject(primero.gameObject);
        }
    }

    public void Cerrar()
    {
        if (!construido) return;

        CancelarCaptura();
        GameSettings.Guardar();

        abierto = false;
        canvas.gameObject.SetActive(false);

        if (EventSystem.current != null && seleccionPrevia != null)
            EventSystem.current.SetSelectedGameObject(seleccionPrevia);
    }

    // ------------------------------------------------------------- construcción

    private void Construir()
    {
        construido = true;

        var canvasGO = new GameObject("OpcionesCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var raiz = (RectTransform)canvasGO.transform;

        // Velo que oscurece lo que hay detrás y bloquea el mouse
        var velo = FabricaUI.Imagen("Velo", raiz, null, FabricaUI.Velo, Vector2.zero, Vector2.zero);
        FabricaUI.Estirar(velo.rectTransform);
        velo.raycastTarget = true;

        // Tarjeta con marco neón
        var marco = FabricaUI.Imagen("Tarjeta", raiz, FabricaUI.Marco(), FabricaUI.Acento, Vector2.zero,
            new Vector2(1100f, 940f));
        Transform tarjeta = marco.transform;

        var fondo = FabricaUI.Imagen("Fondo", tarjeta, FabricaUI.Marco(), FabricaUI.PanelOscuro, Vector2.zero,
            Vector2.zero);
        FabricaUI.Estirar(fondo.rectTransform);
        fondo.rectTransform.offsetMin = new Vector2(3f, 3f);
        fondo.rectTransform.offsetMax = new Vector2(-3f, -3f);

        var titulo = FabricaUI.Texto("Titulo", tarjeta, "OPCIONES", 62f, FabricaUI.TextoPrincipal,
            new Vector2(0f, 400f), new Vector2(900f, 80f));
        titulo.fontStyle = FontStyles.Bold;
        titulo.characterSpacing = 10f;

        FabricaUI.Linea("LineaTitulo", tarjeta, new Vector2(0f, 352f), 460f, FabricaUI.Acento);

        // ---------------------------------------------------------- sonido
        FabricaUI.Texto("SeccionSonido", tarjeta, "SONIDO", 26f, FabricaUI.Acento, new Vector2(-390f, 300f),
            new Vector2(300f, 40f), TextAlignmentOptions.Left).characterSpacing = 12f;

        barraSonido = FilaSonido(tarjeta, "Sonido", 244f, GameSettings.VolumenSonido, out valorSonido,
            valor => { GameSettings.VolumenSonido = valor; });

        barraMusica = FilaSonido(tarjeta, "Música", 186f, GameSettings.VolumenMusica, out valorMusica,
            valor => { GameSettings.VolumenMusica = valor; });

        FabricaUI.Linea("LineaMedio", tarjeta, new Vector2(0f, 140f), 900f, new Color(1f, 1f, 1f, 0.10f));

        // ----------------------------------------------------------- teclas
        FabricaUI.Texto("SeccionTeclas", tarjeta, "TECLAS", 26f, FabricaUI.Acento, new Vector2(-390f, 96f),
            new Vector2(300f, 40f), TextAlignmentOptions.Left).characterSpacing = 12f;

        // 8 filas de teclas: entran justo con este paso
        float y = 52f;

        foreach (KeyBinds.Accion accion in KeyBinds.Acciones)
        {
            FilaTecla(tarjeta, accion, y);
            y -= 56f;
        }

        // ---------------------------------------------------------- botones
        var restablecer = FabricaUI.Boton("Btn_Restablecer", tarjeta, "RESTABLECER", new Vector2(-260f, -420f),
            new Vector2(440f, 64f), FabricaUI.AcentoAlt, 26f, Restablecer);

        var volver = FabricaUI.Boton("Btn_Volver", tarjeta, "VOLVER", new Vector2(260f, -420f),
            new Vector2(440f, 64f), FabricaUI.Acento, 28f, Cerrar);

        navegables.Add(restablecer);
        navegables.Add(volver);

        // Navegación explícita en cadena: arriba/abajo siempre funcionan y
        // izquierda/derecha quedan libres para que las barras cambien de valor.
        for (int i = 0; i < navegables.Count; i++)
        {
            Selectable actual = navegables[i];

            actual.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = navegables[(i - 1 + navegables.Count) % navegables.Count],
                selectOnDown = navegables[(i + 1) % navegables.Count]
            };
        }

        primero = barraSonido;
        canvasGO.SetActive(false);
    }

    private Slider FilaSonido(Transform tarjeta, string nombre, float y, float valorInicial,
        out TextMeshProUGUI textoValor, System.Action<float> alCambiar)
    {
        FabricaUI.Texto("Etiqueta" + nombre, tarjeta, nombre, 30f, FabricaUI.TextoSuave,
            new Vector2(-300f, y), new Vector2(360f, 40f), TextAlignmentOptions.Left);

        TextMeshProUGUI etiqueta = null;

        Slider barra = FabricaUI.Barra("Barra" + nombre, tarjeta, new Vector2(70f, y), new Vector2(420f, 40f),
            valorInicial, FabricaUI.Acento, valor =>
            {
                alCambiar(valor);
                if (etiqueta != null) etiqueta.text = Mathf.RoundToInt(valor * 100f) + "%";
            });

        etiqueta = FabricaUI.Texto("Valor" + nombre, tarjeta, Mathf.RoundToInt(valorInicial * 100f) + "%", 28f,
            FabricaUI.TextoPrincipal, new Vector2(370f, y), new Vector2(160f, 40f), TextAlignmentOptions.Right);

        textoValor = etiqueta;
        navegables.Add(barra);

        return barra;
    }

    private void FilaTecla(Transform tarjeta, KeyBinds.Accion accion, float y)
    {
        FabricaUI.Texto("Etiqueta" + accion, tarjeta, KeyBinds.Etiqueta(accion), 28f, FabricaUI.TextoSuave,
            new Vector2(-300f, y), new Vector2(360f, 40f), TextAlignmentOptions.Left);

        Button boton = FabricaUI.Boton("Btn" + accion, tarjeta, KeyBinds.Nombre(accion), new Vector2(280f, y),
            new Vector2(320f, 50f), FabricaUI.Acento, 24f, null);

        var etiqueta = boton.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
        if (etiqueta == null) etiqueta = FabricaUI.Texto("Label", boton.transform, KeyBinds.Nombre(accion), 24f,
            FabricaUI.TextoPrincipal, Vector2.zero, Vector2.zero);

        FabricaUI.Estirar(etiqueta.rectTransform);
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.characterSpacing = 4f;

        etiquetasTecla[accion] = etiqueta;
        boton.onClick.AddListener(() => EmpezarCaptura(accion));

        navegables.Add(boton);
    }

    // ------------------------------------------------------------------ teclas

    private void EmpezarCaptura(KeyBinds.Accion accion)
    {
        CancelarCaptura();

        capturando = accion;
        etiquetasTecla.TryGetValue(accion, out etiquetaEnCaptura);

        if (etiquetaEnCaptura != null)
        {
            etiquetaEnCaptura.text = "PRESIONÁ UNA TECLA";
            etiquetaEnCaptura.color = FabricaUI.AcentoAlt;
            etiquetaEnCaptura.fontSize = 18f;
        }
    }

    private void CancelarCaptura()
    {
        if (!capturando.HasValue) return;

        if (etiquetaEnCaptura != null)
        {
            etiquetaEnCaptura.text = KeyBinds.Nombre(capturando.Value);
            etiquetaEnCaptura.color = FabricaUI.TextoPrincipal;
            etiquetaEnCaptura.fontSize = 24f;
        }

        capturando = null;
        etiquetaEnCaptura = null;
    }

    private void Update()
    {
        if (!abierto) return;

        if (capturando.HasValue)
        {
            CapturarTecla();
            return;
        }

        // Escape cierra Opciones (el menú de pausa no se abre mientras tanto).
        if (KeyBinds.PausaPulsada)
        {
            PausaUI.ConsumirEscape();
            Cerrar();
        }
    }

    private void CapturarTecla()
    {
        foreach (KeyCode tecla in KeyBinds.Asignables)
        {
            if (!Input.GetKeyDown(tecla)) continue;

            PausaUI.ConsumirEscape();

            // Escape cancela la captura, salvo que se esté asignando la tecla de pausa.
            if (tecla == KeyCode.Escape && capturando.Value != KeyBinds.Accion.Pausa)
            {
                CancelarCaptura();
                return;
            }

            KeyBinds.Asignar(capturando.Value, tecla);
            CancelarCaptura();
            RefrescarTeclas();
            return;
        }
    }

    private void RefrescarTeclas()
    {
        foreach (var par in etiquetasTecla)
            if (par.Value != null) par.Value.text = KeyBinds.Nombre(par.Key);
    }

    private void RefrescarValores()
    {
        if (barraSonido != null) barraSonido.value = GameSettings.VolumenSonido;
        if (barraMusica != null) barraMusica.value = GameSettings.VolumenMusica;

        if (valorSonido != null) valorSonido.text = Mathf.RoundToInt(GameSettings.VolumenSonido * 100f) + "%";
        if (valorMusica != null) valorMusica.text = Mathf.RoundToInt(GameSettings.VolumenMusica * 100f) + "%";
    }

    private void Restablecer()
    {
        KeyBinds.Restablecer();
        GameSettings.Restablecer();

        RefrescarTeclas();
        RefrescarValores();
    }
}
