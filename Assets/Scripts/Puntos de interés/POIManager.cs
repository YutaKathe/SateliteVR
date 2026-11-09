using System.Collections;
using UnityEngine;
using TMPro;

public class POIManager : MonoBehaviour
{
    public static POIManager instance;

    [Header("--- Configuración de Tiempos ---")]
    [Tooltip("Tiempo en segundos entre cada LETRA (efecto máquina de escribir)")]
    public float velocidadLetra = 0.03f;

    [Tooltip("Pausa en segundos entre un CAMPO de texto y el siguiente")]
    public float tiempoEntreCampos = 0.5f;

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
        if (animacionTextoCoroutine != null)
        {
            StopCoroutine(animacionTextoCoroutine);
        }

        animacionTextoCoroutine = StartCoroutine(SecuenciaMostrarInformacion(pin));
    }

    private IEnumerator SecuenciaMostrarInformacion(POIPin pin)
    {
        // 1. Limpieza inicial de campos
        LimpiarTextos();

        // 2. Activar y posicionar Canvas Resumido
        if (panelResumidoUI != null)
        {
            panelResumidoUI.transform.position = pin.transform.position + pin.uiOffset;
            panelResumidoUI.transform.rotation = pin.transform.rotation;
            panelResumidoUI.SetActive(true);
        }

        // 3. Activar Canvas Detallado
        if (panelDetalladoUI != null)
        {
            panelDetalladoUI.SetActive(true);
        }

        // 4. Secuencia letra por letra de cada campo
        // Título / Nombre (Aparece en ambos Canvas a la vez)
        yield return StartCoroutine(EscribirTextoSecuencial(textoResumidoNombre, pin.nombrePOI));
        if (textoTituloDetalle != null) textoTituloDetalle.text = pin.nombrePOI;
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Ubicación
        yield return StartCoroutine(EscribirTextoSecuencial(textoResumidoUbicacion, "Ubicación: " + pin.ubicacion));
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Clima
        yield return StartCoroutine(EscribirTextoSecuencial(textoResumidoClima, "Clima: " + pin.clima));
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Función Satelital
        yield return StartCoroutine(EscribirTextoSecuencial(textoFuncionSatelite, pin.funcionSatelite));
        yield return new WaitForSeconds(tiempoEntreCampos);

        // Atractivo VR
        yield return StartCoroutine(EscribirTextoSecuencial(textoAtractivoVR, pin.meAtractivoVR));
    }

    // Corrutina auxiliar que escribe un texto letra por letra
    private IEnumerator EscribirTextoSecuencial(TextMeshProUGUI elementoTexto, string textoCompleto)
    {
        if (elementoTexto == null || string.IsNullOrEmpty(textoCompleto)) yield break;

        elementoTexto.text = "";
        foreach (char letra in textoCompleto)
        {
            elementoTexto.text += letra;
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
        }

        LimpiarTextos();

        if (panelResumidoUI != null) panelResumidoUI.SetActive(false);
        if (panelDetalladoUI != null) panelDetalladoUI.SetActive(false);
    }
}