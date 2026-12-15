using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Meta del nivel: al entrar muestra el panel de "nivel completado"
/// con las monedas y vuelve al menú.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup panel;
    public TextMeshProUGUI titulo;
    public TextMeshProUGUI detalle;

    [Header("Flujo")]
    public string escenaSiguiente = "boss";
    public string escenaMenu = "MainMenu";
    public float esperaAntesDeSalir = 3.5f;

    private bool terminado;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (terminado) return;

        PlayerController jugador = collision.GetComponent<PlayerController>();
        if (jugador == null) return;

        terminado = true;
        StartCoroutine(Finalizar(jugador));
    }

    private IEnumerator Finalizar(PlayerController jugador)
    {
        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        int monedas = GameManager.Instancia != null ? GameManager.Instancia.neoCredsTotales : 0;
        AudioManager.Instancia?.SonarMeta();

        if (titulo != null) titulo.text = "¡NIVEL COMPLETADO!";
        if (detalle != null) detalle.text = "NeoCreds: " + monedas;

        if (panel != null)
        {
            panel.gameObject.SetActive(true);
            panel.alpha = 0f;
            Transform panelTransform = panel.transform;
            Vector3 escalaFinal = panelTransform.localScale == Vector3.zero ? Vector3.one : panelTransform.localScale;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                panel.alpha = k;
                panelTransform.localScale = escalaFinal * Mathf.Lerp(0.85f, 1f, k * k);
                yield return null;
            }

            panel.alpha = 1f;
        }

        yield return new WaitForSecondsRealtime(esperaAntesDeSalir);

        string destino = !string.IsNullOrEmpty(escenaSiguiente) ? escenaSiguiente : escenaMenu;
        if (!string.IsNullOrEmpty(destino))
            SceneManager.LoadScene(destino);
    }
}
