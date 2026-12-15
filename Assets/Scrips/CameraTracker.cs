using UnityEngine;

public class CameraTracker : MonoBehaviour
{
    [Header("Objetivo a seguir")]
    [SerializeField] private Transform target;

    [Header("Configuración de Seguimiento")]
    [SerializeField] private float smoothTime = 0.25f; // Tiempo de respuesta (más bajo = más pegada)
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f); // Altura y distancia Z

    [Header("Feel avanzado (estilo Rayman)")]
    [SerializeField] private bool camaraAvanzada = false;
    [SerializeField] private float adelanto = 2.5f;          // Cuánto mira hacia donde vas
    [SerializeField] private float suavizadoAdelanto = 3f;
    [SerializeField] private float zonaMuertaVertical = 1.6f; // No corrige el alto hasta salir de la franja

    public static CameraTracker Instancia { get; private set; }

    private Vector3 currentVelocity = Vector3.zero;
    private Vector3 posicionBase;
    private Rigidbody2D targetRb;
    private float adelantoActual;
    private float anclajeY;
    private float shakeTiempo;
    private float shakeDuracion;
    private float shakeFuerza;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        posicionBase = transform.position;
        if (target != null)
        {
            anclajeY = target.position.y + offset.y;
            targetRb = target.GetComponent<Rigidbody2D>();
        }
    }

    /// Sacudida de cámara para impactos. Se llama desde cualquier lado.
    public static void Sacudir(float fuerza, float duracion)
    {
        if (Instancia == null) return;
        Instancia.shakeFuerza = fuerza;
        Instancia.shakeDuracion = Mathf.Max(0.01f, duracion);
        Instancia.shakeTiempo = Instancia.shakeDuracion;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 deseada = camaraAvanzada ? DeseadaAvanzada() : target.position + offset;

        posicionBase = Vector3.SmoothDamp(posicionBase, deseada, ref currentVelocity, smoothTime);
        transform.position = posicionBase + DesplazamientoShake();
    }

    private Vector3 DeseadaAvanzada()
    {
        float velocidadX = targetRb != null ? targetRb.linearVelocity.x : 0f;
        float objetivoAdelanto = Mathf.Abs(velocidadX) > 0.5f ? Mathf.Sign(velocidadX) * adelanto : 0f;
        adelantoActual = Mathf.Lerp(adelantoActual, objetivoAdelanto, Time.unscaledDeltaTime * suavizadoAdelanto);

        // Zona muerta vertical: la cámara acompaña en saltos cortos sin marear
        float deseadaY = target.position.y + offset.y;
        if (deseadaY > anclajeY + zonaMuertaVertical)
            anclajeY = deseadaY - zonaMuertaVertical;
        else if (deseadaY < anclajeY - zonaMuertaVertical)
            anclajeY = deseadaY + zonaMuertaVertical;

        return new Vector3(target.position.x + adelantoActual, anclajeY, offset.z);
    }

    private Vector3 DesplazamientoShake()
    {
        if (shakeTiempo <= 0f) return Vector3.zero;

        shakeTiempo -= Time.unscaledDeltaTime;
        float intensidad = Mathf.Clamp01(shakeTiempo / shakeDuracion) * shakeFuerza;
        return (Vector3)(Random.insideUnitCircle * intensidad);
    }
}
