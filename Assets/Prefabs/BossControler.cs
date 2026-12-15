using System.Collections;
using UnityEngine;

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

    [Header("3. Estadísticas y Tiempos")]
    public float vidaMaxima = 200f;
    public float tiempoEntreAtaques = 2.0f;
    public float anchoArenaCortina = 10f; // Ajusta esto al ancho de tu sala para el ataque de cortina

    [Header("4. Sonido")]
    [Tooltip("Segundos mínimos entre sonidos de disparo para que el patrón rápido no sature")]
    public float espaciadoSonidoDisparo = 0.12f;

    private float vidaActual;
    private SpriteRenderer spriteRenderer;
    private float proximoSonidoDisparo;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        vidaActual = vidaMaxima;

        // Empieza mirando de frente
        if (spriteFrente != null)
        {
            spriteRenderer.sprite = spriteFrente;
        }

        // Busca al jugador automáticamente si olvidaste arrastrarlo en el Inspector
        if (jugador == null && GameObject.FindGameObjectWithTag("Player") != null)
        {
            jugador = GameObject.FindGameObjectWithTag("Player").transform;
        }

        // Arranca el bucle de ataques
        StartCoroutine(RutinaDeCombate());
    }

    void Update()
    {
        if (jugador == null) return;
        MirarAlJugador();
    }

    // Cambia entre los 3 sprites dependiendo de la posición X del jugador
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

    // Elige un ataque al azar, lo ejecuta y espera antes del siguiente
    IEnumerator RutinaDeCombate()
    {
        yield return new WaitForSeconds(1.5f); // Pausa inicial antes de empezar a disparar

        while (vidaActual > 0)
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

    // PATRÓN 1: Espiral giratoria
    IEnumerator AtaqueEspiral(int totalBalas, float velocidadGiro)
    {
        float anguloActual = 0f;

        for (int i = 0; i < totalBalas; i++)
        {
            Instantiate(prefabBala, puntoDisparo.position, Quaternion.Euler(0, 0, anguloActual));
            SonarDisparoRapido();
            anguloActual += velocidadGiro;
            yield return new WaitForSeconds(0.05f);
        }
    }

    // PATRÓN 2: Escopeta con dispersión y velocidades variadas hacia el jugador
    IEnumerator AtaqueEscopetaCaotica(int cantidadBalas, float dispersionAngulo)
    {
        Vector2 dir = (jugador.position - puntoDisparo.position).normalized;
        float anguloCentral = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Las 12 balas salen en el mismo instante: un solo estruendo de escopeta
        AudioManager.Instancia?.SonarDisparoFuerte();

        for (int i = 0; i < cantidadBalas; i++)
        {
            float anguloAleatorio = anguloCentral + Random.Range(-dispersionAngulo / 2f, dispersionAngulo / 2f);
            GameObject nuevaBala = Instantiate(prefabBala, puntoDisparo.position, Quaternion.Euler(0, 0, anguloAleatorio));

            // Variar la velocidad de cada bala para que la nube se estire
            BalaJefe scriptBala = nuevaBala.GetComponent<BalaJefe>();
            if (scriptBala != null)
            {
                scriptBala.velocidad = Random.Range(4.5f, 8.5f);
            }
        }

        yield return new WaitForSeconds(0.4f);
    }

    // PATRÓN 3: Cortina horizontal con un hueco seguro para pasar
    IEnumerator AtaqueCortinaConHueco(int columnas, float anchoArena)
    {
        int columnaSegura = Random.Range(2, columnas - 2);
        float espacioEntreBalas = anchoArena / columnas;
        float inicioX = puntoDisparo.position.x - (anchoArena / 2f);

        // La cortina sale entera de golpe: un solo sonido de barrido
        AudioManager.Instancia?.SonarCortina();

        for (int i = 0; i < columnas; i++)
        {
            // Deja 2 espacios vacíos seguidos para que el jugador pueda pasar
            if (i == columnaSegura || i == columnaSegura + 1) continue;

            Vector3 posicionSalida = new Vector3(inicioX + (i * espacioEntreBalas), puntoDisparo.position.y, 0);
            Instantiate(prefabBala, posicionSalida, Quaternion.Euler(0, 0, -90f));
        }

        yield return new WaitForSeconds(0.6f);
    }

    // Sonido del disparo para los patrones de fuego rápido (espiral).
    // Suena como mucho cada "espaciadoSonidoDisparo" segundos para que no se
    // convierta en una pared de ruido cuando salen balas cada 0.05s.
    void SonarDisparoRapido()
    {
        if (Time.time < proximoSonidoDisparo) return;

        proximoSonidoDisparo = Time.time + espaciadoSonidoDisparo;
        AudioManager.Instancia?.SonarDisparo();
    }

    // Llamar a esta función cuando las balas del jugador golpeen al jefe
    public void RecibirDano(float cantidad)
    {
        vidaActual -= cantidad;

        if (vidaActual <= 0)
        {
            Debug.Log("¡Jefe derrotado!");
            Destroy(gameObject);
        }
    }
}