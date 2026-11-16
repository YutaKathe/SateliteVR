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

    [Header("Control de Operador (Barra Espaciadora)")]
    [Tooltip("Si está activo, al cargar o reiniciar la escena espera a que el operador presione Espacio para iniciar el video.")]
    [SerializeField] private bool esperarEspacioParaIniciar = true;
    [Tooltip("Si está activo, presionar Espacio por segunda vez mientras corre el video permite saltar la intro.")]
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
        // Detener el video antes de que arranque por Play On Awake si debe esperar al operador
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
                transitionAudioSource.spatialBlend = 0f; // 2D envolvente en el visor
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
                Debug.Log($"[INTRO] Escena lista. Esperando a que el operador presione '{operatorKey}' para iniciar el video.");
            }
        }
    }

    private void Update()
    {
        if (transitionStarted) return;

        if (Input.GetKeyDown(operatorKey))
        {
            // Primera pulsación de Espacio: arranca el video de introducción
            if (!videoStarted)
            {
                IniciarVideoIntro();
            }
            // Segunda pulsación de Espacio (mientras corre el video): salta la intro
            else if (permitirSaltarVideoConEspacio)
            {
                OnVideoFinished(videoPlayer);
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

    public void IniciarVideoIntro()
    {
        if (videoStarted) return;
        videoStarted = true;

        if (videoPlayer != null)
        {
            videoPlayer.gameObject.SetActive(true);
            videoPlayer.Play();
            Debug.Log("[INTRO] Video de introducción iniciado por el operador.");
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

        // Garantiza que el HUD y el diálogo arranquen incluso si el operador saltó el video manualmente
        if (iaFollower != null) iaFollower.StartFollowing();
        if (textAnim != null) textAnim.StartTextAnimation();

        StartCoroutine(FadeOutAndCleanup());
    }

    private IEnumerator FadeOutAndCleanup()
    {
        // Reproducir el sonido al iniciar el desvanecimiento de la esfera negra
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