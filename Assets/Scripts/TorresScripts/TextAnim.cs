using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;
using TMPro;

public class TextAnim : MonoBehaviour
{
    public enum EmocionIA
    {
        Normal,
        Happy,
        Angry,
        Sad,
        Worry,
        Surprised,
        Actually,
        Excited
    }

    [Header("UI Text")]
    [SerializeField] private TextMeshProUGUI _textMeshPro;
    [TextArea(2, 4)]
    [Tooltip("Usa [PAUSE] para detener el avance automático hasta que el jugador complete una fase. Usa [ALERT] para disparar la emergencia.")]
    [SerializeField] private string[] stringArray;

    [SerializeField] private float timeBtwnChars = 0.04f;
    [SerializeField] private float timeBtwnPages = 1.8f;
    [SerializeField] private float timeBtwnWords = 2.0f;

    [Header("Límite de Caracteres por Panel")]
    [SerializeField] private int maxCharsPerPage = 42;

    [Header("Animator de la IA (Control Directo por Nombre)")]
    [SerializeField] private Animator aiAnimator;
    [SerializeField] private EmocionIA emocionInicial = EmocionIA.Normal;
    [SerializeField] private EmocionIA emocionEnAlerta = EmocionIA.Worry;
    [SerializeField] private string defaultNormalIdle = "Idle_Happy";

    [Header("Eventos del Ciclo de Juego")]
    [SerializeField] private VoidEventSO onSystemAlertChannel;
    [Tooltip("Se dispara cuando se detiene en una frase con [PAUSE].")]
    public UnityEvent onDialoguePaused;
    [Tooltip("Se dispara al terminar la última frase de todo el array.")]
    public UnityEvent onAllDialoguesFinished;

