using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class IAFollower : MonoBehaviour
{
    [Header("Camera Target (Visor VR)")]
    [SerializeField] private Transform vrCamera;

    [Header("Video / Espera Inicial")]
    [Tooltip("Arrastra aquí el VideoPlayer. Al terminar, el HUD aparecerá en la esquina.")]
    [SerializeField] private VideoPlayer introVideoPlayer;
    [SerializeField] private float initialDelaySeconds = 0f;
    [SerializeField] private bool waitBeforeFollowing = true;

    [Header("Posición en la Esquina del Visor (Metros)")]
    [Tooltip("X: Derecha(+) / Izquierda(-) | Y: Arriba(+) / Abajo(-) | Z: Distancia frente a los ojos")]
    [SerializeField] private Vector3 hudCornerOffset = new Vector3(0.22f, -0.14f, 0.85f);
    [Tooltip("Inclina ligeramente el panel hacia el centro de la mirada para facilitar la lectura.")]
    [SerializeField] private bool tiltTowardsEyes = true;

    [Header("Suavizado de Visor (Lazy HUD)")]
    [Tooltip("Si está activo, se mueve con un leve retraso suave al girar la cabeza. Si se desactiva, queda fijo al visor.")]
    [SerializeField] private bool useSmoothFollow = true;
    [SerializeField] private float followPositionSpeed = 12f;
    [SerializeField] private float followRotationSpeed = 12f;

    [Header("Efecto de Flotación Sutil en UI")]
    [SerializeField] private bool enableHudBobbing = true;
    [SerializeField] private float bobFrequency = 2f;
    [SerializeField] private float bobAmplitude = 0.005f;

    [Header("Visibilidad (Opcional)")]
    [Tooltip("Si asignas un CanvasGroup, el HUD estará invisible durante el video y hará Fade-In al activarse.")]
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [SerializeField] private float fadeInDuration = 0.6f;

    private bool isFollowing = false;

    void Start()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached += OnVideoEndReached;
        }

        if (waitBeforeFollowing)
        {
            isFollowing = false;
            if (hudCanvasGroup != null)
            {
                hudCanvasGroup.alpha = 0f;
            }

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

    public void StartFollowing()
    {
        if (isFollowing) return;
        isFollowing = true;

        // Colocar inmediatamente en la esquina del visor al activarse para evitar que vuele desde lejos
        if (vrCamera != null)
        {
            transform.position = CalculateTargetPosition();
            transform.rotation = CalculateTargetRotation();
        }

        if (hudCanvasGroup != null)
        {
            StartCoroutine(FadeInHudRoutine());
        }
    }

    private IEnumerator FadeInHudRoutine()
    {
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            hudCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
            yield return null;
        }
        hudCanvasGroup.alpha = 1f;
    }

    void LateUpdate()
    {
        if (!isFollowing || vrCamera == null) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        Vector3 targetPos = CalculateTargetPosition();
        Quaternion targetRot = CalculateTargetRotation();

        if (useSmoothFollow)
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, followPositionSpeed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, followRotationSpeed * dt);
        }
        else
        {
            transform.position = targetPos;
            transform.rotation = targetRot;
        }
    }

    private Vector3 CalculateTargetPosition()
    {
        Vector3 offset = hudCornerOffset;
        if (enableHudBobbing)
        {
            offset.y += Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        }

        return vrCamera.TransformPoint(offset);
    }

    private Quaternion CalculateTargetRotation()
    {
        if (tiltTowardsEyes)
        {
            Vector3 lookDir = transform.position - vrCamera.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                return Quaternion.LookRotation(lookDir, vrCamera.up);
            }
        }

        return vrCamera.rotation;
    }
}