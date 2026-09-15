using UnityEngine;
using UnityEngine.Video;
//using System.CollectionsShorcuts;
using System.Collections;

public class IntroVideoController : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public GameObject blackEnvironment;
    public Renderer shroudRenderer;
    public float fadeDuration = 8.0f;

    private void Start()
    {
        videoPlayer.loopPointReached += OnVideoFinished;
    }

    void OnVideoFinished(VideoPlayer vd)
    {
        Destroy(videoPlayer.gameObject);
        StartCoroutine(FadeOutBlackout());
    }

    IEnumerator FadeOutBlackout()
    {
        Material mat = shroudRenderer.material;
        Color startColor = mat.color;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(1.0f, 0.0f, elapsedTime / fadeDuration);
            mat.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }

        blackEnvironment.SetActive(false);

    }
}