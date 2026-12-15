using System.Collections;
using UnityEngine;

/// <summary>
/// Moneda coleccionable: gira y flota sola, y al tocarla suma NeoCreds,
/// suena y desaparece con un pequeño estallido de escala.
/// </summary>
public class NeoCoin : MonoBehaviour
{
    [Header("Valor")]
    [SerializeField] private int valor = 1;

    [Header("Efecto Cyberpunk")]
    [SerializeField] private float velocidadRotacion = 180f;   // Giro sobre su eje Y
    [SerializeField] private float frecuenciaFlotacion = 3f;   // Ritmo de subida y bajada
    [SerializeField] private float amplitudFlotacion = 0.12f;  // Altura del flotado

    [Header("Recogida")]
    [Tooltip("Duración del estallido antes de desaparecer (segundos)")]
    [SerializeField] private float duracionRecogida = 0.14f;
    [Tooltip("Cuánto crece antes de apagarse")]
    [SerializeField] private float crecimientoRecogida = 0.6f;

    private Vector3 posicionInicial;
    private SpriteRenderer sprite;
    private bool recogida;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        posicionInicial = transform.position;
    }

    private void Update()
    {
        if (recogida) return;

        // 1. Giro constante en el eje Y (da volumen 3D al sprite en 2D)
        transform.Rotate(0f, velocidadRotacion * Time.deltaTime, 0f);

        // 2. Flotación suave vertical
        float nuevaY = posicionInicial.y + Mathf.Sin(Time.time * frecuenciaFlotacion) * amplitudFlotacion;
        transform.position = new Vector3(transform.position.x, nuevaY, transform.position.z);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (recogida) return;

        // Verifica si quien la toca es el jugador
        PlayerController jugador = collision.GetComponent<PlayerController>();
        if (jugador == null && !collision.CompareTag("Player")) return;

        recogida = true;

        // Sumar y guardar las monedas en el inventario global
        GameManager.Instancia?.SumarMonedas(valor);
        AudioManager.Instancia?.SonarMoneda();

        StartCoroutine(Recoger());
    }

    private IEnumerator Recoger()
    {
        // Se apaga el trigger ya mismo para que no vuelva a contar
        Collider2D colisionador = GetComponent<Collider2D>();
        if (colisionador != null) colisionador.enabled = false;

        Vector3 escalaInicial = transform.localScale;
        Color colorInicial = sprite != null ? sprite.color : Color.white;
        float transcurrido = 0f;

        while (transcurrido < duracionRecogida)
        {
            transcurrido += Time.deltaTime;
            float k = Mathf.Clamp01(transcurrido / duracionRecogida);

            transform.localScale = escalaInicial * (1f + crecimientoRecogida * k);
            transform.position += Vector3.up * (1.8f * Time.deltaTime);

            if (sprite != null)
                sprite.color = new Color(colorInicial.r, colorInicial.g, colorInicial.b,
                    Mathf.Lerp(colorInicial.a, 0f, k));

            yield return null;
        }

        Destroy(gameObject);
    }
}
