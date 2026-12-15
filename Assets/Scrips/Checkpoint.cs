using System.Collections;
using UnityEngine;

/// <summary>
/// Punto de control: cuando el jugador lo toca se guarda esa posición
/// para reaparecer ahí en vez de al principio del nivel.
/// El faro queda fino y animado (giro lento + latido suave) para que no se
/// coma la escena, y se enciende con un golpecito de escala al activarse.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Colores")]
    public Color colorInactivo = new Color(0.35f, 0.45f, 0.55f, 0.55f);
    public Color colorActivo = new Color(0.30f, 1f, 0.72f, 1f);

    [Header("Referencias")]
    public SpriteRenderer haz;
    public SpriteRenderer nucleo;

    [Header("Forma")]
    [Tooltip("Qué tan fino queda el haz de luz respecto del original")]
    [Range(0.2f, 1f)] public float grosorHaz = 0.42f;
    [Tooltip("Tamaño del rombo respecto del original")]
    [Range(0.3f, 1f)] public float tamanoNucleo = 0.6f;
    [Tooltip("Halo suave alrededor del rombo")]
    public bool halo = true;

    [Header("Animación")]
    [Tooltip("Grados por segundo del giro del rombo")]
    public float giroNucleo = 22f;
    public float velocidadPulso = 1.8f;
    [Range(0f, 0.6f)] public float intensidadPulso = 0.28f;

    public bool Activado { get; private set; }

    private Vector3 escalaHaz = Vector3.one;
    private Vector3 escalaNucleo = Vector3.one;
    private SpriteRenderer haloRender;
    private Color colorActual = Color.white;
    private float fase;

    private void Start()
    {
        if (haz != null) escalaHaz = haz.transform.localScale;
        if (nucleo != null) escalaNucleo = nucleo.transform.localScale;

        AplicarForma();
        Pintar(colorInactivo);
    }

    private void Update()
    {
        fase += Time.deltaTime * velocidadPulso;

        if (nucleo != null)
            nucleo.transform.Rotate(0f, 0f, giroNucleo * Time.deltaTime);

        // Latido: el haz respira despacio
        if (haz != null)
        {
            float pulso = 1f + Mathf.Sin(fase) * intensidadPulso;
            haz.color = ConAlfa(colorActual, colorActual.a * pulso);
        }

        if (haloRender != null)
        {
            float baseAlfa = Activado ? 0.34f : 0.14f;
            haloRender.color = ConAlfa(haloRender.color, baseAlfa * (1f + Mathf.Sin(fase) * 0.45f));
        }
    }

    private void AplicarForma()
    {
        if (haz != null)
            haz.transform.localScale = new Vector3(escalaHaz.x * grosorHaz, escalaHaz.y, escalaHaz.z);

        if (nucleo != null)
            nucleo.transform.localScale = escalaNucleo * tamanoNucleo;

        if (!halo || nucleo == null || haloRender != null) return;

        var go = new GameObject("Halo");
        go.transform.SetParent(nucleo.transform, false);
        go.transform.localScale = Vector3.one * 2.1f;

        haloRender = go.AddComponent<SpriteRenderer>();
        haloRender.sprite = nucleo.sprite;
        haloRender.sortingOrder = nucleo.sortingOrder - 1;
        haloRender.color = ConAlfa(colorInactivo, 0.14f);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.GetComponent<PlayerController>() == null) return;
        if (Activado) return;

        Activado = true;
        Pintar(colorActivo);
        AudioManager.Instancia?.SonarCheckpoint();

        if (collision.TryGetComponent(out PlayerController jugador))
            jugador.EstablecerCheckpoint(transform.position + Vector3.up * 1.2f);

        StartCoroutine(GolpeDeEscala());
    }

    private void Pintar(Color color)
    {
        colorActual = color;

        if (haz != null) haz.color = color;
        if (nucleo != null) nucleo.color = color;
        if (haloRender != null) haloRender.color = ConAlfa(color, Activado ? 0.34f : 0.14f);
    }

    private IEnumerator GolpeDeEscala()
    {
        if (nucleo == null) yield break;

        Vector3 baseEscala = escalaNucleo * tamanoNucleo;
        float transcurrido = 0f;

        while (transcurrido < 0.28f)
        {
            transcurrido += Time.deltaTime;

            float k = Mathf.Clamp01(transcurrido / 0.28f);
            nucleo.transform.localScale = baseEscala * (1f + Mathf.Sin(k * Mathf.PI) * 0.45f);

            yield return null;
        }

        nucleo.transform.localScale = baseEscala;
    }

    private static Color ConAlfa(Color color, float alfa)
    {
        return new Color(color.r, color.g, color.b, Mathf.Clamp01(alfa));
    }
}
