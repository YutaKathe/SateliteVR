using System.Collections;
using UnityEngine;
using UnityEngine.Video; // Necesario para detectar el fin del VideoPlayer

public class IAFollower : MonoBehaviour
{
    [Header("Camera Target")]
    [SerializeField] private Transform vrCamera;

    [Header("Video / Espera Inicial")]
    [Tooltip("Opcional: Arrastra aquí el VideoPlayer. Cuando el video termine, comenzará a seguirte automáticamente.")]
    [SerializeField] private VideoPlayer introVideoPlayer;
    [Tooltip("Tiempo en segundos antes de acercarse (si no usas VideoPlayer o como tiempo extra).")]
    [SerializeField] private float initialDelaySeconds = 0f;
    [Tooltip("Si está activo, espera a que termine el video o pase el tiempo antes de acercarse.")]
    [SerializeField] private bool waitBeforeFollowing = true;
    [Tooltip("¿Debe mirar al jugador mientras espera que termine el video?")]
    [SerializeField] private bool lookAtPlayerWhileWaiting = true;
    [Tooltip("¿Debe flotar suavemente en su lugar de inicio mientras espera?")]
    [SerializeField] private bool bobWhileWaiting = true;

    [Header("Positioning (Hombro / Periferia)")]
    [Tooltip("Distancia lateral hacia el hombro activo.")]
    [SerializeField] private float sideOffset = 0.65f;
    [Tooltip("Distancia frontal respecto al hombro (0.2 a 0.4 para periferia).")]
    [SerializeField] private float forwardDistance = 0.35f;
    [Tooltip("Altura fija respecto a los ojos.")]
    [SerializeField] private float heightOffset = -0.2f;

    [Header("Anti-Bloqueo de Visión")]
    [Tooltip("Ángulo mínimo en grados respecto al centro de tu vista.")]
    [SerializeField] private float minViewAngle = 35f;

    [Header("Detección de Obstáculos")]
    [SerializeField] private LayerMask obstacleLayer = ~0;
    [SerializeField] private float collisionRadius = 0.15f;
    [SerializeField] private float wallPadding = 0.05f;
    [SerializeField] private float minDistanceToHead = 0.35f;

    [Header("Cambio Dinámico de Hombro")]
    [Range(0.2f, 0.8f)]
    [SerializeField] private float compressionSwitchThreshold = 0.55f;
    [Range(0.5f, 1f)]
    [SerializeField] private float oppositeClearanceThreshold = 0.75f;
    [SerializeField] private float switchCooldown = 1.2f;
    [SerializeField] private float shoulderSwitchSpeed = 2.5f;

    [Header("Elevación Procedural (Arco de Transición)")]
    [Tooltip("Elevación en Y durante el cambio de hombro por la espalda.")]
    [SerializeField] private float switchArcHeight = 0.18f;

    [Header("Procedural Banking / Tilt")]
    [Range(5f, 50f)]
    [SerializeField] private float maxBankAngle = 25f;
    [SerializeField] private float bankIntensity = 7f;
    [SerializeField] private float bankSmoothing = 9f;
    [SerializeField] private bool invertBank = false;

    [Header("Movement Smoothing")]
    [SerializeField] private float rotationLagTime = 0.2f;
    [Tooltip("Velocidad con la que vuela hacia el jugador (también controla la llegada inicial).")]
    [SerializeField] private float translationSpeed = 5f;
    [SerializeField] private float wallReactionSpeed = 12f;
    [SerializeField] private float lookAtSpeed = 6f;

    [Header("Idle Bobbing Effect")]
    [SerializeField] private float bobFrequency = 1.5f;
    [SerializeField] private float bobAmplitude = 0.03f;

    // Estados internos
    private bool isFollowing = false;
    private Vector3 initialSpawnPosition;
    private float currentAnchorYaw;
    private float yawVelocity;
    private Vector3 smoothedPlayerPos;
    private float currentDistanceFraction = 1f;

    private float targetSideProgress = 0f;
    private float currentSideProgress = 0f;
    private float lastSwitchTime = -10f;
    private bool isInitialized;

    // Control de banking
    private Vector3 lastFollowerPosition;
    private float currentBankAngle = 0f;

    void Start()
    {
        initialSpawnPosition = transform.position;

        // Suscripción al VideoPlayer si está asignado
        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached += OnVideoEndReached;
        }

