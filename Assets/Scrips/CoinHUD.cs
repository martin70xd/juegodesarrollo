using TMPro;
using UnityEngine;

/// <summary>
/// Muestra en pantalla las NeoCreds que lleva el jugador.
/// </summary>
public class CoinHUD : MonoBehaviour
{
    public TextMeshProUGUI texto;
    public string prefijo = "◈ ";

    private int ultimoValor = -1;

    private void Update()
    {
        if (texto == null || GameManager.Instancia == null) return;

        int total = GameManager.Instancia.neoCredsTotales;
        if (total == ultimoValor) return;

        ultimoValor = total;
        texto.text = prefijo + total;
    }
}
