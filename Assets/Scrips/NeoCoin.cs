using UnityEngine;

public class NeoCoin : MonoBehaviour
{
    [Header("Valor")]
    [SerializeField] private int valor = 1;

    [Header("Efecto Cyberpunk")]
    [SerializeField] private float velocidadRotacion = 180f; // Giro sobre su eje Y
    [SerializeField] private float frecuenciaFlotacion = 3f;  // Ritmo de subida y bajada
    [SerializeField] private float amplitudFlotacion = 0.12f; // Altura del flotado

    private Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        // 1. Giro constante en el eje Y (da volumen 3D al sprite en 2D)
        transform.Rotate(0f, velocidadRotacion * Time.deltaTime, 0f);

        // 2. Flotación suave vertical
        float nuevaY = posicionInicial.y + Mathf.Sin(Time.time * frecuenciaFlotacion) * amplitudFlotacion;
        transform.position = new Vector3(transform.position.x, nuevaY, transform.position.z);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Verifica si quien la toca es el jugador
        if (collision.GetComponent<PlayerController>() != null || collision.CompareTag("Player"))
        {
            // Sumar y guardar las monedas en el inventario global
            GameManager.Instancia.SumarMonedas(valor);

            // Destruir la moneda recogida
            Destroy(gameObject);
        }
    }
}