using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class POIManager : MonoBehaviour
{
    public static POIManager instance;

    [Header("Panel de Interfaz VR")]
    public GameObject panelInformacionUI;

    [Header("Elementos del Panel")]
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoUbicacion;
    public TextMeshProUGUI textoClima;
    public TextMeshProUGUI textoFuncion;
    public TextMeshProUGUI textoAtractivoVR;
    public Image visorImagenHD;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // El panel inicia oculto hasta presionar un pin
        if (panelInformacionUI != null)
        {
            panelInformacionUI.SetActive(false);
        }
    }

    // Muestra los datos del pin presionado
    public void MostrarInformacion(POIPin pin)
    {
        // Encender el Canvas/Panel si estaba invisible u oculto
        if (panelInformacionUI != null)
        {
            panelInformacionUI.SetActive(true);
        }

        // Asignar los datos del pin seleccionado a los textos del Canvas
        if (textoNombre != null) textoNombre.text = pin.nombrePOI;
        if (textoUbicacion != null) textoUbicacion.text = "Ubicación: " + pin.ubicacion;
        if (textoClima != null) textoClima.text = "Clima: " + pin.clima;
        if (textoFuncion != null) textoFuncion.text = pin.funcionSatelite;
        if (textoAtractivoVR != null) textoAtractivoVR.text = pin.atractivoVR;

        if (visorImagenHD != null && pin.imagenAltaResolucion != null)
        {
            visorImagenHD.sprite = pin.imagenAltaResolucion;
        }
    }

    // Método para conectar a un botón de 'Cerrar' en la UI
    public void CerrarPanel()
    {
        if (panelInformacionUI != null)
        {
            panelInformacionUI.SetActive(false);
        }
    }
}