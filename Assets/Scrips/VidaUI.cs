using UnityEngine;
using TMPro;

public class VidaUI : MonoBehaviour
{
    [SerializeField] private TMP_Text textoVida;

    public void ActualizarVida(int vidaActual)
    {
        if (textoVida != null)
        {
            textoVida.text = "Vida restante: " + vidaActual;
        }
    }
}