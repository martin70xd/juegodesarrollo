using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controla la pelea del jefe: cuenta el tiempo que hay que sobrevivir,
/// muestra la vida y el reloj, y decide qué pasa al ganar o perder.
/// </summary>
public class BossArena : MonoBehaviour
{
    [Header("Objetivo")]
    public float duracion = 45f;

    [Header("UI")]
    public Image[] mascaras;
    public TextMeshProUGUI textoTiempo;
    public CanvasGroup panelFin;
    public TextMeshProUGUI tituloFin;
    public TextMeshProUGUI detalleFin;

    [Header("Flujo")]
    public string escenaMenu = "MainMenu";
    public string escenaReintentar = "boss";
    public float esperaAntesDeSalir = 3.5f;

    [Header("Colores")]
    public Color colorLlena = new Color(0.30f, 1f, 0.72f);
    public Color colorVacia = new Color(1f, 1f, 1f, 0.12f);

    private float restante;
    private bool terminado;

    private void Start()
    {
        restante = duracion;
        if (panelFin != null)
        {
            panelFin.alpha = 0f;
            panelFin.blocksRaycasts = false;
            panelFin.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (terminado) return;

        restante -= Time.deltaTime;

        if (textoTiempo != null)
            textoTiempo.text = Mathf.CeilToInt(Mathf.Max(0f, restante)) + "s";

        if (restante <= 0f) Terminar(true);
    }

    public void ActualizarVida(int actual, int maximo)
    {
        if (mascaras == null) return;

        for (int i = 0; i < mascaras.Length; i++)
        {
            if (mascaras[i] == null) continue;
            mascaras[i].color = i < actual ? colorLlena : colorVacia;
        }
    }

    public void JugadorMuerto()
    {
        Terminar(false);
    }

    private void Terminar(bool gano)
    {
        if (terminado) return;
        terminado = true;

        AudioManager.Instancia?.SonarMeta();

        if (tituloFin != null)
            tituloFin.text = gano ? "¡JEFE DERROTADO!" : "DERROTADO";
        if (detalleFin != null)
            detalleFin.text = gano ? "Sobreviviste " + Mathf.RoundToInt(duracion) + " segundos" : "Volvé a intentarlo";

        StartCoroutine(MostrarPanel(gano));
    }

    private IEnumerator MostrarPanel(bool gano)
    {
        if (panelFin != null)
        {
            panelFin.gameObject.SetActive(true);
            panelFin.alpha = 0f;

            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                panelFin.alpha = Mathf.Clamp01(t / 0.4f);
                yield return null;
            }

            panelFin.alpha = 1f;
        }

        yield return new WaitForSecondsRealtime(esperaAntesDeSalir);

        string destino = gano ? escenaMenu : escenaReintentar;
        if (!string.IsNullOrEmpty(destino)) SceneManager.LoadScene(destino);
    }
}
