using System.Collections;
using UnityEngine;
using TMPro;

public class POIManager : MonoBehaviour
{
    public static POIManager instance;

    [Header("--- Configuración de Tiempos ---")]
    [Tooltip("Tiempo en segundos entre cada LETRA (efecto máquina de escribir)")]
    public float velocidadLetra = 0.03f;

    [Tooltip("Pausa en segundos entre un paso y el siguiente")]
    public float tiempoEntreCampos = 0.4f;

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

    private Coroutine animacionTextoCoroutine;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        CerrarPaneles();
    }

    public void MostrarInformacion(POIPin pin)
    {
        // Detiene de forma absoluta la animación previa si existía
        if (animacionTextoCoroutine != null)
        {
            StopCoroutine(animacionTextoCoroutine);
            animacionTextoCoroutine = null;
        }

        // Inicia la corrutina limpiamente
        animacionTextoCoroutine = StartCoroutine(SecuenciaMostrarInformacionSimultanea(pin));
    }

    private IEnumerator SecuenciaMostrarInformacionSimultanea(POIPin pin)
    {
        // 1. Limpieza estricta de textos
        LimpiarTextos();

        // 2. Encender y posicionar Canvas Resumido
        if (panelResumidoUI != null)
        {
            panelResumidoUI.transform.position = pin.transform.position + pin.uiOffset;
            panelResumidoUI.transform.rotation = pin.transform.rotation;
            panelResumidoUI.SetActive(true);
        }

        // 3. Encender Canvas Detallado
        if (panelDetalladoUI != null)
        {
            panelDetalladoUI.SetActive(true);
        }

        // 4. ANIMACIÓN SIMULTÁNEA CONTROLADA

        // Paso 1: Títulos
        Coroutine c1 = StartCoroutine(EscribirTextoSecuencial(textoResumidoNombre, pin.nombrePOI));
        Coroutine c2 = (textoTituloDetalle != null && textoTituloDetalle != textoResumidoNombre)
            ? StartCoroutine(EscribirTextoSecuencial(textoTituloDetalle, pin.nombrePOI))
            : null;

        if (c1 != null) yield return c1;
        if (c2 != null) yield return c2;
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Paso 2: Ubicación y Función Satelital
        Coroutine cUbi = StartCoroutine(EscribirTextoSecuencial(textoResumidoUbicacion, "Ubicación: " + pin.ubicacion));
        Coroutine cSat = StartCoroutine(EscribirTextoSecuencial(textoFuncionSatelite, pin.funcionSatelite));

        if (cUbi != null) yield return cUbi;
        if (cSat != null) yield return cSat;
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Paso 3: Clima y Atractivo VR
        Coroutine cCli = StartCoroutine(EscribirTextoSecuencial(textoResumidoClima, "Clima: " + pin.clima));
        Coroutine cVR = StartCoroutine(EscribirTextoSecuencial(textoAtractivoVR, pin.meAtractivoVR));

        if (cCli != null) yield return cCli;
        if (cVR != null) yield return cVR;
    }

    private IEnumerator EscribirTextoSecuencial(TextMeshProUGUI elementoTexto, string textoCompleto)
    {
        if (elementoTexto == null || string.IsNullOrEmpty(textoCompleto)) yield break;

        elementoTexto.text = "";

        // Construimos el texto letra a letra sin solapamientos
        for (int i = 0; i < textoCompleto.Length; i++)
        {
            elementoTexto.text = textoCompleto.Substring(0, i + 1);
            yield return new WaitForSeconds(velocidadLetra);
        }
    }

    private void LimpiarTextos()
    {
        if (textoResumidoNombre != null) textoResumidoNombre.text = "";
        if (textoResumidoUbicacion != null) textoResumidoUbicacion.text = "";
        if (textoResumidoClima != null) textoResumidoClima.text = "";

        if (textoTituloDetalle != null) textoTituloDetalle.text = "";
        if (textoFuncionSatelite != null) textoFuncionSatelite.text = "";
        if (textoAtractivoVR != null) textoAtractivoVR.text = "";
    }

    public void CerrarPaneles()
    {
        if (animacionTextoCoroutine != null)
        {
            StopCoroutine(animacionTextoCoroutine);
            animacionTextoCoroutine = null;
        }

        LimpiarTextos();

        if (panelResumidoUI != null) panelResumidoUI.SetActive(false);
        if (panelDetalladoUI != null) panelDetalladoUI.SetActive(false);
    }
}