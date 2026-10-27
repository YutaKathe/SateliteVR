using UnityEngine;
using UnityEngine.EventSystems;

public class POIPin : MonoBehaviour, IPointerClickHandler
{
    [Header("Información del Punto de Interés")]
    public string nombrePOI;              // Ej: Desierto de Atacama & Valle de la Luna
    public string ubicacion;              // Ej: Antofagasta / Atacama
    public string clima;                  // Ej: Día despejado con sol, 20°C a 30°C

    [TextArea(3, 5)]
    public string funcionSatelite;        // Ej: Vista del control de la radiación solar...

    [TextArea(3, 5)]
    public string atractivoVR;            // Ej: Contraste de tonos rojizos y dorados...

    public Sprite imagenAltaResolucion;    // Foto del paisaje HD

    // 1. Método directo de física (Clic izquierdo con mouse o Raycast 3D)
    private void OnMouseDown()
    {
        ActivarInformacion();
    }

    // 2. Método de eventos UI (Para punteros y rayos VR con EventSystem)
    public void OnPointerClick(PointerEventData eventData)
    {
        ActivarInformacion();
    }

    private void ActivarInformacion()
    {
        if (POIManager.instance != null)
        {
            POIManager.instance.MostrarInformacion(this);
            Debug.Log("Cargando información del Pin: " + nombrePOI);
        }
        else
        {
            Debug.LogError("No se encontró el POIManager en la escena. Asegúrate de asignarlo al Canvas o a un GameObject activo.");
        }
    }
}