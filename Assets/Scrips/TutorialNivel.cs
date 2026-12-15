using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tutorial en pantalla: muestra un cartel abajo con indicaciones a medida que
/// el jugador avanza. Cada aviso sale una sola vez y usa los nombres reales de
/// las teclas (si el jugador las cambia en Opciones, el cartel las refleja).
///
/// Nivel 1: movimiento, salto, correr, checkpoints y pinchos.
/// Nivel 2: deslizamiento y salto en la pared.
/// Se arma sola al entrar al nivel, sin preparar nada en la escena.
/// </summary>
public class TutorialNivel : MonoBehaviour
{
    private const string EscenaNivel1 = "Level 1";
    private const string EscenaNivel2 = "Level 2";

    private const float DuracionVisible = 4.5f;
    private const float VelocidadFundido = 4f;

    // En qué x del nivel aparece cada aviso (uno por texto)
    private static readonly float[] DisparadoresNivel1 = { 0f, 5f, 20f, 40f, 58f, 118f };
    private static readonly float[] DisparadoresNivel2 = { 0f, 22f, 46f, 62f, 72f };

    private float[] disparadores = DisparadoresNivel1;
    private bool esNivel2;

    private Transform jugador;
    private CanvasGroup grupo;
    private TextMeshProUGUI etiqueta;
    private int siguiente;
    private Coroutine animacion;
    private bool visible;
    private float tiempoVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (escena != EscenaNivel1 && escena != EscenaNivel2) return;
        if (FindAnyObjectByType<TutorialNivel>() != null) return;

        var go = new GameObject("TutorialNivel");
        go.AddComponent<TutorialNivel>();
    }

    private void Start()
    {
        esNivel2 = SceneManager.GetActiveScene().name == EscenaNivel2;
        disparadores = esNivel2 ? DisparadoresNivel2 : DisparadoresNivel1;

        Construir();
    }

    // ------------------------------------------------------------------ textos

    private static string Tecla(KeyBinds.Accion accion) => KeyBinds.Nombre(accion);

    private string TextoAviso(int indice)
    {
        if (esNivel2)
        {
            switch (indice)
            {
                case 0:
                    return "Deslizate con " + Tecla(KeyBinds.Accion.Deslizarse) + " mientras corrés";
                case 1:
                    return "Saltá contra la pared y volvé a saltar para trepar";
                case 2:
                    return "En los tramos largos, deslizate para juntar monedas";
                case 3:
                    return "Las chimeneas guardan monedas: rebotá entre las dos paredes";
                default:
                    return "Llegá a la meta para cruzar al jefe";
            }
        }

        switch (indice)
        {
            case 0:
                return "Movéte con " + Tecla(KeyBinds.Accion.Izquierda) + " / " + Tecla(KeyBinds.Accion.Derecha);
            case 1:
                return "Saltá con " + Tecla(KeyBinds.Accion.Saltar);
            case 2:
                return "Mantené " + Tecla(KeyBinds.Accion.Correr) + " para saltar más lejos";
            case 3:
                return "Los checkpoints guardan tu avance";
            case 4:
                return "Los pinchos te hacen daño: saltalos";
            default:
                return "Llegá a la meta para pasar al Nivel 2";
        }
    }

    // ------------------------------------------------------------------- armado

    private void Construir()
    {
        var canvasGO = new GameObject("TutorialCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var raiz = (RectTransform)canvasGO.transform;

        var marco = FabricaUI.Imagen("Cartel", raiz, FabricaUI.Marco(), FabricaUI.Acento, new Vector2(0f, -410f),
            new Vector2(1040f, 78f));
        marco.raycastTarget = false;

        var fondo = FabricaUI.Imagen("Fondo", marco.transform, FabricaUI.Marco(),
            new Color(0.03f, 0.05f, 0.08f, 0.9f), Vector2.zero, Vector2.zero);
        FabricaUI.Estirar(fondo.rectTransform);
        fondo.rectTransform.offsetMin = new Vector2(3f, 3f);
        fondo.rectTransform.offsetMax = new Vector2(-3f, -3f);
        fondo.raycastTarget = false;

        etiqueta = FabricaUI.Texto("Texto", marco.transform, string.Empty, 32f, FabricaUI.TextoPrincipal,
            Vector2.zero, Vector2.zero);
        FabricaUI.Estirar(etiqueta.rectTransform);
        etiqueta.rectTransform.offsetMin = new Vector2(28f, 0f);
        etiqueta.rectTransform.offsetMax = new Vector2(-28f, 0f);

        grupo = marco.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
    }

    // ------------------------------------------------------------------ update

    private void Update()
    {
        if (grupo == null) return;

        if (jugador == null)
        {
            var control = FindAnyObjectByType<PlayerController>();
            if (control != null) jugador = control.transform;
        }

        if (jugador != null && siguiente < disparadores.Length && jugador.position.x >= disparadores[siguiente])
        {
            Mostrar(siguiente);
            siguiente++;
        }

        if (visible)
        {
            tiempoVisible += Time.unscaledDeltaTime;

            if (tiempoVisible > DuracionVisible + 1f)
            {
                visible = false;
                StartCoroutine(Fundir(0f));
            }
        }
    }

    private void Mostrar(int indice)
    {
        if (animacion != null) StopCoroutine(animacion);

        etiqueta.text = TextoAviso(indice);
        visible = true;
        tiempoVisible = 0f;

        animacion = StartCoroutine(Fundir(1f));
    }

    private IEnumerator Fundir(float objetivo)
    {
        while (!Mathf.Approximately(grupo.alpha, objetivo))
        {
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivo, VelocidadFundido * Time.unscaledDeltaTime);
            yield return null;
        }
    }
}
