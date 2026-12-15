using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa (ESC) y arranque de la UI de paneles.
/// Se crea sola una vez por partida, sobrevive a los cambios de escena y:
///  - en las escenas de juego abre el menú de pausa,
///  - en el menú principal agrega el botón OPCIONES junto a JUGAR y SALIR.
/// El panel de Opciones lo arma OpcionesUI (mismo estilo, sin tocar escenas).
/// </summary>
public class PausaUI : MonoBehaviour
{
    // Escenas donde ESC pausa el juego (el menú principal no se pausa).
    private static readonly string[] ESCENAS_DE_JUEGO = { "Level 1", "boss" };

    private static int frameEscapeUsado = -1;

    /// Marca el Escape de este frame como ya usado, para que el panel de
    /// Opciones y el de pausa no se pisen con la misma pulsación.
    public static void ConsumirEscape()
    {
        frameEscapeUsado = Time.frameCount;
    }

    public static PausaUI Instancia { get; private set; }

    private Canvas canvas;
    private bool construido;
    private bool pausado;
    private bool botonMenuInyectado;
    private string escenaActual = string.Empty;

    private Selectable primero;
    private readonly List<Selectable> navegables = new List<Selectable>();

    // -------------------------------------------------------------- arranque

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        if (Instancia != null) return;

        var go = new GameObject("PanelesUI");
        DontDestroyOnLoad(go);