        if (waitBeforeFollowing)
        {
            isFollowing = false;
            if (initialDelaySeconds > 0f)
            {
                StartCoroutine(WaitDelayRoutine());
            }
        }
        else
        {
            StartFollowing();
        }
    }

    void OnDestroy()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached -= OnVideoEndReached;
        }
    }

    private void OnVideoEndReached(VideoPlayer source)
    {
        StartFollowing();
    }

    private IEnumerator WaitDelayRoutine()
    {
        yield return new WaitForSeconds(initialDelaySeconds);
        StartFollowing();
    }

    /// <summary>
    /// Llama a esta función para activar el seguimiento manualmente cuando termine el video o cinemática.
    /// </summary>
    public void StartFollowing()
    {
        if (isFollowing) return;

        if (vrCamera != null)
        {
            currentAnchorYaw = vrCamera.eulerAngles.y;

            // Calcular offset nominal para que empiece a volar suavemente desde su punto actual
            // en vez de teletransportarse instantáneamente al hombro
            float nominalRadius = Mathf.Sqrt((sideOffset * sideOffset) + (forwardDistance * forwardDistance));
            Quaternion anchorRotation = Quaternion.Euler(0, currentAnchorYaw, 0);
            Vector3 localOffset = new Vector3(sideOffset, 0, forwardDistance).normalized * nominalRadius;
            Vector3 idealOffset = anchorRotation * localOffset;
            idealOffset.y = heightOffset;

            // El punto del jugador simulado se ubica relativo a la IA actual para un despegue suave
            smoothedPlayerPos = transform.position - idealOffset;
        }

        targetSideProgress = (sideOffset >= 0) ? 0f : 1f;
        currentSideProgress = targetSideProgress;
        currentDistanceFraction = 1f;
        isFollowing = true;
        isInitialized = true;
    }

    void LateUpdate()
    {
        if (vrCamera == null) return;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        // ==========================================
        // COMPORTAMIENTO MIENTRAS ESPERA EL VIDEO
        // ==========================================
        if (!isFollowing)
        {
            // Bobbing en el lugar inicial de la escena
            if (bobWhileWaiting)
            {
                float bob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                transform.position = initialSpawnPosition + (Vector3.up * bob);
            }

            // Orientarse hacia el visor para no parecer congelado
            if (lookAtPlayerWhileWaiting)
            {
                Vector3 dir = vrCamera.position - transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lookAtSpeed * dt);
                }
            }

            lastFollowerPosition = transform.position;
            return; // No ejecuta el seguimiento al hombro aún
        }

        // ==========================================
        // COMPORTAMIENTO DE SEGUIMIENTO ACTIVO
        // ==========================================
        float cameraYaw = vrCamera.eulerAngles.y;

        // 1. Geometría nominal
        float nominalRadius = Mathf.Sqrt((sideOffset * sideOffset) + (forwardDistance * forwardDistance));
        float nominalAngle = Mathf.Atan2(Mathf.Abs(sideOffset), forwardDistance) * Mathf.Rad2Deg;

        // 2. Evaluar cambio de hombro por pared
        CheckShoulderSwitch(cameraYaw, nominalAngle, nominalRadius);

        // 3. Interpolar lado activo (órbita dorsal)
        currentSideProgress = Mathf.MoveTowards(currentSideProgress, targetSideProgress, shoulderSwitchSpeed * dt);
        float smoothT = Mathf.SmoothStep(0f, 1f, currentSideProgress);
        float relativeAngle = Mathf.Lerp(nominalAngle, 360f - nominalAngle, smoothT);
        float switchArc = Mathf.Sin(smoothT * Mathf.PI) * switchArcHeight;

        // 4. Suavizar rotación horizontal base
        currentAnchorYaw = Mathf.SmoothDampAngle(currentAnchorYaw, cameraYaw, ref yawVelocity, rotationLagTime);

        // 5. Anti-bloqueo de visión
        float worldAngle = (currentAnchorYaw + relativeAngle) % 360f;
        float angleToGaze = Mathf.DeltaAngle(cameraYaw, worldAngle);

        if (Mathf.Abs(angleToGaze) < minViewAngle)
        {
            float pushSign = (angleToGaze >= 0) ? 1f : -1f;
            if (Mathf.Abs(angleToGaze) < 0.1f) pushSign = (targetSideProgress > 0.5f) ? -1f : 1f;

            float clampedWorldAngle = cameraYaw + (pushSign * minViewAngle);
            currentAnchorYaw = clampedWorldAngle - relativeAngle;
            yawVelocity = 0f;
        }

        // 6. Suavizado de traslación (hacia la posición del jugador)
        smoothedPlayerPos = Vector3.Lerp(smoothedPlayerPos, vrCamera.position, translationSpeed * dt);

        // 7. Vector orbital ideal
        Quaternion anchorRotation = Quaternion.Euler(0, currentAnchorYaw + relativeAngle, 0);
        Vector3 idealOffset = anchorRotation * Vector3.forward * nominalRadius;
        idealOffset.y = heightOffset + switchArc;

        // 8. Detección de colisiones (SphereCast continuo)
        Vector3 castOrigin = vrCamera.position;
        Vector3 castDirection = idealOffset.normalized;
        float idealFullDistance = idealOffset.magnitude;
        float targetFraction = 1f;

        if (Physics.SphereCast(castOrigin, collisionRadius, castDirection, out RaycastHit hit, idealFullDistance, obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            float safeDistance = Mathf.Max(hit.distance - wallPadding, minDistanceToHead);
            targetFraction = Mathf.Clamp01(safeDistance / idealFullDistance);
        }

        float smoothSpeed = (targetFraction < currentDistanceFraction) ? (wallReactionSpeed * 1.5f) : wallReactionSpeed;
        currentDistanceFraction = Mathf.Lerp(currentDistanceFraction, targetFraction, smoothSpeed * dt);

        // 9. Posición final + Bobbing
        float bobbing = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        Vector3 finalOffset = idealOffset * currentDistanceFraction;
        finalOffset.y += bobbing;

        transform.position = smoothedPlayerPos + finalOffset;

        // 10. Orientación hacia el jugador + Procedural Banking
        Vector3 toPlayer = vrCamera.position - transform.position;
        toPlayer.y = 0;

        if (toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion baseLookRotation = Quaternion.LookRotation(toPlayer);

            Vector3 worldVelocity = (transform.position - lastFollowerPosition) / dt;
            Vector3 localVelocity = Quaternion.Inverse(baseLookRotation) * worldVelocity;

            float targetRoll = -localVelocity.x * bankIntensity;
            targetRoll = Mathf.Clamp(targetRoll, -maxBankAngle, maxBankAngle);
            if (invertBank) targetRoll = -targetRoll;

            currentBankAngle = Mathf.Lerp(currentBankAngle, targetRoll, bankSmoothing * dt);

            Quaternion tiltRotation = Quaternion.AngleAxis(currentBankAngle, Vector3.forward);
            Quaternion finalTargetRotation = baseLookRotation * tiltRotation;

            transform.rotation = Quaternion.Slerp(transform.rotation, finalTargetRotation, lookAtSpeed * dt);
        }

        lastFollowerPosition = transform.position;
    }

    private void CheckShoulderSwitch(float cameraYaw, float nominalAngle, float nominalRadius)
    {
        if (currentDistanceFraction > compressionSwitchThreshold || Time.time < lastSwitchTime + switchCooldown)
            return;

        bool currentlyOnRight = targetSideProgress < 0.5f;
        float oppositeTarget = currentlyOnRight ? 1f : 0f;
        float oppositeAngle = currentlyOnRight ? (360f - nominalAngle) : nominalAngle;

        Quaternion oppRotation = Quaternion.Euler(0, cameraYaw + oppositeAngle, 0);
        Vector3 oppOffset = oppRotation * Vector3.forward * nominalRadius;
        oppOffset.y = heightOffset;

        Vector3 castOrigin = vrCamera.position;
        Vector3 castDir = oppOffset.normalized;
        float fullDist = oppOffset.magnitude;

        bool hasOppositeClearance = true;
        if (Physics.SphereCast(castOrigin, collisionRadius, castDir, out RaycastHit hit, fullDist, obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            float clearanceFraction = hit.distance / fullDist;
            if (clearanceFraction < oppositeClearanceThreshold)
            {
                hasOppositeClearance = false;
            }
        }

        if (hasOppositeClearance)
        {
            targetSideProgress = oppositeTarget;
            lastSwitchTime = Time.time;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (vrCamera == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, collisionRadius);
    }
}