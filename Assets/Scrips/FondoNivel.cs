using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Arma el fondo del nivel 1 en tiempo de ejecución con la misma imagen del
/// menú (una composición completa: estrellas + ciudad + agua). Al ser una sola
/// capa no hay costuras ni saltos de escala entre capas.
///
/// Así el fondo no depende de tener la escena armada a mano: al dar Play se
/// rehace solo. Si la escena ya trae el fondo nuevo (por el menú del editor),
/// no toca nada.
/// </summary>
public class FondoNivel : MonoBehaviour
{
    private static readonly string[] EscenasJuego = { "Level 1", "Level 2" };
    private const string Recurso = "Fondos/Skyline";
    private const string MarcaCapa = "Capa_CieloMenu";
    private const string MarcaEditor = "Capa_Cielo"; // nombre que usa LevelBuilder

    [Header("Encuadre")]
    [Tooltip("Alto de cada copia, en unidades de mundo")]
    public float altoCopia = 20f;
    [Tooltip("Dónde apoya el borde inferior del fondo")]
    public float yInferior = -4f;
    public float xInicial = -30f;
    public int copias = 12;
    public int ordenSorting = -60;

    [Header("Parallax")]
    [Tooltip("1 = fijo con la cámara, 0 = fijo en el mundo. Cerca de 1 se mueve poco.")]
    [Range(0f, 1f)] public float factor = 0.96f;

    [Header("Color")]
    public Color tinte = new Color(0.92f, 0.92f, 1f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (System.Array.IndexOf(EscenasJuego, escena) < 0) return;
        if (FindAnyObjectByType<FondoNivel>() != null) return;

        var go = new GameObject("FondoNivel");
        go.AddComponent<FondoNivel>();
    }

    private void Start()
    {
        Construir();
    }

    private void Construir()
    {
        Sprite sprite = Resources.Load<Sprite>(Recurso);
        if (sprite == null)
        {
            Debug.LogWarning("FondoNivel: falta Assets/Resources/" + Recurso + ".png");
            return;
        }

        GameObject parallax = GameObject.Find("Parallax");
        if (parallax == null) parallax = new GameObject("Parallax");

        // Si el fondo nuevo ya está armado en la escena, no se duplica
        if (parallax.transform.Find(MarcaCapa) != null) return;
        if (parallax.transform.Find(MarcaEditor) != null) return;

        // Se apaga el fondo viejo (el set de varias capas)
        for (int i = parallax.transform.childCount - 1; i >= 0; i--)
            parallax.transform.GetChild(i).gameObject.SetActive(false);

        float escala = altoCopia / Mathf.Max(0.01f, sprite.bounds.size.y);
        float anchoCopia = sprite.bounds.size.x * escala;

        var contenedor = new GameObject(MarcaCapa);
        contenedor.transform.SetParent(parallax.transform, false);
        contenedor.transform.position = new Vector3(xInicial, yInferior + altoCopia * 0.5f, 0f);

        for (int i = 0; i < copias; i++)
        {
            var copia = new GameObject("Cielo_" + i);
            copia.transform.SetParent(contenedor.transform, false);
            copia.transform.localPosition = new Vector3(anchoCopia * 0.5f + i * anchoCopia, 0f, 0f);

            // Espejadas una sí y una no: la unión entre copias no se nota
            copia.transform.localScale = new Vector3(i % 2 == 0 ? escala : -escala, escala, 1f);

            var render = copia.AddComponent<SpriteRenderer>();
            render.sprite = sprite;
            render.color = tinte;
            render.sortingOrder = ordenSorting;
        }

        var drift = contenedor.AddComponent<ParallaxDrift>();
        drift.cameraTransform = Camera.main != null ? Camera.main.transform : null;
        drift.factor = factor;
    }
}
