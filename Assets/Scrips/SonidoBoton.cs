using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Sonidito de interfaz: suena al pasar por encima o al seleccionar con el
/// teclado. Se agrega a los botones que se crean desde código.
/// </summary>
public class SonidoBoton : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [Tooltip("Suena también al llegar con el teclado o el mando")]
    public bool alSeleccionar = true;

    public void OnPointerEnter(PointerEventData eventData)
    {
        AudioManager.Instancia?.SonarHover();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (alSeleccionar) AudioManager.Instancia?.SonarHover();
    }
}
