using UnityEngine;

public class BalaJugador : MonoBehaviour
{
    public float velocidad = 14f; // Más rápida que las del jefe
    public float tiempoDeVida = 3f;
    public float dano = 10f;

    void Start()
    {
        Destroy(gameObject, tiempoDeVida);
    }

    void Update()
    {
        transform.Translate(Vector2.right * velocidad * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Si toca al jefe (asegúrate de que el Boss tenga el Tag "Boss" o busca su componente)
        BossController jefe = collision.GetComponent<BossController>();
        if (jefe != null)
        {
            jefe.RecibirDano(dano);
            Destroy(gameObject);
        }
        // Si choca con una pared
        else if (collision.CompareTag("Pared"))
        {
            Destroy(gameObject);
        }
    }
}