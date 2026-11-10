using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class TerminalStateManager : MonoBehaviour
{
    [Header("1. Elementos UI del Canvas")]
    [SerializeField] private GameObject screenErrorPanel;     // Pantalla con mensaje "ALERTA: FALLO EN SISTEMA"
    [SerializeField] private GameObject screenMinigamePanel;  // El panel que contiene las dos imágenes
    [SerializeField] private GameObject screenSuccessPanel;   // Pantalla "SISTEMA RESTAURADO / OPERATIVO"

    [Header("2. Iluminación y Efectos")]
    [SerializeField] private Light warningLight;
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private float strobeSpeed = 4f;         // Velocidad de parpadeo de la alarma

    [Header("3. Sonidos (Configurar en 3D Spatial)")]
    [SerializeField] private AudioSource alarmAudio;          // Sirena en bucle (Loop activado)
    [SerializeField] private AudioSource successChimeAudio;   // Sonido de confirmación/reinicio
    [SerializeField] private AudioSource machineHumAudio;     // Motor o turbina 3D que arranca

    [Header("4. Reacción 3D al Restaurar")]
    [SerializeField] private Animator worldDeviceAnimator;    // Puerta, generador o consola
    [SerializeField] private string successTriggerName = "RestoreSystem";

    private bool isSystemFailing = false;

    void Start()
    {
        // Iniciar directamente en estado de alerta (o puedes llamarlo mediante un trigger de entrada)
        TriggerAlertState();
    }

    void Update()
    {
        // Efecto de luz estroboscópica durante la alerta
        if (isSystemFailing && warningLight != null)
        {
            float pingPong = Mathf.PingPong(Time.time * strobeSpeed, 1f);
            warningLight.intensity = Mathf.Lerp(0.2f, 2.5f, pingPong);
        }
    }

    // FASE 1: Se produce el error y se prepara el minijuego
    public void TriggerAlertState()
    {
        isSystemFailing = true;

        // Configurar pantallas
        if (screenErrorPanel != null) screenErrorPanel.SetActive(true);
        if (screenMinigamePanel != null) screenMinigamePanel.SetActive(true);
        if (screenSuccessPanel != null) screenSuccessPanel.SetActive(false);

        // Luz de alarma
        if (warningLight != null)
        {
            warningLight.color = errorColor;
            warningLight.enabled = true;
        }

        // Sonido de alerta
        if (alarmAudio != null && !alarmAudio.isPlaying)
        {
            alarmAudio.loop = true;
            alarmAudio.Play();
        }
    }

    // FASE 2 y 3: Se invoca cuando las imágenes chocan en el Canvas
    public void OnMinigameResolved()
    {
        if (!isSystemFailing) return;
        isSystemFailing = false;

        StartCoroutine(ResolveSequence());
    }

    private IEnumerator ResolveSequence()
    {
        // 1. Apagar sirena y pantalla de juego
        if (alarmAudio != null) alarmAudio.Stop();
        if (screenMinigamePanel != null) screenMinigamePanel.SetActive(false);
        if (screenErrorPanel != null) screenErrorPanel.SetActive(false);

        // 2. Encender pantalla de éxito y chime
        if (screenSuccessPanel != null) screenSuccessPanel.SetActive(true);
        if (successChimeAudio != null) successChimeAudio.Play();

        // 3. Restaurar iluminación fija en verde/normal
        if (warningLight != null)
        {
            warningLight.color = successColor;
            warningLight.intensity = 1.5f;
        }

        // 4. Pausa de asimilación
        yield return new WaitForSeconds(1.2f);

        // 5. Encender el entorno 3D (motores, puertas, etc.)
        if (machineHumAudio != null) machineHumAudio.Play();

        if (worldDeviceAnimator != null && !string.IsNullOrEmpty(successTriggerName))
        {
            worldDeviceAnimator.SetTrigger(successTriggerName);
        }
    }
}