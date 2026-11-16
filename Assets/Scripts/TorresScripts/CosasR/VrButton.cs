using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class VrButton : MonoBehaviour
{
    [Header("Estado del Botón")]
    [Tooltip("Si está desactivado, el botón ignora las manos del jugador.")]
    public bool botonHabilitado = true;

    [Header("Configuración de Tiempo")]
    public float deadTime = 0.2f; // Reducido para evitar retrasos al soltar
    public bool deadTimeActive = false;

    [Header("Audio del Botón")]
    [SerializeField] private AudioSource buttonAudioSource;
    [Tooltip("Sonido al hundir/presionar el botón.")]
    [SerializeField] private AudioClip pressSound;
    [Tooltip("Opcional: Sonido al soltar el botón.")]
    [SerializeField] private AudioClip releaseSound;

    public UnityEvent onPressed, onReleased;

    private void Awake()
    {
        if (buttonAudioSource == null)
        {
            buttonAudioSource = GetComponent<AudioSource>();
            if (buttonAudioSource == null)
            {
                buttonAudioSource = gameObject.AddComponent<AudioSource>();
                buttonAudioSource.playOnAwake = false;
                buttonAudioSource.spatialBlend = 1f; // 3D para que suene desde la posición del botón
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!botonHabilitado) return;

        if (other.CompareTag("Button") && !deadTimeActive)
        {
            if (buttonAudioSource != null && pressSound != null)
            {
                buttonAudioSource.PlayOneShot(pressSound);
            }

            onPressed?.Invoke();
            Debug.Log("se toco");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!botonHabilitado) return;

        if (other.CompareTag("Button"))
        {
            if (buttonAudioSource != null && releaseSound != null)
            {
                buttonAudioSource.PlayOneShot(releaseSound);
            }

            onReleased?.Invoke();
            Debug.Log("se solto");
            StartCoroutine(WaitForDeadTime());
        }
    }

    public void SetHabilitado(bool estado)
    {
        botonHabilitado = estado;

        // Si se desactiva mientras el jugador lo tenía presionado, fuerza la liberación
        if (!estado)
        {
            onReleased?.Invoke();
            deadTimeActive = false;
        }
    }

    IEnumerator WaitForDeadTime()
    {
        deadTimeActive = true;
        yield return new WaitForSeconds(deadTime);
        deadTimeActive = false;
    }
}