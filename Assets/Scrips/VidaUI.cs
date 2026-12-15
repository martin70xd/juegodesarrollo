using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra la vida como máscaras (estilo Hollow Knight) o, si no hay máscaras
/// configuradas, como texto (modo original, para no romper escenas viejas).
/// </summary>
public class VidaUI : MonoBehaviour
{
    [Header("Máscaras")]
    public Image[] mascaras;
    public Color colorLlena = new Color(0.30f, 1f, 0.72f);
    public Color colorVacia = new Color(1f, 1f, 1f, 0.12f);
    public float golpeEscala = 1.35f;
    public float velocidadGolpe = 9f;

    [Header("Texto (compatibilidad con el modo original)")]
    [SerializeField] private TMP_Text textoVida;

    private int ultimoValor = -1;

    public void ActualizarVida(int vidaActual)
    {
        if (mascaras != null && mascaras.Length > 0)
        {
            for (int i = 0; i < mascaras.Length; i++)
            {
                if (mascaras[i] == null) continue;
                mascaras[i].color = i < vidaActual ? colorLlena : colorVacia;
            }

            if (ultimoValor != -1 && ultimoValor != vidaActual)
            {
                foreach (Image mascara in mascaras)
                    if (mascara != null) mascara.transform.localScale = Vector3.one * golpeEscala;
            }
        }

        ultimoValor = vidaActual;

        if (textoVida != null)
            textoVida.text = "Vida restante: " + vidaActual;
    }

    private void Update()
    {
        if (mascaras == null) return;

        foreach (Image mascara in mascaras)
        {
            if (mascara == null) continue;
            Transform t = mascara.transform;
            if (t.localScale.x > 1f)
                t.localScale = Vector3.Lerp(t.localScale, Vector3.one, Time.unscaledDeltaTime * velocidadGolpe);
        }
    }
}
