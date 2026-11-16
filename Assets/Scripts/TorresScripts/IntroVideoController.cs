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
    [SerializeField] private KeyCode skipVideoKey = KeyCode.Space;

    private Material fadeMaterial;
    private bool transitionStarted = false;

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
                transitionAudioSource.spatialBlend = 0f; // 2D para que se escuche envolvente en el visor
            }
        }

        if (shroudRenderer != null)
        {
            fadeMaterial = shroudRenderer.material;
        }

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
        }
    }

    private void Update()
    {
        // Permite al operador saltar la intro con Barra Espaciadora
        if (!transitionStarted && Input.GetKeyDown(skipVideoKey))
        {
            OnVideoFinished(videoPlayer);
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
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