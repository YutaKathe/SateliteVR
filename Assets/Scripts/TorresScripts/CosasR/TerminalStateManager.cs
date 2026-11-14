using System.Collections;
using UnityEngine;

public class TerminalStateManager : MonoBehaviour
{
    [Header("1. Elementos UI del Canvas")]
    [SerializeField] private GameObject screenErrorPanel;     // Pantalla con mensaje "ALERTA: FALLO EN SISTEMA"
    [SerializeField] private GameObject screenMinigamePanel;  // El panel que contiene las dos imágenes
    [SerializeField] private GameObject screenSuccessPanel;   // Pantalla "SISTEMA RESTAURADO / OPERATIVO"

    [Header("2. Controles Físicos del Minijuego")]
    [Tooltip("Arrastra aquí los 4 botones físicos (VrButton) que mueven el satélite.")]
    [SerializeField] private VrButton[] consoleButtons;
    [Tooltip("Opcional: Arrastra el objeto con SateliteMove para frenarlo al terminar.")]
    [SerializeField] private SateliteMove sateliteMove;
    [Tooltip("Opcional: Arrastra el CanvasCollisionDetector para reiniciar su estado al encender.")]
    [SerializeField] private CanvasCollisionDetector collisionDetector;

    [Header("3. Iluminación y Efectos")]
    [SerializeField] private Light warningLight;
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private float strobeSpeed = 4f;         // Velocidad de parpadeo de la alarma

    [Header("4. Sonidos (Configurar en 3D Spatial)")]
    [SerializeField] private AudioSource alarmAudio;          // Sirena en bucle (Loop activado)
    [SerializeField] private AudioSource successChimeAudio;   // Sonido de confirmación/reinicio
    [SerializeField] private AudioSource machineHumAudio;     // Motor o turbina 3D que arranca

    [Header("5. Reacción 3D al Restaurar")]
    [SerializeField] private Animator worldDeviceAnimator;    // Puerta, generador o consola
    [SerializeField] private string successTriggerName = "RestoreSystem";

    private bool isSystemFailing = false;

    void Start()
    {
        // Inicia con la pantalla apagada y los botones bloqueados
        ApagarPantalla();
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

    public void ApagarPantalla()
    {
        isSystemFailing = false;

        // Bloquear botones y frenar el satélite
        SetBotonesConsola(false);

        if (screenErrorPanel != null) screenErrorPanel.SetActive(false);
        if (screenMinigamePanel != null) screenMinigamePanel.SetActive(false);
        if (screenSuccessPanel != null) screenSuccessPanel.SetActive(false);

        if (warningLight != null)
        {
            warningLight.enabled = false;
        }

        if (alarmAudio != null && alarmAudio.isPlaying)
        {
            alarmAudio.Stop();
        }
    }

    // FASE 1: Se activa cuando llega el evento desde EventListener
    public void TriggerAlertState()
    {
        if (isSystemFailing) return;
        isSystemFailing = true;

        if (collisionDetector != null)
        {
            collisionDetector.ResetCollision();
        }

        // Encender pantallas y habilitar los botones físicos del minijuego
        if (screenErrorPanel != null) screenErrorPanel.SetActive(true);
        if (screenMinigamePanel != null) screenMinigamePanel.SetActive(true);
        if (screenSuccessPanel != null) screenSuccessPanel.SetActive(false);

        SetBotonesConsola(true);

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

        // Bloquear los botones inmediatamente al ganar para que no sigan sonando ni moviendo el satélite
        SetBotonesConsola(false);

        StartCoroutine(ResolveSequence());
    }

    private void SetBotonesConsola(bool estado)
    {
        if (!estado && sateliteMove != null)
        {
            sateliteMove.StopMove();
        }

        if (consoleButtons == null) return;

        foreach (VrButton boton in consoleButtons)
        {
            if (boton != null)
            {
                boton.SetHabilitado(estado);
            }
        }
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