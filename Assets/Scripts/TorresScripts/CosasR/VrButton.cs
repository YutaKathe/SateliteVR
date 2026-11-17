using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class VrButton : MonoBehaviour
{
    [Header("Estado del Botón")]
    [Tooltip("Si está desactivado, el botón ignora las manos del jugador.")]
    public bool botonHabilitado = true;
    [Tooltip("Si está activo, impide que se pueda presionar otro VrButton mientras ya hay uno hundido.")]
    public bool soloUnBotonALaVez = true;

    [Header("Configuración de Tiempo")]
    public float deadTime = 0.2f;
    public bool deadTimeActive = false;

    [Header("Audio del Botón")]
    [SerializeField] private AudioSource buttonAudioSource;
    [Tooltip("Sonido al hundir/presionar el botón.")]
    [SerializeField] private AudioClip pressSound;
    [Tooltip("Opcional: Sonido al soltar el botón.")]
    [SerializeField] private AudioClip releaseSound;

    public UnityEvent onPressed, onReleased;

    private static VrButton botonActivoActual = null;
    private bool estaPresionado = false;
    private Collider colliderActivo = null;

    // Permite a ButtonFollowVisual saber si la malla 3D tiene permiso para bajar
    public bool PuedeHundirseFisicamente =>
        botonHabilitado && (!soloUnBotonALaVez || botonActivoActual == null || botonActivoActual == this);

    private void Awake()
    {
        if (buttonAudioSource == null)
        {
            buttonAudioSource = GetComponent<AudioSource>();
            if (buttonAudioSource == null)
            {
                buttonAudioSource = gameObject.AddComponent<AudioSource>();
                buttonAudioSource.playOnAwake = false;
                buttonAudioSource.spatialBlend = 1f;
            }
        }
    }

    private void Update()
    {
        if (estaPresionado && (colliderActivo == null || !colliderActivo.gameObject.activeInHierarchy || !colliderActivo.enabled))
        {
            LiberarBoton(reproducirSonido: false, activarDeadTime: false);
        }
    }

    private void OnDisable()
    {
        if (estaPresionado || botonActivoActual == this)
        {
            LiberarBoton(reproducirSonido: false, activarDeadTime: false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!PuedeHundirseFisicamente || estaPresionado || deadTimeActive) return;

        if (other.CompareTag("Button"))
        {
            estaPresionado = true;
            colliderActivo = other;

            if (soloUnBotonALaVez)
            {
                botonActivoActual = this;
            }

            if (buttonAudioSource != null && pressSound != null)
            {
                buttonAudioSource.PlayOneShot(pressSound);
            }

            onPressed?.Invoke();
            Debug.Log($"[VrButton] Se presionó: {gameObject.name}");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!botonHabilitado || !estaPresionado) return;

        if (other.CompareTag("Button") && (colliderActivo == null || other == colliderActivo))
        {
            LiberarBoton(reproducirSonido: true, activarDeadTime: true);
        }
    }

    public void SetHabilitado(bool estado)
    {
        botonHabilitado = estado;

        if (!estado)
        {
            LiberarBoton(reproducirSonido: false, activarDeadTime: false);
            deadTimeActive = false;
        }
    }

    private void LiberarBoton(bool reproducirSonido, bool activarDeadTime)
    {
        bool estabaActivo = estaPresionado;
        estaPresionado = false;
        colliderActivo = null;

        if (botonActivoActual == this)
        {
            botonActivoActual = null;
        }

        if (!estabaActivo) return;

        if (reproducirSonido && buttonAudioSource != null && releaseSound != null)
        {
            buttonAudioSource.PlayOneShot(releaseSound);
        }

        onReleased?.Invoke();
        Debug.Log($"[VrButton] Se soltó: {gameObject.name}");

        if (activarDeadTime && gameObject.activeInHierarchy)
        {
            StopAllCoroutines();
            StartCoroutine(WaitForDeadTime());
        }
    }

    IEnumerator WaitForDeadTime()
    {
        deadTimeActive = true;
        yield return new WaitForSeconds(deadTime);
        deadTimeActive = false;
    }
}