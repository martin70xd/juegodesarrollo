using UnityEngine;

public class PlayerShooter : MonoBehaviour
{
    [Header("Referencias")]
    public GameObject prefabBalaJugador;
    public Transform puntoDisparo; // El objeto hijo que creaste en el Paso 2

    [Header("Ajustes de Disparo")]
    public float cadenciaDisparo = 0.2f; // Tiempo entre balas (0.2 = 5 balas por segundo)
    private float siguienteDisparo = 0f;
    private Camera camaraPrincipal;

    void Start()
    {
        camaraPrincipal = Camera.main;
    }

    void Update()
    {
        ApuntarAlMouse();

        // Dispara al mantener presionado el Clic Izquierdo (Button 0)
        if (Input.GetMouseButton(0) && Time.time >= siguienteDisparo)
        {
            Disparar();
            siguienteDisparo = Time.time + cadenciaDisparo;
        }
    }

    void ApuntarAlMouse()
    {
        // Obtiene la posición del cursor en el mundo 2D
        Vector3 posicionMouse = camaraPrincipal.ScreenToWorldPoint(Input.mousePosition);
        posicionMouse.z = 0f;

        // Calcula el ángulo desde el jugador hacia el ratón
        Vector2 direccion = (posicionMouse - transform.position).normalized;
        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;

        // Coloca y rota el punto de disparo orbitando alrededor del jugador
        puntoDisparo.position = transform.position + (Vector3)(direccion * 0.6f);
        puntoDisparo.rotation = Quaternion.Euler(0, 0, angulo);
    }

    void Disparar()
    {
        Instantiate(prefabBalaJugador, puntoDisparo.position, puntoDisparo.rotation);
    }
}