    [Header("Audio SFX (Typewriter y Voz Externa)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioSource voiceAudioSource;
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
    private bool isCurrentlyTyping = false;
    private bool isPausedWaitingForAction = false;

    private EmocionIA currentEmotion;
    private string currentPlayedState = "";
    private string currentNormalTalkState = "Normal_Talk1";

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

        currentEmotion = emocionInicial;
    }

    void Start()
    {
        if (_textMeshPro != null) _textMeshPro.text = "";

        PlayTargetAnimation(false);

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

    void Update()
    {
        if (aiAnimator == null) return;

        bool isVoicePlaying = (voiceAudioSource != null && voiceAudioSource.isPlaying);
        bool isSpeaking = isCurrentlyTyping || isVoicePlaying;

        PlayTargetAnimation(isSpeaking);
    }

    void OnDestroy()
    {
        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    private void PlayTargetAnimation(bool isSpeaking)
    {
        if (aiAnimator == null) return;

        string targetState = isSpeaking ? GetTalkStateName(currentEmotion) : GetIdleStateName(currentEmotion);

        if (currentPlayedState != targetState)
        {
            currentPlayedState = targetState;
            aiAnimator.Play(targetState);
        }
    }

    private string GetIdleStateName(EmocionIA emotion)
    {
        switch (emotion)
        {
            case EmocionIA.Normal: return defaultNormalIdle;
            case EmocionIA.Happy: return "Idle_Happy";
            case EmocionIA.Angry: return "Idle_Angry";
            case EmocionIA.Sad: return "Idle_Sad";
            case EmocionIA.Worry: return "Idle_Worry";
            case EmocionIA.Surprised: return "Idle_Surprised";
            case EmocionIA.Actually: return "Idle_Actually";
            case EmocionIA.Excited: return "Idle_Excited";
            default: return "Idle_Happy";
        }
    }

    private string GetTalkStateName(EmocionIA emotion)
    {
        switch (emotion)
        {
            case EmocionIA.Normal: return currentNormalTalkState;
            case EmocionIA.Happy: return "Happy_Talk";
            case EmocionIA.Angry: return "Angry_Talk";
            case EmocionIA.Sad: return "Sad_Talk";
            case EmocionIA.Worry: return "Worry_Talk";
            case EmocionIA.Surprised: return "Surprised_Talk";
            case EmocionIA.Actually: return "Actually_Talk";
            case EmocionIA.Excited: return "Excited_Talk";
            default: return "Happy_Talk";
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

    // Llama a este método desde GameLoopManager o TerminalStateManager para destrabar un [PAUSE]
    public void ReanudarDialogo()
    {
        if (!isPausedWaitingForAction) return;
        isPausedWaitingForAction = false;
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
            isCurrentlyTyping = false;
            Debug.Log("Fin de todos los diálogos.");
            onAllDialoguesFinished?.Invoke();
        }
    }

    private IEnumerator AnimateSentencePages(string fullSentence)
    {
        bool pauseAfterThisSentence = false;

        if (!string.IsNullOrEmpty(fullSentence))
        {
            if (fullSentence.Contains("[PAUSE]"))
            {
                pauseAfterThisSentence = true;
                fullSentence = fullSentence.Replace("[PAUSE]", "").TrimStart();
            }

            if (fullSentence.Contains("[ALERT]"))
            {
                if (onSystemAlertChannel != null)
                {
                    onSystemAlertChannel.Raise();
                }
                currentEmotion = emocionEnAlerta;
                fullSentence = fullSentence.Replace("[ALERT]", "").TrimStart();
            }

            fullSentence = ParseEmotionTags(fullSentence);
        }

        List<string> pages = SplitTextIntoPages(fullSentence, maxCharsPerPage);

        for (int p = 0; p < pages.Count; p++)
        {
            currentNormalTalkState = (Random.value > 0.5f) ? "Normal_Talk1" : "Normal_Talk2";
            currentPlayedState = "";

            string currentPageText = pages[p];
            _textMeshPro.text = currentPageText;
            _textMeshPro.maxVisibleCharacters = 0;
            _textMeshPro.ForceMeshUpdate();

            int totalCharacters = _textMeshPro.textInfo.characterCount;
            int visibleCount = 0;
            int audibleCounter = 0;

            isCurrentlyTyping = true;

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
            isCurrentlyTyping = false;

            if (p < pages.Count - 1)
            {
                yield return new WaitForSeconds(timeBtwnPages);
            }
        }

        currentTextIndex++;

        // Si la frase tenía [PAUSE], detiene el avance hasta que se llame a ReanudarDialogo()
        if (pauseAfterThisSentence)
        {
            isPausedWaitingForAction = true;
            onDialoguePaused?.Invoke();
            yield break;
        }

        if (currentTextIndex < stringArray.Length)
        {
            yield return new WaitForSeconds(timeBtwnWords);
            DisplayNextSentence();
        }
        else
        {
            yield return new WaitForSeconds(timeBtwnWords);
            onAllDialoguesFinished?.Invoke();
        }
    }

    private string ParseEmotionTags(string sentence)
    {
        if (sentence.Contains("[NORMAL]")) { currentEmotion = EmocionIA.Normal; sentence = sentence.Replace("[NORMAL]", ""); }
        if (sentence.Contains("[HAPPY]")) { currentEmotion = EmocionIA.Happy; sentence = sentence.Replace("[HAPPY]", ""); }
        if (sentence.Contains("[ANGRY]")) { currentEmotion = EmocionIA.Angry; sentence = sentence.Replace("[ANGRY]", ""); }
        if (sentence.Contains("[SAD]")) { currentEmotion = EmocionIA.Sad; sentence = sentence.Replace("[SAD]", ""); }
        if (sentence.Contains("[WORRY]")) { currentEmotion = EmocionIA.Worry; sentence = sentence.Replace("[WORRY]", ""); }
        if (sentence.Contains("[SURPRISED]")) { currentEmotion = EmocionIA.Surprised; sentence = sentence.Replace("[SURPRISED]", ""); }
        if (sentence.Contains("[ACTUALLY]")) { currentEmotion = EmocionIA.Actually; sentence = sentence.Replace("[ACTUALLY]", ""); }
        if (sentence.Contains("[EXCITED]")) { currentEmotion = EmocionIA.Excited; sentence = sentence.Replace("[EXCITED]", ""); }

        return sentence.TrimStart();
    }

    private List<string> SplitTextIntoPages(string text, int maxChars)
    {
        List<string> pages = new List<string>();
        if (string.IsNullOrEmpty(text)) return pages;

        string[] words = text.Split(' ');
        string currentBlock = "";

        foreach (string word in words)
        {
            if (string.IsNullOrEmpty(word)) continue;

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

            if ((currentBlock + word).Length <= maxChars)
            {
                currentBlock += word + " ";
            }
            else
            {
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