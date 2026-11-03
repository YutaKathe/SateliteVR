using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class POIManager : MonoBehaviour
{
    public static POIManager instance;

    [Header("--- Canvas 1: Panel Resumido (Junto al Pin) ---")]
    public GameObject panelResumidoUI;
    public TextMeshProUGUI textoResumidoNombre;
    public TextMeshProUGUI textoResumidoUbicacion;
    public TextMeshProUGUI textoResumidoClima;

    [Header("--- Canvas 2: Panel General Detallado (Cuadro Grande) ---")]
    public GameObject panelDetalladoUI;
    public TextMeshProUGUI textoTituloDetalle;
    public TextMeshProUGUI textoFuncionSatelite;
    public TextMeshProUGUI textoAtractivoVR;
    public Image visorImagenHD;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Ocultar ambos paneles al iniciar la escena
        CerrarPaneles();
    }

    public void MostrarInformacion(POIPin pin)
    {
        
        // 1. GESTIÓN DEL CANVAS RESUMIDO (Junto al Pin)
        
        if (panelResumidoUI != null)
        {
            // Posiciona el canvas resumido en las coordenadas del pin + offset
            panelResumidoUI.transform.position = pin.transform.position + pin.uiOffset;
            panelResumidoUI.transform.rotation = pin.transform.rotation;

            // Inyecta datos resumidos
            if (textoResumidoNombre != null) textoResumidoNombre.text = pin.nombrePOI;
            if (textoResumidoUbicacion != null) textoResumidoUbicacion.text = pin.ubicacion;
            if (textoResumidoClima != null) textoResumidoClima.text = pin.clima;

            panelResumidoUI.SetActive(true);
        }

        
        // 2. GESTIÓN DEL CANVAS GENERAL (Pantalla Grande)
        
        if (panelDetalladoUI != null)
        {
            // Inyecta datos extensos e imágenes
            if (textoTituloDetalle != null) textoTituloDetalle.text = pin.nombrePOI;
            if (textoFuncionSatelite != null) textoFuncionSatelite.text = pin.funcionSatelite;
            if (textoAtractivoVR != null) textoAtractivoVR.text = pin.atractivoVR;

            if (visorImagenHD != null && pin.imagenAltaResolucion != null)
            {
                visorImagenHD.sprite = pin.imagenAltaResolucion;
            }

            panelDetalladoUI.SetActive(true);
        }
    }

    public void CerrarPaneles()
    {
        if (panelResumidoUI != null) panelResumidoUI.SetActive(false);
        if (panelDetalladoUI != null) panelDetalladoUI.SetActive(false);
    }
}