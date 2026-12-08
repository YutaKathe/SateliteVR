using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Rigidbody))]
public class PhysicalSpin : MonoBehaviour
{
    [Header("Ajustes de Giro con Láser VR")]
    [Tooltip("Velocidad a la que gira el globo al arrastrar el láser hacia la izquierda o derecha.")]
    public float sensibilidadLaser = 8f;
    [Tooltip("Velocidad máxima de giro permitida.")]
    public float velocidadMaximaGiro = 15f;
    [Tooltip("Si está activo, invierte hacia qué lado gira el globo al mover el láser.")]
    public bool invertirDireccion = false;

    [Header("Ajustes de Frenado / Inercia")]
    [Tooltip("Si está activo, se detiene en seco al soltar el gatillo del láser.")]
    public bool frenarEnSecoAlSoltar = false;
    [Tooltip("Fuerza de desaceleración al soltar (menor valor = gira más tiempo por inercia).")]
    public float friccionAlSoltar = 2.5f;

    [Header("Audio al Agarrar el Planeta")]
    [SerializeField] private AudioSource planetAudioSource;
    [Tooltip("Sonido cuando el láser o la mano agarra el planeta.")]
    [SerializeField] private AudioClip grabSound;
    [Tooltip("Opcional: Sonido cuando se suelta el planeta.")]
    [SerializeField] private AudioClip releaseSound;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float minPitch = 0.95f;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float maxPitch = 1.05f;

    private Rigidbody rb;
    private XRBaseInteractable interactable;
    private Transform activeInteractorTransform;
    private Vector3 initialPosition;
    private Vector3 lastLaserPoint;
    private float distanceToGlobe;
    private float lastSoundTime = -1f;
    private float velocidadObjetivoY;   // velocidad pedida por el láser, medida cada frame

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        initialPosition = transform.position;

        // Configura el Rigidbody para que gire únicamente como globo terráqueo (Eje Y) sin caer ni moverse
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.maxAngularVelocity = velocidadMaximaGiro;
        rb.constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        // Si tiene XRGrabInteractable, desactiva que el control se lleve el objeto en la mano
        XRGrabInteractable grabInteractable = GetComponent<XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.trackPosition = false;
            grabInteractable.trackRotation = false;
            grabInteractable.throwOnDetach = false;
            grabInteractable.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        }

        interactable = GetComponent<XRBaseInteractable>();
        if (interactable == null)
        {
            // Si no tenía ningún interactable, agrega un XRSimpleInteractable automáticamente
            interactable = gameObject.AddComponent<XRSimpleInteractable>();
        }

        if (planetAudioSource == null)
        {
            planetAudioSource = GetComponent<AudioSource>();
            if (planetAudioSource == null)
            {
                planetAudioSource = gameObject.AddComponent<AudioSource>();
                planetAudioSource.playOnAwake = false;
                planetAudioSource.spatialBlend = 1f;
            }
        }
    }

    void OnEnable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(AlAgarrarConLaser);
            interactable.selectExited.AddListener(AlSoltarLaser);
        }
    }

    void OnDisable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(AlAgarrarConLaser);
            interactable.selectExited.RemoveListener(AlSoltarLaser);
        }

        activeInteractorTransform = null;
        velocidadObjetivoY = 0f;
    }

    private void AlAgarrarConLaser(SelectEnterEventArgs args)
    {
        activeInteractorTransform = args.interactorObject.transform;
        distanceToGlobe = Vector3.Distance(activeInteractorTransform.position, transform.position);
        lastLaserPoint = CalcularPuntoLaser();

        if (Time.time - lastSoundTime > 0.2f)
        {
            ReproducirSonido(grabSound);
            lastSoundTime = Time.time;
        }

        velocidadObjetivoY = 0f;
    }

    private void AlSoltarLaser(SelectExitEventArgs args)
    {
        if (activeInteractorTransform == args.interactorObject.transform)
        {
            activeInteractorTransform = null;

            if (releaseSound != null && Time.time - lastSoundTime > 0.15f)
            {
                ReproducirSonido(releaseSound);
                lastSoundTime = Time.time;
            }

            if (frenarEnSecoAlSoltar && rb != null)
            {
                rb.angularVelocity = Vector3.zero;
            }

            velocidadObjetivoY = 0f;
        }
    }

    // El control VR se actualiza por frame, por eso el movimiento del láser se mide aquí
    void Update()
    {
        if (activeInteractorTransform == null || Time.deltaTime <= 0f) return;

        Vector3 currentLaserPoint = CalcularPuntoLaser();
        Vector3 delta = currentLaserPoint - lastLaserPoint;
        lastLaserPoint = currentLaserPoint;

        // Misma fórmula de siempre: movimiento horizontal del láser
        float horizontalMove = Vector3.Dot(delta, activeInteractorTransform.right);
        float dirMultiplier = invertirDireccion ? 1f : -1f;

        float velocidadCruda = (horizontalMove / Time.deltaTime) * sensibilidadLaser * dirMultiplier;
        velocidadCruda = Mathf.Clamp(velocidadCruda, -velocidadMaximaGiro, velocidadMaximaGiro);

        // Suavizado ligero para evitar tirones por el ruido del control
        float t = 1f - Mathf.Exp(-25f * Time.deltaTime);
        velocidadObjetivoY = Mathf.Lerp(velocidadObjetivoY, velocidadCruda, t);
    }

    void FixedUpdate()
    {
        // Mantiene el planeta anclado en su posición inicial
        transform.position = initialPosition;

        if (activeInteractorTransform != null)
        {
            float nuevaVelY = Mathf.Lerp(rb.angularVelocity.y, velocidadObjetivoY, 15f * Time.fixedDeltaTime);
            rb.angularVelocity = new Vector3(0f, nuevaVelY, 0f);
        }
        else if (!frenarEnSecoAlSoltar && rb.angularVelocity.sqrMagnitude > 0.001f)
        {
            // Desacelera suavemente por inercia cuando nadie lo está apuntando
            rb.angularVelocity = Vector3.MoveTowards(
                rb.angularVelocity,
                Vector3.zero,
                friccionAlSoltar * Time.fixedDeltaTime
            );
        }
    }

    private Vector3 CalcularPuntoLaser()
    {
        return activeInteractorTransform.position + activeInteractorTransform.forward * distanceToGlobe;
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (planetAudioSource == null || clip == null) return;
        planetAudioSource.pitch = Random.Range(minPitch, maxPitch);
        planetAudioSource.PlayOneShot(clip);
    }
}