        go.AddComponent<OpcionesUI>();
        go.AddComponent<PausaUI>();
    }

    private void Awake()
    {
        Instancia = this;

        KeyBinds.AsegurarCarga();
        GameSettings.AsegurarCarga();

        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void Start()
    {
        AjustarAEscena(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        if (Instancia == this) Instancia = null;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        // Si se cambió de escena con el juego pausado (reiniciar, menú, fin de
        // nivel), hay que devolver el tiempo o la escena nueva queda congelada.
        Time.timeScale = 1f;
        pausado = false;
        botonMenuInyectado = false;

        if (construido && canvas != null) canvas.gameObject.SetActive(false);

        AjustarAEscena(escena.name);
    }

    private void AjustarAEscena(string nombre)
    {
        escenaActual = nombre;

        if (!EsEscenaDeJuego(nombre) && OpcionesUI.Instancia != null && OpcionesUI.Instancia.Abierta)
            OpcionesUI.Instancia.Cerrar();

        if (nombre == "MainMenu") InyectarBotonOpciones();
    }

    private static bool EsEscenaDeJuego(string nombre)
    {
        foreach (string escena in ESCENAS_DE_JUEGO)
            if (escena == nombre) return true;

        return false;
    }

    // ----------------------------------------------------------------- update

    private void Update()
    {
        if (frameEscapeUsado == Time.frameCount) return;
        if (!KeyBinds.PausaPulsada) return;

        // Con Opciones abierto, el Escape lo maneja OpcionesUI (cerrarlo).
        if (OpcionesUI.Instancia != null && OpcionesUI.Instancia.Abierta) return;
        if (OpcionesUI.Instancia != null && OpcionesUI.Instancia.CapturandoTecla) return;

        if (!EsEscenaDeJuego(escenaActual)) return;

        if (pausado) Reanudar();
        else Pausar();
    }

    // ------------------------------------------------------------ pausa/reanudar

    public void Pausar()
    {
        if (!construido) ConstruirPausa();
        if (pausado) return;

        pausado = true;
        Time.timeScale = 0f;
        canvas.gameObject.SetActive(true);

        AsegurarEventSystem();

        if (EventSystem.current != null && primero != null)
            EventSystem.current.SetSelectedGameObject(primero.gameObject);
    }

    public void Reanudar()
    {
        pausado = false;
        Time.timeScale = 1f;

        if (construido && canvas != null) canvas.gameObject.SetActive(false);
    }

    public void ReiniciarNivel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaActual);
    }

    public void IrAlMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void AbrirOpciones()
    {
        AsegurarEventSystem();

        if (OpcionesUI.Instancia != null) OpcionesUI.Instancia.Abrir();
        else Debug.LogWarning("PausaUI: no hay OpcionesUI en la escena.");
    }

    // ------------------------------------------------------------ construcción

    private void ConstruirPausa()
    {
        construido = true;

        var canvasGO = new GameObject("PausaCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var raiz = (RectTransform)canvasGO.transform;

        var velo = FabricaUI.Imagen("Velo", raiz, null, FabricaUI.Velo, Vector2.zero, Vector2.zero);
        FabricaUI.Estirar(velo.rectTransform);
        velo.raycastTarget = true;

        var marco = FabricaUI.Imagen("Tarjeta", raiz, FabricaUI.Marco(), FabricaUI.Acento, Vector2.zero,
            new Vector2(820f, 660f));
        Transform tarjeta = marco.transform;

        var fondo = FabricaUI.Imagen("Fondo", tarjeta, FabricaUI.Marco(), FabricaUI.PanelOscuro, Vector2.zero,
            Vector2.zero);
        FabricaUI.Estirar(fondo.rectTransform);
        fondo.rectTransform.offsetMin = new Vector2(3f, 3f);
        fondo.rectTransform.offsetMax = new Vector2(-3f, -3f);

        var titulo = FabricaUI.Texto("Titulo", tarjeta, "PAUSA", 64f, FabricaUI.TextoPrincipal,
            new Vector2(0f, 250f), new Vector2(700f, 80f));
        titulo.fontStyle = FontStyles.Bold;
        titulo.characterSpacing = 14f;

        FabricaUI.Linea("LineaTitulo", tarjeta, new Vector2(0f, 200f), 380f, FabricaUI.Acento);

        var reanudar = FabricaUI.Boton("Btn_Reanudar", tarjeta, "REANUDAR", new Vector2(0f, 120f),
            new Vector2(540f, 74f), FabricaUI.Acento, 30f, Reanudar);

        var opciones = FabricaUI.Boton("Btn_Opciones", tarjeta, "OPCIONES", new Vector2(0f, 28f),
            new Vector2(540f, 74f), FabricaUI.Acento, 30f, AbrirOpciones);

        var reiniciar = FabricaUI.Boton("Btn_Reiniciar", tarjeta, "REINICIAR NIVEL", new Vector2(0f, -64f),
            new Vector2(540f, 74f), FabricaUI.AcentoAlt, 28f, ReiniciarNivel);

        var menu = FabricaUI.Boton("Btn_Menu", tarjeta, "MENÚ PRINCIPAL", new Vector2(0f, -156f),
            new Vector2(540f, 74f), FabricaUI.AcentoAlt, 28f, IrAlMenu);

        FabricaUI.Texto("Pista", tarjeta, "ESC para volver al juego", 20f,
            new Color(1f, 1f, 1f, 0.42f), new Vector2(0f, -250f), new Vector2(700f, 30f));

        navegables.Add(reanudar);
        navegables.Add(opciones);
        navegables.Add(reiniciar);
        navegables.Add(menu);

        for (int i = 0; i < navegables.Count; i++)
        {
            navegables[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = navegables[(i - 1 + navegables.Count) % navegables.Count],
                selectOnDown = navegables[(i + 1) % navegables.Count]
            };
        }

        primero = reanudar;
        canvasGO.SetActive(false);
    }

    // -------------------------------------------------- botón OPCIONES del menú

    private void InyectarBotonOpciones()
    {
        if (botonMenuInyectado) return;

        Transform botones = Buscar("Canvas/MenuRoot/Buttons");
        if (botones == null) return;

        Transform jugar = botones.Find("Btn_Play");
        Transform salir = botones.Find("Btn_Quit");

        // Si el botón ya está en la escena (armado a mano), no se duplica.
        if (botones.Find("Btn_Opciones") != null)
        {
            botonMenuInyectado = true;
            return;
        }

        if (jugar == null || salir == null)
        {
            Debug.LogWarning("PausaUI: no encontré los botones del menú para agregar OPCIONES.");
            return;
        }

        MoverY(jugar, 140f);
        MoverY(salir, -140f);

        // Clon del botón SALIR: conserva el look y el efecto de hover del menú.
        Transform copia = Instantiate(salir, botones);
        copia.name = "Btn_Opciones";
        copia.SetSiblingIndex(salir.GetSiblingIndex());
        MoverY(copia, 0f);

        var etiqueta = copia.Find("Label")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (etiqueta != null)
        {
            etiqueta.text = "OPCIONES";
            etiqueta.fontSize = 34f;
        }

        var boton = copia.GetComponent<Button>();
        if (boton != null)
        {
            // Se descartan los listeners clonados (eran de SALIR) y se conecta Opciones.
            boton.onClick = new Button.ButtonClickedEvent();
            boton.onClick.AddListener(AbrirOpciones);
        }

        botonMenuInyectado = true;
    }

    private static Transform Buscar(string ruta)
    {
        GameObject raiz = GameObject.Find("Canvas");
        return raiz != null ? raiz.transform.Find(ruta.Replace("Canvas/", string.Empty)) : null;
    }

    private static void MoverY(Transform objetivo, float y)
    {
        if (objetivo is RectTransform rect)
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    // ------------------------------------------------------------ EventSystem

    /// Escenas como la del jefe no tienen EventSystem y sin él no se puede
    /// navegar el menú con el teclado.
    private static void AsegurarEventSystem()
    {
        if (EventSystem.current != null) return;

        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>(); // se asigna solo las acciones por defecto
    }
}
