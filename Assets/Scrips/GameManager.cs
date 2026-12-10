using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instancia { get; private set; }

    [Header("Economía NeoFrenesí")]
    public int neoCredsTotales;

    void Awake()
    {
        // Patrón Singleton para que solo exista un GameManager
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);

        // Cargar monedas guardadas previamente (0 por defecto si es partida nueva)
        neoCredsTotales = PlayerPrefs.GetInt("NeoCredsGuardados", 0);
        Debug.Log("Partida cargada. NeoCreds disponibles: " + neoCredsTotales);
    }

    public void SumarMonedas(int cantidad)
    {
        neoCredsTotales += cantidad;

        // Guardar automáticamente en disco
        PlayerPrefs.SetInt("NeoCredsGuardados", neoCredsTotales);
        PlayerPrefs.Save();

        Debug.Log("¡+ " + cantidad + " NeoCred recolectado! Total actual: " + neoCredsTotales);
    }

    // Método opcional por si quieres resetear tus monedas en pruebas
    [ContextMenu("Reiniciar Monedas Guardadas")]
    public void ResetearMonedas()
    {
        PlayerPrefs.DeleteKey("NeoCredsGuardados");
        neoCredsTotales = 0;
        PlayerPrefs.Save();
        Debug.Log("Monedas reiniciadas a 0.");
    }
}