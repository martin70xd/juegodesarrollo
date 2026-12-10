using UnityEngine;

public class CameraTracker : MonoBehaviour
{
    [Header("Objetivo a seguir")]
    [SerializeField] private Transform target;

    [Header("Configuración de Seguimiento")]
    [SerializeField] private float smoothTime = 0.25f; // Tiempo de respuesta (más bajo = más pegada)
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f); // Altura y distancia Z

    private Vector3 currentVelocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        // Posición deseada respetando el desfase (offset)
        Vector3 targetPosition = target.position + offset;

        // Desplazamiento suave usando interpolación
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, smoothTime);
    }
}