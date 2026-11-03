using UnityEngine;
using UnityEngine.EventSystems;

public class POIPin : MonoBehaviour, IPointerClickHandler
{
    [Header("Posición del Canvas Flotante")]
    public Vector3 uiOffset = new Vector3(0.3f, 0.2f, 0f);

    [Header("Información Resumida (Panel junto al Pin)")]
    public string nombrePOI;
    public string ubicacion;
    public string clima;

    [Header("Información Detallada (Panel Principal Grande)")]
    [TextArea(3, 6)] public string funcionSatelite;
    [TextArea(3, 6)] public string atractivoVR;
    public Sprite imagenAltaResolucion;

    private void OnMouseDown()
    {
        ActivarInformacion();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        ActivarInformacion();
    }

    private void ActivarInformacion()
    {
        if (POIManager.instance != null)
        {
            POIManager.instance.MostrarInformacion(this);
        }
        else
        {
            Debug.LogError("No se encontró el POIManager en la escena.");
        }
    }
}