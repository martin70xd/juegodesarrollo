using UnityEngine;

/// <summary>
/// Mueve una capa del fondo más despacio que la cámara para dar sensación de
/// profundidad. factor = 1 la deja fija en el mundo, factor = 0 la pega a la cámara.
/// </summary>
public class ParallaxDrift : MonoBehaviour
{
    public Transform cameraTransform;
    [Range(0f, 1f)] public float factor = 0.9f;

    private float baseX;

    private void Start()
    {
        baseX = transform.position.x;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;

        Vector3 position = transform.position;
        position.x = baseX + cameraTransform.position.x * (1f - factor);
        transform.position = position;
    }
}
