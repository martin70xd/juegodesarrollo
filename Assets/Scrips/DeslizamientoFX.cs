using System.Collections;
using UnityEngine;

/// <summary>
/// Efecto visual del deslizamiento. El Animator solo cambia el sprite (las
/// animaciones del pack no tocan el transform), así que acá se aplasta y se
/// inclina apenas el hijo "Visual" mientras dura el envión, y se levantan
/// chispas del piso al arrancar. Todo se apaga solo al terminar.
/// Se puede ajustar entero desde el Inspector.
/// </summary>
public class DeslizamientoFX : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Se completa solo con el SpriteRenderer del hijo Visual")]
    public SpriteRenderer visual;

    [Header("Pose del deslizamiento")]
    [Range(0f, 0.6f)] public float aplastado = 0.35f;   // cuánto baja de alto
    [Range(0f, 0.5f)] public float estirado = 0.20f;    // cuánto se estira de ancho
    public float inclinacion = 18f;                     // grados hacia atrás
    public float suavizado = 16f;                       // qué tan rápido toma la pose

    [Tooltip("Deja una estela de copias del sprite mientras se desliza")]
    public bool estela = true;
    public float separacionEstela = 0.06f;

    [Header("Chispas")]
    public bool chispas = true;
    public Color colorChispas = new Color(0.45f, 1f, 0.85f, 0.9f);
    public int cantidadChispas = 7;
    public float duracionChispas = 0.4f;

    private Vector3 escalaBase = Vector3.one;
    private Vector3 posicionBase = Vector3.zero;
    private Quaternion rotacionBase = Quaternion.identity;
    private bool estabaDeslizando;
    private float proximaEstela;

    private void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();

        if (visual != null)
        {
            escalaBase = visual.transform.localScale;
            posicionBase = visual.transform.localPosition;
            rotacionBase = visual.transform.localRotation;
        }
    }

    /// La llama el PlayerController todos los frames con el estado del deslizamiento.
    public void Actualizar(bool deslizando, float direccion)
    {
        if (visual == null) return;

        if (deslizando && !estabaDeslizando && chispas)
            StartCoroutine(LevantarChispas(direccion >= 0f ? 1f : -1f));

        // Estela: copias del sprite que quedan atrás mientras se desliza
        if (deslizando && estela && Time.time >= proximaEstela)
        {
            proximaEstela = Time.time + separacionEstela;
            CrearEstela();
        }

        estabaDeslizando = deslizando;

        Vector3 escalaObjetivo = deslizando
            ? new Vector3(escalaBase.x * (1f + estirado), escalaBase.y * (1f - aplastado), escalaBase.z)
            : escalaBase;

        Quaternion rotacionObjetivo = deslizando
            ? rotacionBase * Quaternion.Euler(0f, 0f, inclinacion * (direccion >= 0f ? -1f : 1f))
            : rotacionBase;

        // Al aplastarse hay que bajar el sprite lo mismo que perdió de alto,
        // si no los pies se despegan del piso.
        float altoSprite = visual.sprite != null ? visual.sprite.bounds.size.y : 0f;
        float bajar = (escalaBase.y - escalaObjetivo.y) * altoSprite * 0.5f;
        Vector3 posicionObjetivo = posicionBase + Vector3.down * Mathf.Max(0f, bajar);

        float k = 1f - Mathf.Exp(-suavizado * Time.deltaTime);

        visual.transform.localScale = Vector3.Lerp(visual.transform.localScale, escalaObjetivo, k);
        visual.transform.localPosition = Vector3.Lerp(visual.transform.localPosition, posicionObjetivo, k);
        visual.transform.localRotation = Quaternion.Slerp(visual.transform.localRotation, rotacionObjetivo, k);
    }

    /// Vuelve la pose a la normal (al reaparecer, por ejemplo).
    public void Restablecer()
    {
        estabaDeslizando = false;

        if (visual == null) return;

        visual.transform.localScale = escalaBase;
        visual.transform.localPosition = posicionBase;
        visual.transform.localRotation = rotacionBase;
    }

    // ----------------------------------------------------------------- estela

    private void CrearEstela()
    {
        if (visual == null || visual.sprite == null) return;

        var go = new GameObject("EstelaDeslizamiento");
        go.transform.position = visual.transform.position;
        go.transform.rotation = visual.transform.rotation;
        go.transform.localScale = visual.transform.lossyScale;

        var render = go.AddComponent<SpriteRenderer>();
        render.sprite = visual.sprite;
        render.flipX = visual.flipX;
        render.sortingOrder = visual.sortingOrder - 1;
        render.color = new Color(colorChispas.r, colorChispas.g, colorChispas.b, 0.3f);

        StartCoroutine(DesvanecerEstela(render));
    }

    private IEnumerator DesvanecerEstela(SpriteRenderer render)
    {
        float vida = 0.28f;
        float transcurrido = 0f;
        Color inicial = render.color;

        while (transcurrido < vida)
        {
            transcurrido += Time.deltaTime;
            render.color = new Color(inicial.r, inicial.g, inicial.b,
                Mathf.Lerp(inicial.a, 0f, transcurrido / vida));

            yield return null;
        }

        Destroy(render.gameObject);
    }

    // ---------------------------------------------------------------- chispas

    private IEnumerator LevantarChispas(float direccion)
    {
        Sprite sprite = FabricaUI.Punto();
        if (sprite == null) yield break;

        Vector3 origen = visual.transform.position + new Vector3(-direccion * 0.3f, -0.62f, 0f);
        float ladoSprite = Mathf.Max(0.001f, sprite.bounds.size.x); // el sprite mide 0,08 unidades

        for (int i = 0; i < cantidadChispas; i++)
        {
            Vector3 desvio = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.05f, 0.1f), 0f);
            var go = new GameObject("ChispaDeslizamiento");
            go.transform.position = origen + desvio;

            var render = go.AddComponent<SpriteRenderer>();
            render.sprite = sprite;
            render.color = colorChispas;
            render.sortingOrder = visual.sortingOrder - 1;

            // Tamaño pensado en unidades de mundo, no en píxeles del sprite.
            float tamano = Random.Range(0.08f, 0.18f) / ladoSprite;
            go.transform.localScale = new Vector3(tamano, tamano, 1f);

            StartCoroutine(AnimarChispa(render, go.transform, direccion));
            yield return new WaitForSeconds(0.02f);
        }
    }

    private IEnumerator AnimarChispa(SpriteRenderer render, Transform t, float direccion)
    {
        float vida = duracionChispas * Random.Range(0.7f, 1.3f);
        Vector2 velocidad = new Vector2(-direccion * Random.Range(1.5f, 4.5f), Random.Range(0.5f, 2f));
        Color color = render.color;
        float transcurrido = 0f;

        while (transcurrido < vida)
        {
            transcurrido += Time.deltaTime;

            velocidad.y -= 11f * Time.deltaTime;                 // caen
            t.position += (Vector3)(velocidad * Time.deltaTime);
            t.localScale *= 1f - 0.6f * Time.deltaTime;          // se achican

            render.color = new Color(color.r, color.g, color.b, Mathf.Lerp(color.a, 0f, transcurrido / vida));

            yield return null;
        }

        Destroy(render.gameObject);
    }
}
