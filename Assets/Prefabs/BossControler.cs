using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // Necesario para cambiar a la escena de créditos

public class BossController : MonoBehaviour
{
    [Header("1. Sprites Direccionales (3 Vistas)")]
    public Sprite spriteFrente;            // Mirando de frente (base)
    public Sprite spriteDerechaInferior;   // Mirando abajo a la derecha
    public Sprite spriteIzquierdaInferior; // Mirando abajo a la izquierda

    [Tooltip("Ancho de la zona central para que mire de frente antes de girar hacia los lados")]
    public float margenCentro = 1.5f;

    [Header("2. Referencias de Escena")]
    public Transform jugador;
    public GameObject prefabBala;
    public Transform puntoDisparo;
    public Slider barraVidaUI;
    public GameObject pantallaVictoriaUI; // Arrastra aquí tu PantallaVictoria del Canvas

    [Header("3. Estadísticas y Tiempos")]
    public float vidaMaxima = 200f;
    public float tiempoEntreAtaques = 2.0f;
    public float anchoArenaCortina = 10f;
    public string nombreEscenaCreditos = "Creditos"; // Nombre exacto de tu escena de créditos

    [Header("4. Sonido")]
    [Tooltip("Segundos mínimos entre sonidos de disparo para que el patrón rápido no sature")]
    public float espaciadoSonidoDisparo = 0.12f;

    private float vidaActual;
    private bool estaMuerto = false;
    private SpriteRenderer spriteRenderer;
    private float proximoSonidoDisparo;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        vidaActual = vidaMaxima;

        if (barraVidaUI != null)
        {
            barraVidaUI.maxValue = vidaMaxima;
            barraVidaUI.value = vidaMaxima;
        }

        if (pantallaVictoriaUI != null)
        {
            pantallaVictoriaUI.SetActive(false);
        }

        if (spriteFrente != null)
        {
            spriteRenderer.sprite = spriteFrente;
        }

        if (jugador == null && GameObject.FindGameObjectWithTag("Player") != null)
        {
            jugador = GameObject.FindGameObjectWithTag("Player").transform;
        }

        StartCoroutine(RutinaDeCombate());
    }

    void Update()
    {
        if (jugador == null || estaMuerto) return;
        MirarAlJugador();
    }

    void MirarAlJugador()
    {
        float diferenciaX = jugador.position.x - transform.position.x;

        if (diferenciaX > margenCentro)
        {
            spriteRenderer.sprite = spriteDerechaInferior;
        }
        else if (diferenciaX < -margenCentro)
        {
            spriteRenderer.sprite = spriteIzquierdaInferior;
        }
        else
        {
            spriteRenderer.sprite = spriteFrente;
        }
    }

    IEnumerator RutinaDeCombate()
    {
        yield return new WaitForSeconds(1.5f);

        while (vidaActual > 0 && !estaMuerto)
        {
            if (jugador != null)
            {
                int ataque = Random.Range(0, 3);

                if (ataque == 0)
                {
                    yield return StartCoroutine(AtaqueEspiral(36, 18f));
                }
                else if (ataque == 1)
                {
                    yield return StartCoroutine(AtaqueEscopetaCaotica(12, 35f));
                }
                else
                {
                    yield return StartCoroutine(AtaqueCortinaConHueco(14, anchoArenaCortina));
                }
            }

            yield return new WaitForSeconds(tiempoEntreAtaques);
        }
    }

    IEnumerator AtaqueEspiral(int totalBalas, float velocidadGiro)
    {
        float anguloActual = 0f;

        for (int i = 0; i < totalBalas; i++)
        {
            if (estaMuerto) yield break; // Corta el ataque si muere a mitad de la espiral

            Instantiate(prefabBala, puntoDisparo.position, Quaternion.Euler(0, 0, anguloActual));
            SonarDisparoRapido();
            anguloActual += velocidadGiro;
            yield return new WaitForSeconds(0.05f);
        }
    }

    IEnumerator AtaqueEscopetaCaotica(int cantidadBalas, float dispersionAngulo)
    {
        if (estaMuerto) yield break;

        Vector2 dir = (jugador.position - puntoDisparo.position).normalized;
        float anguloCentral = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        AudioManager.Instancia?.SonarDisparoFuerte();

        for (int i = 0; i < cantidadBalas; i++)
        {
            float anguloAleatorio = anguloCentral + Random.Range(-dispersionAngulo / 2f, dispersionAngulo / 2f);
            GameObject nuevaBala = Instantiate(prefabBala, puntoDisparo.position, Quaternion.Euler(0, 0, anguloAleatorio));

            BalaJefe scriptBala = nuevaBala.GetComponent<BalaJefe>();
            if (scriptBala != null)
            {
                scriptBala.velocidad = Random.Range(4.5f, 8.5f);
            }
        }

        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator AtaqueCortinaConHueco(int columnas, float anchoArena)
    {
        if (estaMuerto) yield break;

        int columnaSegura = Random.Range(2, columnas - 2);
        float espacioEntreBalas = anchoArena / columnas;
        float inicioX = puntoDisparo.position.x - (anchoArena / 2f);

        AudioManager.Instancia?.SonarCortina();

        for (int i = 0; i < columnas; i++)
        {
            if (i == columnaSegura || i == columnaSegura + 1) continue;

            Vector3 posicionSalida = new Vector3(inicioX + (i * espacioEntreBalas), puntoDisparo.position.y, 0);
            Instantiate(prefabBala, posicionSalida, Quaternion.Euler(0, 0, -90f));
        }

        yield return new WaitForSeconds(0.6f);
    }

    void SonarDisparoRapido()
    {
        if (Time.time < proximoSonidoDisparo) return;

        proximoSonidoDisparo = Time.time + espaciadoSonidoDisparo;
        AudioManager.Instancia?.SonarDisparo();
    }

    public void RecibirDano(float cantidad)
    {
        if (estaMuerto) return;

        vidaActual -= cantidad;

        if (barraVidaUI != null)
        {
            barraVidaUI.value = vidaActual;
        }

        if (vidaActual <= 0)
        {
            StartCoroutine(SecuenciaVictoria());
        }
    }

    // Secuencia al derrotar al jefe: oculta al jefe, muestra victoria y espera 3 segundos
    IEnumerator SecuenciaVictoria()
{
    estaMuerto = true;
    StopAllCoroutines();

    if (barraVidaUI != null) barraVidaUI.gameObject.SetActive(false);
    if (spriteRenderer != null) spriteRenderer.enabled = false;

    Collider2D col = GetComponent<Collider2D>();
    if (col != null) col.enabled = false;

    if (pantallaVictoriaUI != null)
    {
        pantallaVictoriaUI.SetActive(true);
    }

    yield return new WaitForSecondsRealtime(3f);

    Time.timeScale = 1f;
    SceneManager.LoadScene(nombreEscenaCreditos.Trim());
}
}