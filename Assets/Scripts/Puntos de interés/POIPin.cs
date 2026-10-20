using UnityEngine;
using UnityEngine.EventSystems;

public class POIPin : MonoBehaviour, IPointerClickHandler
{
    [Header("Información del Punto de Interés")]
    public string nombrePOI;              // Ej: Desierto de Atacama
    public string ubicacion;              // Ej: Antofagasta / Atacama
    public string clima;                  // Ej: Soleado, 25°C

    [TextArea(3, 5)]
    public string funcionSatelite;        // Ej: Control de radiación y minerales

    [TextArea(3, 5)]
    public string atractivoVR;            // Ej: Tonos rojizos y dorados

    public Sprite imagenAltaResolucion;    // Foto del paisaje

    // Se ejecuta al hacer clic / presionar con el rayo VR sobre el pin
    public void OnPointerClick(PointerEventData eventData)
    {
        if (POIManager.instance != null)
        {
            POIManager.instance.MostrarInformacion(this);
        }
    }
}