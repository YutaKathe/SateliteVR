using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class IntroVideoController : MonoBehaviour
{
    [Header("Referencias del Video y Esfera")]
    public VideoPlayer videoPlayer;
    public GameObject blackEnvironment;
    public Renderer shroudRenderer;
    public float fadeDuration = 3.0f;

    [Header("Audio de Cortina / Transición")]
    [SerializeField] private AudioSource transitionAudioSource;
    [Tooltip("Sonido que se reproduce cuando empieza a desvanecerse la cortina negra.")]
    [SerializeField] private AudioClip fadeCurtainSound;

    [Header("Referencias Player y TP")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform targetPoint;

    [Header("Locomoción del Jugador")]
    public Behaviour[] locomotionComponents;

    [Header("Control de Operador")]
    [Tooltip("Si está activo, al cargar o reiniciar la escena espera a que se active el inicio para reproducir el video.")]
    [SerializeField] private bool esperarEspacioParaIniciar = true;
    [Tooltip("Si está activo, volver a activar el comando mientras corre el video permite saltar la intro.")]
    [SerializeField] private bool permitirSaltarVideoConEspacio = true;
    [SerializeField] private KeyCode operatorKey = KeyCode.Space;

    [Header("Referencias IA (Auto-detectadas al saltar)")]
    [SerializeField] private IAFollower iaFollower;
    [SerializeField] private TextAnim textAnim;

    private Material fadeMaterial;
    private bool videoStarted = false;
    private bool transitionStarted = false;

    private void Awake()
    {
        if (videoPlayer != null && esperarEspacioParaIniciar)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.Stop();
            videoPlayer.Prepare();
        }

        if (iaFollower == null) iaFollower = FindFirstObjectByType<IAFollower>();
        if (textAnim == null) textAnim = FindFirstObjectByType<TextAnim>();
    }

    private void Start()
    {
        SetMovementEnabled(false);

        if (transitionAudioSource == null)
        {
            transitionAudioSource = GetComponent<AudioSource>();
            if (transitionAudioSource == null)
            {
                transitionAudioSource = gameObject.AddComponent<AudioSource>();
                transitionAudioSource.playOnAwake = false;
                transitionAudioSource.spatialBlend = 0f;
            }
        }

        if (shroudRenderer != null)
        {
            fadeMaterial = shroudRenderer.material;
            SetShroudAlpha(1.0f);
        }

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;

            if (!esperarEspacioParaIniciar)
            {
                IniciarVideoIntro();
            }
            else
            {
                Debug.Log("[INTRO] Escena lista. Esperando comando de inicio (Grip Derecho + A en Quest 3 o Space en PC).");
            }
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    public void ActivarOSaltarIntro()
    {
        if (transitionStarted) return;

        if (!videoStarted)
        {
            IniciarVideoIntro();
        }
        else if (permitirSaltarVideoConEspacio)
        {
            OnVideoFinished(videoPlayer);
        }
    }

    public void IniciarVideoIntro()
    {
        if (videoStarted) return;
        videoStarted = true;

        if (videoPlayer != null)
        {
            videoPlayer.gameObject.SetActive(true);
            videoPlayer.Play();
            Debug.Log("[INTRO] Video de introducción iniciado.");
        }
        else
        {
            OnVideoFinished(null);
        }
    }

    private void OnVideoFinished(VideoPlayer vd)
    {
        if (transitionStarted) return;
        transitionStarted = true;

        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.gameObject.SetActive(false);
        }

        TeleportPlayer();

        if (iaFollower != null) iaFollower.StartFollowing();
        if (textAnim != null) textAnim.StartTextAnimation();

        StartCoroutine(FadeOutAndCleanup());
    }

    private IEnumerator FadeOutAndCleanup()
    {
        if (transitionAudioSource != null && fadeCurtainSound != null)
        {
            transitionAudioSource.PlayOneShot(fadeCurtainSound);
        }

        if (fadeMaterial == null)
        {
            FinalizeTransition();
            yield break;
        }

        int colorPropId = fadeMaterial.HasProperty("_BaseColor")
            ? Shader.PropertyToID("_BaseColor")
            : Shader.PropertyToID("_Color");

        Color initialColor = fadeMaterial.GetColor(colorPropId);
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(1.0f, 0.0f, elapsedTime / fadeDuration);
            Color newColor = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            fadeMaterial.SetColor(colorPropId, newColor);
            yield return null;
        }

        FinalizeTransition();
    }

    private void SetShroudAlpha(float alpha)
    {
        if (fadeMaterial == null) return;

        int colorPropId = fadeMaterial.HasProperty("_BaseColor")
            ? Shader.PropertyToID("_BaseColor")
            : Shader.PropertyToID("_Color");

        Color c = fadeMaterial.GetColor(colorPropId);
        fadeMaterial.SetColor(colorPropId, new Color(c.r, c.g, c.b, alpha));
    }

    public void TeleportPlayer()
    {
        if (player != null && targetPoint != null)
        {
            player.position = targetPoint.position;
        }
    }

    private void FinalizeTransition()
    {
        SetMovementEnabled(true);

        if (blackEnvironment != null)
        {
            blackEnvironment.SetActive(false);
        }
    }

    private void SetMovementEnabled(bool state)
    {
        if (locomotionComponents == null) return;

        foreach (var comp in locomotionComponents)
        {
            if (comp != null)
            {
                comp.enabled = state;
            }
        }
    }
}