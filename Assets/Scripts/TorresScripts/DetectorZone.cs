using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DetectorZone : MonoBehaviour
{
    [Header("Filtro de Detección")]
    [SerializeField] private string tagObjetivo = "Interes";

    [Header("Referencia a la Pantalla")]
    [SerializeField] private ScreenDisplay pantalla;

    [Header("Audio de Escaneo")]
    [SerializeField] private AudioSource scanAudioSource;
    [Tooltip("Sonido cuando un cilindro entra al detector y muestra su información.")]
    [SerializeField] private AudioClip scanSound;
    [Tooltip("Opcional: Sonido cuando el cilindro sale y se limpia la pantalla.")]
    [SerializeField] private AudioClip clearSound;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float minPitch = 0.98f;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float maxPitch = 1.05f;

    [Header("Evento para Ciclo de Juego")]
    [Tooltip("Si está activo, solo sumará progreso en GameLoopManager la primera vez que se escanee cada punto distinto.")]
    [SerializeField] private bool contarSoloPuntosUnicos = true;
    public UnityEvent onPuntoInteresMostrado;

    private HashSet<PuntosInteresData> puntosYaEscaneados = new HashSet<PuntosInteresData>();
    private float lastSoundTime = -1f;

    private void Awake()
    {
        if (scanAudioSource == null)
        {
            scanAudioSource = GetComponent<AudioSource>();
            if (scanAudioSource == null)
            {
                scanAudioSource = gameObject.AddComponent<AudioSource>();
                scanAudioSource.playOnAwake = false;
                scanAudioSource.spatialBlend = 1f; // 3D para que suene desde el detector/pantalla
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(tagObjetivo)) return;

        CylinderItem cilindro = other.GetComponentInParent<CylinderItem>();

        if (cilindro == null)
        {
            Debug.LogWarning($"El objeto '{other.name}' tiene el tag '{tagObjetivo}' pero le falta el script CylinderItem.");
            return;
        }

        if (cilindro.Data == null)
        {
            Debug.LogError($"El cilindro '{other.name}' no tiene asignado su ScriptableObject.");
            return;
        }

        if (pantalla == null)
        {
            Debug.LogError("No se asignó la referencia de 'Pantalla' en el DetectorZone.");
            return;
        }

        Debug.Log($"Mostrando información de: {cilindro.Data.nombre}");
        pantalla.MostrarInfo(cilindro.Data);

        // Reproducir sonido de escaneo con un pequeño margen para evitar rebotes del collider
        if (Time.time - lastSoundTime > 0.1f)
        {
            ReproducirSonido(scanSound);
            lastSoundTime = Time.time;
        }

        // Avisar al GameLoopManager (solo si es nuevo cuando contarSoloPuntosUnicos está activo)
        if (!contarSoloPuntosUnicos || puntosYaEscaneados.Add(cilindro.Data))
        {
            onPuntoInteresMostrado?.Invoke();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(tagObjetivo)) return;

        if (pantalla != null)
        {
            pantalla.LimpiarPantalla();
        }

        if (clearSound != null && Time.time - lastSoundTime > 0.1f)
        {
            ReproducirSonido(clearSound);
            lastSoundTime = Time.time;
        }
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (scanAudioSource == null || clip == null) return;
        scanAudioSource.pitch = Random.Range(minPitch, maxPitch);
        scanAudioSource.PlayOneShot(clip);
    }
}