using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PhysicalSpin : MonoBehaviour
{
    [Header("Ajustes de Frenado")]
    [Tooltip("Si está activo, se detiene inmediatamente al soltar/salir del trigger.")]
    public bool frenarEnSecoAlSoltar = false;
    [Tooltip("Fuerza de desaceleración cuando no hay nadie tocándolo (mayor valor = frena más rápido).")]
    public float friccionAlSoltar = 5f;

    [Header("Audio al Agarrar el Planeta")]
    [SerializeField] private AudioSource planetAudioSource;
    [Tooltip("Sonido cuando la mano toca/agarra el planeta.")]
    [SerializeField] private AudioClip grabSound;
    [Tooltip("Opcional: Sonido cuando la mano suelta el planeta.")]
    [SerializeField] private AudioClip releaseSound;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float minPitch = 0.95f;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float maxPitch = 1.05f;

    private Rigidbody rb;
    private Quaternion lastTrackedRotation;
    private Collider touchingCollider;
    private float lastSoundTime = -1f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (planetAudioSource == null)
        {
            planetAudioSource = GetComponent<AudioSource>();
            if (planetAudioSource == null)
            {
                planetAudioSource = gameObject.AddComponent<AudioSource>();
                planetAudioSource.playOnAwake = false;
                planetAudioSource.spatialBlend = 1f; // 3D desde el planeta
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (EsObjetoValido(other))
        {
            // Solo reproduce el sonido si no lo estaba agarrando ya y pasó un breve margen
            if (touchingCollider == null && Time.time - lastSoundTime > 0.2f)
            {
                ReproducirSonido(grabSound);
                lastSoundTime = Time.time;
            }

            touchingCollider = other;
            lastTrackedRotation = other.transform.rotation;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (touchingCollider == other)
        {
            Quaternion currentRotation = other.transform.rotation;
            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(lastTrackedRotation);

            deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle > 180f) angle -= 360f;

            if (!float.IsNaN(axis.x) && !float.IsNaN(axis.y) && !float.IsNaN(axis.z) && Time.deltaTime > 0)
            {
                Vector3 targetAngularVelocity = axis * (angle * Mathf.Deg2Rad / Time.deltaTime);
                rb.AddTorque(targetAngularVelocity, ForceMode.Acceleration);
            }

            lastTrackedRotation = currentRotation;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (touchingCollider == other)
        {
            touchingCollider = null;

            if (releaseSound != null && Time.time - lastSoundTime > 0.15f)
            {
                ReproducirSonido(releaseSound);
                lastSoundTime = Time.time;
            }

            if (frenarEnSecoAlSoltar)
            {
                // Corta de raíz toda la velocidad angular acumulada
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void FixedUpdate()
    {
        // Si nadie lo está tocando y no se frenó en seco, desacelera suavemente
        if (touchingCollider == null && !frenarEnSecoAlSoltar && rb.angularVelocity.sqrMagnitude > 0.001f)
        {
            rb.angularVelocity = Vector3.MoveTowards(
                rb.angularVelocity,
                Vector3.zero,
                friccionAlSoltar * Time.fixedDeltaTime
            );
        }
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (planetAudioSource == null || clip == null) return;
        planetAudioSource.pitch = Random.Range(minPitch, maxPitch);
        planetAudioSource.PlayOneShot(clip);
    }

    private bool EsObjetoValido(Collider other)
    {
        return other.CompareTag("Player") ||
               other.name.ToLower().Contains("hand") ||
               other.name.ToLower().Contains("controller");
    }
}