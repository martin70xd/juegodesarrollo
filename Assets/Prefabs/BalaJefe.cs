using UnityEngine;

public class BalaJefe : MonoBehaviour
{
    public float velocidad = 7f;
    public float tiempoDeVida = 5f;
    public int dano = 1;

    void Start()
    {
        // Destruye la bala a los 5 segundos para no llenar la memoria
        Destroy(gameObject, tiempoDeVida);
    }

    void Update()
    {
        // Mueve la bala en línea recta hacia adelante
        transform.Translate(Vector2.right * velocidad * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Si toca al jugador cenital (pelea del jefe), le hace daño
        TopDownPlayer jugadorCenital = collision.GetComponent<TopDownPlayer>();
        if (jugadorCenital != null)
        {
            jugadorCenital.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        // Si toca al jugador
        if (collision.CompareTag("Player"))
        {
            PlayerController jugador = collision.GetComponent<PlayerController>();
            if (jugador != null)
            {
                float direccion = collision.transform.position.x < transform.position.x ? -1f : 1f;
                jugador.RecibirDano(dano, direccion);
            }

            Destroy(gameObject);
        }
        // Si toca una pared
        else if (collision.CompareTag("Pared"))
        {
            Destroy(gameObject);
        }
    }
}