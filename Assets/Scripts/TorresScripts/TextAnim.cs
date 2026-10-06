using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using TMPro;

public class TextAnim : MonoBehaviour
{
    [Header("UI Text")]
    [SerializeField] private TextMeshProUGUI _textMeshPro;
    [TextArea(2, 4)]
    [SerializeField] private string[] stringArray;
    [SerializeField] private float timeBtwnChars = 0.04f;
    [Tooltip("Pausa de lectura al terminar un panel de 42 caracteres antes de limpiar y mostrar el siguiente.")]
    [SerializeField] private float timeBtwnPages = 1.8f;
    [Tooltip("Pausa al terminar todos los paneles de una frase antes de pasar al siguiente string del array.")]
    [SerializeField] private float timeBtwnWords = 2.0f;

    [Header("Límite de Caracteres por Panel")]
    [Tooltip("Cantidad máxima de caracteres visibles por panel.")]
    [SerializeField] private int maxCharsPerPage = 42;

    [Header("Audio SFX (Typewriter / Sintetizador)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip typeSound;
    [Range(0.5f, 1.5f)]
    [SerializeField] private float minPitch = 0.95f;
    [Range(0.5f, 1.5f)]
    [SerializeField] private float maxPitch = 1.08f;
    [Range(1, 4)]
    [SerializeField] private int playEveryNCharacters = 1;

    [Header("Video / Espera Inicial")]
    [SerializeField] private VideoPlayer introVideoPlayer;
    [SerializeField] private float initialDelaySeconds = 0f;
    [SerializeField] private bool waitBeforeStarting = true;

    private int currentTextIndex = 0;
    private Coroutine currentAnimRoutine;
    private bool isTextRunning = false;

    void Awake()
    {
        if (_textMeshPro == null)
            _textMeshPro = GetComponent<TextMeshProUGUI>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (_textMeshPro != null)
        {
            _textMeshPro.enableWordWrapping = true;
        }
    }

    void Start()
    {
        if (_textMeshPro != null) _textMeshPro.text = "";

        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached += OnVideoFinished;
        }

        if (waitBeforeStarting)
        {
            if (initialDelaySeconds > 0f)
            {
                StartCoroutine(WaitDelayRoutine());
            }
        }
        else
        {
            StartTextAnimation();
        }
    }

    void OnDestroy()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        StartTextAnimation();
    }

    private IEnumerator WaitDelayRoutine()
    {
        yield return new WaitForSeconds(initialDelaySeconds);
        StartTextAnimation();
    }

    public void StartTextAnimation()
    {
        if (isTextRunning) return;
        isTextRunning = true;
        currentTextIndex = 0;
        DisplayNextSentence();
    }

    private void DisplayNextSentence()
    {
        if (stringArray != null && currentTextIndex < stringArray.Length)
        {
            if (currentAnimRoutine != null) StopCoroutine(currentAnimRoutine);
            currentAnimRoutine = StartCoroutine(AnimateSentencePages(stringArray[currentTextIndex]));
        }
        else
        {
            Debug.Log("Fin del diálogo.");
        }
    }

    private IEnumerator AnimateSentencePages(string fullSentence)
    {
        // 1. Dividir la frase en bloques de hasta 42 caracteres sin romper palabras
        List<string> pages = SplitTextIntoPages(fullSentence, maxCharsPerPage);

        // 2. Tipear cada panel/página de forma secuencial
        for (int p = 0; p < pages.Count; p++)
        {
            string currentPageText = pages[p];

            _textMeshPro.text = currentPageText;
            _textMeshPro.maxVisibleCharacters = 0;
            _textMeshPro.ForceMeshUpdate();

            int totalCharacters = _textMeshPro.textInfo.characterCount;
            int visibleCount = 0;
            int audibleCounter = 0;

            // Animación letra por letra del panel actual
            while (visibleCount < totalCharacters)
            {
                visibleCount++;
                _textMeshPro.maxVisibleCharacters = visibleCount;

                if (visibleCount <= _textMeshPro.textInfo.characterInfo.Length)
                {
                    TMP_CharacterInfo charInfo = _textMeshPro.textInfo.characterInfo[visibleCount - 1];
                    if (charInfo.isVisible)
                    {
                        audibleCounter++;
                        if (audibleCounter % playEveryNCharacters == 0)
                        {
                            PlayTypeSound();
                        }
                    }
                }

                yield return new WaitForSeconds(timeBtwnChars);
            }

            _textMeshPro.maxVisibleCharacters = int.MaxValue;

            // Pausa entre paneles si aún quedan partes por mostrar de esta misma frase
            if (p < pages.Count - 1)
            {
                yield return new WaitForSeconds(timeBtwnPages);
            }
        }

        currentTextIndex++;

        // Pausa antes de pasar al siguiente elemento de stringArray
        if (currentTextIndex < stringArray.Length)
        {
            yield return new WaitForSeconds(timeBtwnWords);
            DisplayNextSentence();
        }
    }

    /// <summary>
    /// Divide el texto en fragmentos de tamaño máximo (42 chars), cortando por palabras completas.
    /// </summary>
    private List<string> SplitTextIntoPages(string text, int maxChars)
    {
        List<string> pages = new List<string>();
        if (string.IsNullOrEmpty(text)) return pages;

        string[] words = text.Split(' ');
        string currentBlock = "";

        foreach (string word in words)
        {
            if (string.IsNullOrEmpty(word)) continue;

            // Caso extremo: una sola palabra supera los 42 caracteres
            if (word.Length > maxChars)
            {
                if (!string.IsNullOrEmpty(currentBlock))
                {
                    pages.Add(currentBlock.Trim());
                    currentBlock = "";
                }

                string remaining = word;
                while (remaining.Length > maxChars)
                {
                    pages.Add(remaining.Substring(0, maxChars));
                    remaining = remaining.Substring(maxChars);
                }
                currentBlock = remaining + " ";
                continue;
            }

            // Si al sumar la palabra cabe dentro del límite de 42 caracteres
            if ((currentBlock + word).Length <= maxChars)
            {
                currentBlock += word + " ";
            }
            else
            {
                // Guarda el panel actual y arranca el siguiente
                pages.Add(currentBlock.Trim());
                currentBlock = word + " ";
            }
        }

        if (!string.IsNullOrEmpty(currentBlock.Trim()))
        {
            pages.Add(currentBlock.Trim());
        }

        return pages;
    }

    private void PlayTypeSound()
    {
        if (audioSource == null || typeSound == null) return;
        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(typeSound);
    }
}