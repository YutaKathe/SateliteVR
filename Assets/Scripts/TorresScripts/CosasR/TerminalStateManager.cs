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

    [Header("4. Sonidos de la Terminal (3D Spatial)")]
    [SerializeField] private AudioSource alarmAudio;          // Sirena en bucle (Loop activado)
    [SerializeField] private AudioSource successChimeAudio;   // Sonido de confirmación/reinicio
    [SerializeField] private AudioSource machineHumAudio;     // Motor o turbina 3D que arranca

    [Header("5. Ambiente y Música de Tensión")]
    [Tooltip("Sonido de ambiente que suena cuando NO hay alerta.")]
    [SerializeField] private AudioSource ambientAudio;
    [Tooltip("Música de tensión que suena MIENTRAS dura la alerta y el minijuego.")]
    [SerializeField] private AudioSource tensionMusicAudio;
    [Tooltip("Tiempo en segundos para mezclar suavemente entre ambiente y tensión.")]
    [SerializeField] private float musicCrossfadeDuration = 1.5f;

    [Header("6. Reacción 3D al Restaurar")]
    [SerializeField] private Animator worldDeviceAnimator;    // Puerta, generador o consola
    [SerializeField] private string successTriggerName = "RestoreSystem";

    private bool isSystemFailing = false;
    private float ambientMaxVolume = 1f;
    private float tensionMaxVolume = 1f;
    private Coroutine audioTransitionRoutine;

    void Awake()
    {
        // Guardar los volúmenes originales que configuraste en el Inspector
        if (ambientAudio != null)
        {
            ambientMaxVolume = ambientAudio.volume;
            ambientAudio.loop = true;
        }

        if (tensionMusicAudio != null)
        {
            tensionMaxVolume = tensionMusicAudio.volume;
            tensionMusicAudio.loop = true;
        }
    }

    void Start()
    {
        // Inicia con la pantalla apagada, botones bloqueados y sonido de ambiente activo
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

        // Activar sonido de ambiente y apagar música de tensión
        CambiarEstadoMusical(enAlerta: false, instantaneo: true);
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

        // Sonido de sirena
        if (alarmAudio != null && !alarmAudio.isPlaying)
        {
            alarmAudio.loop = true;
            alarmAudio.Play();
        }

        // Pasar de sonido de ambiente a música de tensión
        CambiarEstadoMusical(enAlerta: true, instantaneo: false);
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
        // 1. Apagar sirena, volver al audio de ambiente y ocultar pantalla de juego
        if (alarmAudio != null) alarmAudio.Stop();
        CambiarEstadoMusical(enAlerta: false, instantaneo: false);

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

    private void CambiarEstadoMusical(bool enAlerta, bool instantaneo)
    {
        if (audioTransitionRoutine != null)
        {
            StopCoroutine(audioTransitionRoutine);
        }

        if (instantaneo || musicCrossfadeDuration <= 0f)
        {
            if (enAlerta)
            {
                if (ambientAudio != null) { ambientAudio.volume = 0f; ambientAudio.Stop(); }
                if (tensionMusicAudio != null)
                {
                    tensionMusicAudio.volume = tensionMaxVolume;
                    if (!tensionMusicAudio.isPlaying) tensionMusicAudio.Play();
                }
            }
            else
            {
                if (tensionMusicAudio != null) { tensionMusicAudio.volume = 0f; tensionMusicAudio.Stop(); }
                if (ambientAudio != null)
                {
                    ambientAudio.volume = ambientMaxVolume;
                    if (!ambientAudio.isPlaying) ambientAudio.Play();
                }
            }
        }
        else
        {
            audioTransitionRoutine = StartCoroutine(CrossfadeMusicRoutine(enAlerta));
        }
    }

    private IEnumerator CrossfadeMusicRoutine(bool haciaTension)
    {
        if (haciaTension && tensionMusicAudio != null && !tensionMusicAudio.isPlaying)
        {
            tensionMusicAudio.volume = 0f;
            tensionMusicAudio.Play();
        }
        else if (!haciaTension && ambientAudio != null && !ambientAudio.isPlaying)
        {
            ambientAudio.volume = 0f;
            ambientAudio.Play();
        }

        float startAmbientVol = (ambientAudio != null) ? ambientAudio.volume : 0f;
        float startTensionVol = (tensionMusicAudio != null) ? tensionMusicAudio.volume : 0f;

        float targetAmbientVol = haciaTension ? 0f : ambientMaxVolume;
        float targetTensionVol = haciaTension ? tensionMaxVolume : 0f;

        float elapsed = 0f;

        while (elapsed < musicCrossfadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / musicCrossfadeDuration);

            if (ambientAudio != null)
                ambientAudio.volume = Mathf.Lerp(startAmbientVol, targetAmbientVol, t);

            if (tensionMusicAudio != null)
                tensionMusicAudio.volume = Mathf.Lerp(startTensionVol, targetTensionVol, t);

            yield return null;
        }

        if (ambientAudio != null)
        {
            ambientAudio.volume = targetAmbientVol;
            if (targetAmbientVol <= 0.001f) ambientAudio.Stop();
        }

        if (tensionMusicAudio != null)
        {
            tensionMusicAudio.volume = targetTensionVol;
            if (targetTensionVol <= 0.001f) tensionMusicAudio.Stop();
        }
    }
}