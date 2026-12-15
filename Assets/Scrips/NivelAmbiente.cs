using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vida ambiental del nivel: polvo flotando que acompaña a la cámara,
/// pantallas del fondo que parpadean y bordes neón que pulsan suave.
/// </summary>
public class NivelAmbiente : MonoBehaviour
{
    [Header("Polvo flotante")]
    public Sprite polvo;
    public int cantidad = 45;
    public Color[] colores =
    {
        new Color(0.35f, 1f, 0.8f, 0.35f),
        new Color(0.75f, 0.55f, 1f, 0.30f),
        new Color(0.6f, 0.9f, 1f, 0.25f),
    };
    public Vector2 velocidad = new Vector2(0.25f, 1.1f);
    public Vector2 tamano = new Vector2(0.07f, 0.20f);

    [Header("Pantallas del fondo")]
    public SpriteRenderer[] pantallas;
    public float parpadeoVelocidad = 5f;

    [Header("Bordes neón")]
    public SpriteRenderer[] bordes;
    public float pulsoVelocidad = 0.35f;
    public float pulsoCantidad = 0.22f;

    private readonly List<Particula> particulas = new List<Particula>();
    private Transform camara;
    private Color[] coloresBorde;

    private class Particula
    {
        public Transform transform;
        public float velocidad;
        public float fase;
        public float amplitud;
        public float x;
    }

    private void Start()
    {
        camara = Camera.main != null ? Camera.main.transform : null;

        if (bordes != null && bordes.Length > 0)
        {
            coloresBorde = new Color[bordes.Length];
            for (int i = 0; i < bordes.Length; i++)
                if (bordes[i] != null) coloresBorde[i] = bordes[i].color;
        }

        CrearPolvo();
    }

    private void Update()
    {
        MoverPolvo();
        AnimarPantallas();
        PulsarBordes();
    }

    // ------------------------------------------------------------- polvo

    private void CrearPolvo()
    {
        if (polvo == null || cantidad <= 0) return;

        Vector3 centro = camara != null ? camara.position : transform.position;

        for (int i = 0; i < cantidad; i++)
        {
            var go = new GameObject("Polvo");
            go.transform.SetParent(transform, true);

            float x = centro.x + Random.Range(-14f, 14f);
            float y = centro.y + Random.Range(-8f, 8f);
            go.transform.position = new Vector3(x, y, 0f);

            float escala = Random.Range(tamano.x, tamano.y);
            go.transform.localScale = Vector3.one * escala;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = polvo;
            sr.sortingOrder = -2;

            Color color = colores != null && colores.Length > 0
                ? colores[Random.Range(0, colores.Length)]
                : new Color(1f, 1f, 1f, 0.3f);
            color.a *= Random.Range(0.5f, 1f);
            sr.color = color;

            particulas.Add(new Particula
            {
                transform = go.transform,
                velocidad = Random.Range(velocidad.x, velocidad.y),
                fase = Random.Range(0f, Mathf.PI * 2f),
                amplitud = Random.Range(0.1f, 0.6f),
                x = x,
            });
        }
    }

    private void MoverPolvo()
    {
        if (particulas.Count == 0) return;

        float camY = camara != null ? camara.position.y : 0f;
        float camX = camara != null ? camara.position.x : 0f;
        float t = Time.time;

        foreach (Particula p in particulas)
        {
            Vector3 pos = p.transform.position;
            pos.y += p.velocidad * Time.deltaTime;
            pos.x = p.x + Mathf.Sin(t * 0.6f + p.fase) * p.amplitud;

            // Se recicla alrededor de la cámara para que siempre haya polvo en pantalla
            if (pos.y > camY + 8f)
            {
                pos.y = camY - 8f;
                p.x = camX + Random.Range(-14f, 14f);
                pos.x = p.x;
            }

            p.transform.position = pos;
        }
    }

    // ---------------------------------------------------------- pantallas

    private void AnimarPantallas()
    {
        if (pantallas == null || pantallas.Length == 0) return;

        float t = Time.time * parpadeoVelocidad;
        for (int i = 0; i < pantallas.Length; i++)
        {
            SpriteRenderer pantalla = pantallas[i];
            if (pantalla == null) continue;

            // Parpadeo tipo tubo neón viejo
            float ruido = Mathf.PerlinNoise(t + i * 3.7f, i * 1.3f);
            Color c = pantalla.color;
            c.a = Mathf.Lerp(0.55f, 0.95f, ruido);
            pantalla.color = c;
        }
    }

    // -------------------------------------------------------------- neón

    private void PulsarBordes()
    {
        if (bordes == null || coloresBorde == null) return;

        float pulso = 1f + Mathf.Sin(Time.time * Mathf.PI * 2f * pulsoVelocidad) * pulsoCantidad;

        for (int i = 0; i < bordes.Length; i++)
        {
            if (bordes[i] == null) continue;
            Color baseColor = coloresBorde[i];
            bordes[i].color = new Color(
                Mathf.Clamp01(baseColor.r * pulso),
                Mathf.Clamp01(baseColor.g * pulso),
                Mathf.Clamp01(baseColor.b * pulso),
                baseColor.a);
        }
    }
}
