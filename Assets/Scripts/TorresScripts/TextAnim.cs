using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
    [Tooltip("Pon [AUDIO:0] en el primer elemento del párrafo; el script calculará el tiempo de ese elemento y los siguientes automáticamente.")]
    [SerializeField] private string[] stringArray;

    [Header("Tiempos Manuales (Cuando NO hay voz sonando)")]
    [SerializeField] private float timeBtwnChars = 0.04f;
    [SerializeField] private float timeBtwnPages = 1.8f;
    [SerializeField] private float timeBtwnWords = 2.0f;

    [Header("Límite de Caracteres por Panel")]
    [SerializeField] private int maxCharsPerPage = 42;

    [Header("Audios y Sincronización Automática")]
    [Tooltip("Arrastra aquí tus audios. Llámalos con [AUDIO:0], [AUDIO:1], etc.")]
    [SerializeField] private AudioClip[] voiceClips;
    [Tooltip("Calcula automáticamente la velocidad de las letras para que los elementos calzen exacto con la duración del audio.")]
    [SerializeField] private bool sincronizarVelocidadConAudio = true;
    [Tooltip("Pausa breve (en segundos) entre paneles de 42 letras y entre elementos mientras el locutor sigue hablando.")]
    [SerializeField] private float pausaEnAudio = 0.35f;
    [Tooltip("Opcional: Silencia el bip de máquina de escribir mientras suena la voz.")]
    [SerializeField] private bool silenciarTecleoDuranteVoz = false;

    [Header("Animator de la IA (Control Directo por Nombre)")]
    [SerializeField] private Animator aiAnimator;
    [SerializeField] private EmocionIA emocionInicial = EmocionIA.Normal;
    [SerializeField] private EmocionIA emocionEnAlerta = EmocionIA.Worry;
    [SerializeField] private string defaultNormalIdle = "Idle_Happy";

    [Header("Eventos del Ciclo de Juego")]
    [SerializeField] private VoidEventSO onSystemAlertChannel;
    public UnityEngine.Events.UnityEvent onDialoguePaused;
    public UnityEngine.Events.UnityEvent onAllDialoguesFinished;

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

    // Variables de velocidad dinámica auto-calculada
    private bool usingAutoAudioTiming = false;
    private float activeCharDelay = 0.04f;
    private float activePageDelay = 1.8f;
    private float activeElementDelay = 2.0f;

    private EmocionIA currentEmotion;
    private string currentPlayedState = "";
    private string currentNormalTalkState = "Normal_Talk1";

    private Image uiImageComponent;
    private SpriteRenderer spriteRendererComponent;

    void Awake()
    {
        if (_textMeshPro == null)
            _textMeshPro = GetComponent<TextMeshProUGUI>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (voiceAudioSource == null || voiceAudioSource == audioSource)
        {
            voiceAudioSource = gameObject.AddComponent<AudioSource>();
            voiceAudioSource.playOnAwake = false;
            voiceAudioSource.spatialBlend = 0f;
        }

        if (_textMeshPro != null)
            _textMeshPro.enableWordWrapping = true;

        if (aiAnimator == null)
        {
            aiAnimator = GetComponentInChildren<Animator>();
            if (aiAnimator == null && transform.parent != null)
                aiAnimator = transform.parent.GetComponentInChildren<Animator>();
        }

        if (aiAnimator != null)
        {
            aiAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            aiAnimator.updateMode = AnimatorUpdateMode.Normal;

            uiImageComponent = aiAnimator.GetComponent<Image>();
            spriteRendererComponent = aiAnimator.GetComponent<SpriteRenderer>();

            if (uiImageComponent != null && spriteRendererComponent == null)
            {
                spriteRendererComponent = aiAnimator.gameObject.AddComponent<SpriteRenderer>();
                spriteRendererComponent.enabled = false;
            }
        }
        else
        {
            Debug.LogError("[TextAnim] ¡No has asignado el 'Ai Animator' en el Inspector de TextAnim!");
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

    void LateUpdate()
    {
        if (uiImageComponent != null && spriteRendererComponent != null && spriteRendererComponent.sprite != null)
        {
            uiImageComponent.sprite = spriteRendererComponent.sprite;
        }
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
        if (aiAnimator == null || !aiAnimator.gameObject.activeInHierarchy) return;

        string targetState = isSpeaking ? GetTalkStateName(currentEmotion) : GetIdleStateName(currentEmotion);

        if (currentPlayedState != targetState)
        {
            int stateHash = Animator.StringToHash(targetState);

            if (aiAnimator.HasState(0, stateHash))
            {
                currentPlayedState = targetState;
                aiAnimator.Play(stateHash, 0, 0f);
            }
            else
            {
                Debug.LogWarning($"[TextAnim] El estado '{targetState}' no existe en la Capa 0 de tu Animator Controller.");
                currentPlayedState = targetState;
            }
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
            onAllDialoguesFinished?.Invoke();
        }
    }

    private IEnumerator AnimateSentencePages(string fullSentence)
    {
        bool pauseAfterThisSentence = false;

        if (!string.IsNullOrEmpty(fullSentence))
        {
            // Si este elemento inicia un nuevo [AUDIO:X] y todavía quedaba un resto del audio anterior, espera a que termine
            if (fullSentence.Contains("[AUDIO:"))
            {
                while (voiceAudioSource != null && voiceAudioSource.isPlaying)
                {
                    yield return null;
                }
            }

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

            // Detectar etiqueta [AUDIO:X], reproducir el clip y calcular tiempos de todo el bloque
            while (fullSentence.Contains("[AUDIO:"))
            {
                int audioTagIndex = fullSentence.IndexOf("[AUDIO:");
                int closingBracket = fullSentence.IndexOf("]", audioTagIndex);

                if (closingBracket != -1)
                {
                    string numberStr = fullSentence.Substring(audioTagIndex + 7, closingBracket - (audioTagIndex + 7)).Trim();
                    if (int.TryParse(numberStr, out int clipIndex))
                    {
                        AudioClip clip = PlayVoiceClip(clipIndex);
                        if (clip != null && sincronizarVelocidadConAudio)
                        {
                            CalcularTiemposParaBloqueDeAudio(currentTextIndex, clip.length);
                        }
                    }
                    fullSentence = fullSentence.Remove(audioTagIndex, (closingBracket - audioTagIndex) + 1).TrimStart();
                }
                else
                {
                    break;
                }
            }

            fullSentence = ParseEmotionTags(fullSentence);
        }

        // Si en este momento no hay ningún audio sonando, usa los tiempos manuales normales
        if (voiceAudioSource == null || !voiceAudioSource.isPlaying)
        {
            usingAutoAudioTiming = false;
        }

        float charDelay = usingAutoAudioTiming ? activeCharDelay : timeBtwnChars;
        float pageDelay = usingAutoAudioTiming ? activePageDelay : timeBtwnPages;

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

                yield return new WaitForSeconds(charDelay);
            }

            _textMeshPro.maxVisibleCharacters = int.MaxValue;
            isCurrentlyTyping = false;

            if (p < pages.Count - 1)
            {
                yield return new WaitForSeconds(pageDelay);
            }
        }

        currentTextIndex++;

        if (pauseAfterThisSentence)
        {
            while (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                yield return null;
            }

            usingAutoAudioTiming = false;
            isPausedWaitingForAction = true;
            onDialoguePaused?.Invoke();
            yield break;
        }

        if (currentTextIndex < stringArray.Length)
        {
            float elementDelay = (usingAutoAudioTiming && voiceAudioSource != null && voiceAudioSource.isPlaying)
                ? activeElementDelay
                : timeBtwnWords;

            yield return new WaitForSeconds(elementDelay);
            DisplayNextSentence();
        }
        else
        {
            while (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                yield return null;
            }

            yield return new WaitForSeconds(timeBtwnWords);
            onAllDialoguesFinished?.Invoke();
        }
    }

    /// <summary>
    /// Escanea desde startIndex todos los elementos que abarca este audio y calcula la velocidad exacta por letra.
    /// </summary>
    private void CalcularTiemposParaBloqueDeAudio(int startIndex, float clipDuration)
    {
        int totalChars = 0;
        int totalPageTransitions = 0;
        int elementsInBlock = 0;

        for (int i = startIndex; i < stringArray.Length; i++)
        {
            string raw = stringArray[i] ?? "";

            // Si un elemento posterior tiene su propio [AUDIO:X], el bloque actual termina justo antes
            if (i > startIndex && raw.Contains("[AUDIO:"))
            {
                break;
            }

            bool endsWithPause = raw.Contains("[PAUSE]");
            string cleanText = LimpiarTodasLasEtiquetas(raw);
            List<string> pages = SplitTextIntoPages(cleanText, maxCharsPerPage);

            foreach (string page in pages)
            {
                totalChars += page.Length;
            }

            if (pages.Count > 1)
            {
                totalPageTransitions += (pages.Count - 1);
            }

            elementsInBlock++;

            // Si este elemento tiene [PAUSE], el párrafo hablado termina aquí
            if (endsWithPause)
            {
                break;
            }
        }

        int totalElementTransitions = Mathf.Max(0, elementsInBlock - 1);
        int totalPausesCount = totalPageTransitions + totalElementTransitions;

        // Calcula cuánto tiempo ocuparán las breves pausas entre paneles/elementos (máximo el 30% del audio)
        float pauseTimeTotal = totalPausesCount * pausaEnAudio;
        float maxAllowedPauseTime = clipDuration * 0.30f;

        if (pauseTimeTotal > maxAllowedPauseTime && totalPausesCount > 0)
        {
            activePageDelay = maxAllowedPauseTime / totalPausesCount;
            activeElementDelay = activePageDelay;
            pauseTimeTotal = maxAllowedPauseTime;
        }
        else
        {
            activePageDelay = pausaEnAudio;
            activeElementDelay = pausaEnAudio;
        }

        // El tiempo restante del audio se reparte exactamente entre todas las letras del bloque
        float availableTypingTime = Mathf.Max(0.5f, clipDuration - pauseTimeTotal);
        activeCharDelay = (totalChars > 0) ? (availableTypingTime / totalChars) : timeBtwnChars;
        usingAutoAudioTiming = true;

        Debug.Log($"[TextAnim Auto-Sync] Audio ({clipDuration:F1}s) repartido en {elementsInBlock} elementos y {totalChars} letras -> {activeCharDelay:F3}s por letra.");
    }

    private string LimpiarTodasLasEtiquetas(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        text = text.Replace("[PAUSE]", "").Replace("[ALERT]", "");
        text = text.Replace("[NORMAL]", "").Replace("[HAPPY]", "").Replace("[ANGRY]", "").Replace("[SAD]", "");
        text = text.Replace("[WORRY]", "").Replace("[SURPRISED]", "").Replace("[ACTUALLY]", "").Replace("[EXCITED]", "");

        while (text.Contains("[AUDIO:"))
        {
            int start = text.IndexOf("[AUDIO:");
            int end = text.IndexOf("]", start);
            if (end != -1)
                text = text.Remove(start, (end - start) + 1);
            else
                break;
        }

        return text.Trim();
    }

    private AudioClip PlayVoiceClip(int index)
    {
        if (voiceAudioSource == null || voiceClips == null) return null;

        if (index >= 0 && index < voiceClips.Length && voiceClips[index] != null)
        {
            voiceAudioSource.Stop();
            voiceAudioSource.clip = voiceClips[index];
            voiceAudioSource.Play();
            return voiceClips[index];
        }

        Debug.LogWarning($"[TextAnim] No se encontró un AudioClip válido en la casilla {index} de Voice Clips.");
        return null;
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

        if (silenciarTecleoDuranteVoz && voiceAudioSource != null && voiceAudioSource.isPlaying)
            return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(typeSound);
    }
}