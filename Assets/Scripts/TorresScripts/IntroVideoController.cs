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

    [Header("Referencias Player y TP")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform targetPoint;


    [Header("Locomoción del Jugador")]
    public Behaviour[] locomotionComponents;

    private Material fadeMaterial;

    private void Start()
    {
        SetMovementEnabled(false);

        if (shroudRenderer != null)
        {
            fadeMaterial = shroudRenderer.material;
        }

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoFinished;
        }
    }

    private void OnVideoFinished(VideoPlayer vd)
    {
        if (videoPlayer != null)
        {
            Destroy(videoPlayer.gameObject);
        }
        TeleportPlayer();
        StartCoroutine(FadeOutAndCleanup());
    }

    private IEnumerator FadeOutAndCleanup()
    {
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
        player.position = targetPoint.position;
    }

    private void FinalizeTransition()
    {
        SetMovementEnabled(true);

        if (blackEnvironment != null)
        {
            Destroy(blackEnvironment);
        }

        //Destroy(gameObject);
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