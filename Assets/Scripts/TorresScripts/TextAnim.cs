using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR;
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

    private enum TipoBotonMando
    {
        Ninguno,
        Cualquiera,
        Trigger,
        Grip
    }

    [Header("UI Text")]
    [SerializeField] private TextMeshProUGUI _textMeshPro;
    [TextArea(2, 4)]
    [Tooltip("Etiquetas: [SCREEN:0], [PAUSE], [ALERT], [WAIT_MOVE], [WAIT_BUTTON], [AUDIO:0], [VIDEO:0] y emociones.")]
    [SerializeField] private string[] stringArray;

    [Header("Control de Pantallas de la IA ([SCREEN:X])")]
    [Tooltip("Referencia a IAFollower. Si se deja vacío, se busca automáticamente.")]
    [SerializeField] private IAFollower iaScreenController;

    [Header("Tiempos Manuales (Cuando NO hay voz sonando)")]
    [SerializeField] private float timeBtwnChars = 0.04f;
    [SerializeField] private float timeBtwnPages = 1.8f;
    [SerializeField] private float timeBtwnWords = 2.0f;

    [Header("Límite de Caracteres por Panel")]
    [SerializeField] private int maxCharsPerPage = 42;

    [Header("Comprobación de Mandos VR ([WAIT_MOVE] y [WAIT_BUTTON])")]
    [Tooltip("Arrastra la cámara VR o el XR Origin. Si lo dejas vacío, usa Camera.main automáticamente.")]
    [SerializeField] private Transform playerTransform;
    [Tooltip("Distancia en metros que debe desplazarse el jugador para superar [WAIT_MOVE].")]
    [SerializeField] private float distanciaMinimaMovimiento = 0.25f;
    [Tooltip("Si está activo, mover el joystick del mando VR también da por superado [WAIT_MOVE].")]
    [SerializeField] private bool detectarJoystickEnWaitMove = true;
    [Tooltip("Tiempo máximo de seguridad (en segundos) por si el usuario no presiona el botón (0 = esperar siempre).")]
    [SerializeField] private float tiempoMaximoEsperaTutorial = 0f;
    [Tooltip("Tecla en PC para saltar la comprobación de mando al probar en el Editor.")]
    [SerializeField] private KeyCode teclaDebugSaltarEspera = KeyCode.Tab;

    [Header("Audios y Sincronización Automática ([AUDIO:X])")]
    [Tooltip("Arrastra aquí tus audios. Llámalos con [AUDIO:0], [AUDIO:1], etc.")]
    [SerializeField] private AudioClip[] voiceClips;
    [Tooltip("Calcula automáticamente la velocidad de las letras para calzar con la duración del audio.")]
    [SerializeField] private bool sincronizarVelocidadConAudio = true;
    [Tooltip("Pausa breve (en segundos) entre paneles de 42 letras y entre elementos mientras dura el audio.")]
    [SerializeField] private float pausaEnAudio = 0.35f;
    [Tooltip("Opcional: Silencia el bip de máquina de escribir mientras suena la voz.")]
    [SerializeField] private bool silenciarTecleoDuranteVoz = false;

    [Header("VideoPlayer Intermedio ([VIDEO:X])")]
    [Tooltip("Arrastra aquí el VideoPlayer que reproducirá el video mientras el texto se pausa.")]
    [SerializeField] private VideoPlayer midVideoPlayer;
    [Tooltip("Arrastra aquí tus clips de video para llamarlos con [VIDEO:0], [VIDEO:1], etc.")]
    [SerializeField] private VideoClip[] videoClips;
    [Tooltip("Si está activo, el GameObject del VideoPlayer se enciende al iniciar el video y se apaga al terminar.")]
    [SerializeField] private bool encenderYApagarObjetoVideoPlayer = true;
    [Tooltip("Si está activo, borra las letras del cuadro de diálogo mientras el video se está reproduciendo.")]
    [SerializeField] private bool limpiarTextoDuranteVideo = true;
    [Tooltip("Opcional: Si la pantalla donde se ve el video es otro objeto distinto al del VideoPlayer, arrástrala aquí.")]
    [SerializeField] private GameObject midVideoScreen;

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

    [Header("Video / Espera Inicial (Intro)")]
    [SerializeField] private VideoPlayer introVideoPlayer;
    [SerializeField] private float initialDelaySeconds = 0f;
    [SerializeField] private bool waitBeforeStarting = true;

    private int currentTextIndex = 0;
    private Coroutine currentAnimRoutine;
    private bool isTextRunning = false;
    private bool isCurrentlyTyping = false;
    private bool isPausedWaitingForAction = false;
    private bool isMidVideoPlaying = false;

    private bool usingAutoAudioTiming = false;
    private float activeCharDelay = 0.04f;
    private float activePageDelay = 1.8f;
    private float activeElementDelay = 2.0f;

    private EmocionIA currentEmotion;
    private string currentPlayedState = "";
    private string currentNormalTalkState = "Normal_Talk1";

    private Image uiImageComponent;
    private SpriteRenderer spriteRendererComponent;
    private readonly List<InputDevice> vrControllers = new List<InputDevice>();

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

        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        if (iaScreenController == null)
        {
            iaScreenController = GetComponentInParent<IAFollower>();
            if (iaScreenController == null)
                iaScreenController = FindFirstObjectByType<IAFollower>();
        }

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

        if (introVideoPlayer != null)
        {
            introVideoPlayer.loopPointReached += OnIntroVideoFinished;
        }

        if (midVideoPlayer != null)
        {
            midVideoPlayer.playOnAwake = false;
            midVideoPlayer.isLooping = false;
            midVideoPlayer.loopPointReached += OnMidVideoFinished;

            if (encenderYApagarObjetoVideoPlayer && midVideoPlayer.gameObject != this.gameObject)
            {
                midVideoPlayer.gameObject.SetActive(false);
            }
        }

        if (midVideoScreen != null && encenderYApagarObjetoVideoPlayer)
        {
            midVideoScreen.SetActive(false);
        }

        PlayTargetAnimation(false);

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
        bool isSpeaking = !isMidVideoPlaying && (isCurrentlyTyping || isVoicePlaying);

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
            introVideoPlayer.loopPointReached -= OnIntroVideoFinished;
        }

        if (midVideoPlayer != null)
        {
            midVideoPlayer.loopPointReached -= OnMidVideoFinished;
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

    private void OnIntroVideoFinished(VideoPlayer source)
    {
        StartTextAnimation();
    }

    private void OnMidVideoFinished(VideoPlayer source)
    {
        isMidVideoPlaying = false;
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
        bool waitMoveAfterSentence = false;
        TipoBotonMando tipoBotonEsperado = TipoBotonMando.Ninguno;
        int cantidadPulsacionesRequeridas = 0;
        int videoToPlayBeforeText = -1;
        int videoToPlayAfterText = -1;

        if (!string.IsNullOrEmpty(fullSentence))
        {
            ProcesarEtiquetaPantalla(ref fullSentence, "[SCREEN:");
            ProcesarEtiquetaPantalla(ref fullSentence, "[PANTALLA:");

            if (fullSentence.Contains("[PAUSE]"))
            {
                pauseAfterThisSentence = true;
                fullSentence = fullSentence.Replace("[PAUSE]", "").TrimStart();
            }

            if (fullSentence.Contains("[WAIT_MOVE]"))
            {
                waitMoveAfterSentence = true;
                fullSentence = fullSentence.Replace("[WAIT_MOVE]", "").TrimStart();
            }

            ExtraerEtiquetaBoton(ref fullSentence, "[WAIT_TRIGGER", TipoBotonMando.Trigger, ref tipoBotonEsperado, ref cantidadPulsacionesRequeridas);
            ExtraerEtiquetaBoton(ref fullSentence, "[WAIT_GRIP", TipoBotonMando.Grip, ref tipoBotonEsperado, ref cantidadPulsacionesRequeridas);
            ExtraerEtiquetaBoton(ref fullSentence, "[WAIT_BUTTON", TipoBotonMando.Cualquiera, ref tipoBotonEsperado, ref cantidadPulsacionesRequeridas);

            if (fullSentence.Contains("[ALERT]"))
            {
                if (onSystemAlertChannel != null)
                {
                    onSystemAlertChannel.Raise();
                }
                currentEmotion = emocionEnAlerta;
                fullSentence = fullSentence.Replace("[ALERT]", "").TrimStart();
            }

            if (fullSentence.Contains("[VIDEO:"))
            {
                int videoTagIndex = fullSentence.IndexOf("[VIDEO:");
                int closingBracket = fullSentence.IndexOf("]", videoTagIndex);

                if (closingBracket != -1)
                {
                    string numberStr = fullSentence.Substring(videoTagIndex + 7, closingBracket - (videoTagIndex + 7)).Trim();
                    string textBeforeTag = LimpiarTodasLasEtiquetas(fullSentence.Substring(0, videoTagIndex));

                    if (int.TryParse(numberStr, out int parsedVideoIndex))
                    {
                        if (string.IsNullOrEmpty(textBeforeTag))
                            videoToPlayBeforeText = parsedVideoIndex;
                        else
                            videoToPlayAfterText = parsedVideoIndex;
                    }

                    fullSentence = fullSentence.Remove(videoTagIndex, (closingBracket - videoTagIndex) + 1).TrimStart();
                }
            }

            if (videoToPlayBeforeText != -1)
            {
                yield return StartCoroutine(ReproducirYEsperarVideoRoutine(videoToPlayBeforeText));
            }

            if (fullSentence.Contains("[AUDIO:"))
            {
                while (voiceAudioSource != null && voiceAudioSource.isPlaying)
                {
                    yield return null;
                }
            }

            while (fullSentence.Contains("[AUDIO:"))
            {
                int audioTagIndex = fullSentence.IndexOf("[AUDIO:");
                int closingBracket = fullSentence.IndexOf("]", audioTagIndex);

                if (closingBracket != -1)
                {
                    string numberStr = fullSentence.Substring(audioTagIndex + 7, closingBracket - (audioTagIndex + 7)).Trim();
                    if (int.TryParse(numberStr, out int clipIndex))
                    {
                        AudioClip aClip = PlayVoiceClip(clipIndex);
                        if (aClip != null && sincronizarVelocidadConAudio)
                        {
                            CalcularTiemposParaBloqueDeAudio(currentTextIndex, aClip.length);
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

        if (voiceAudioSource == null || !voiceAudioSource.isPlaying)
        {
            usingAutoAudioTiming = false;
        }

        float charDelay = usingAutoAudioTiming ? activeCharDelay : timeBtwnChars;
        float pageDelay = usingAutoAudioTiming ? activePageDelay : timeBtwnPages;

        List<string> pages = SplitTextIntoPages(fullSentence, maxCharsPerPage);

        for (int p = 0; p < pages.Count; p++)
        {
            currentNormalTalkState = (UnityEngine.Random.value > 0.5f) ? "Normal_Talk1" : "Normal_Talk2";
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

        if (videoToPlayAfterText != -1)
        {
            yield return StartCoroutine(ReproducirYEsperarVideoRoutine(videoToPlayAfterText));
        }

        if (waitMoveAfterSentence)
        {
            yield return StartCoroutine(EsperarMovimientoJugadorRoutine());
        }

        if (tipoBotonEsperado != TipoBotonMando.Ninguno && cantidadPulsacionesRequeridas > 0)
        {
            yield return StartCoroutine(EsperarBotonMandoVRRoutine(tipoBotonEsperado, cantidadPulsacionesRequeridas));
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
            if (pages.Count == 0 && (videoToPlayBeforeText != -1 || videoToPlayAfterText != -1))
            {
                DisplayNextSentence();
                yield break;
            }

            if (waitMoveAfterSentence || tipoBotonEsperado != TipoBotonMando.Ninguno)
            {
                DisplayNextSentence();
                yield break;
            }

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

    private void ProcesarEtiquetaPantalla(ref string sentence, string tagPrefix)
    {
        while (true)
        {
            int tagStart = sentence.IndexOf(tagPrefix, StringComparison.OrdinalIgnoreCase);
            if (tagStart == -1) break;

            int tagEnd = sentence.IndexOf("]", tagStart);
            if (tagEnd == -1) break;

            string valor = sentence.Substring(tagStart + tagPrefix.Length, tagEnd - (tagStart + tagPrefix.Length)).Trim();

            if (iaScreenController == null)
            {
                iaScreenController = FindFirstObjectByType<IAFollower>();
            }

            if (iaScreenController != null)
            {
                if (int.TryParse(valor, out int screenIndex))
                {
                    iaScreenController.SaltarAPantalla(screenIndex);
                }
                else
                {
                    iaScreenController.SaltarAPantallaPorNombre(valor);
                }
            }
            else
            {
                Debug.LogWarning("[TextAnim] Se encontró [SCREEN:...] pero no hay ningún IAFollower activo en la escena.");
            }

            sentence = sentence.Remove(tagStart, (tagEnd - tagStart) + 1).TrimStart();
        }
    }

    private void ExtraerEtiquetaBoton(ref string sentence, string prefijoTag, TipoBotonMando tipo, ref TipoBotonMando tipoSalida, ref int cantidadSalida)
    {
        while (sentence.Contains(prefijoTag))
        {
            int tagStart = sentence.IndexOf(prefijoTag);
            int tagEnd = sentence.IndexOf("]", tagStart);

            if (tagEnd != -1)
            {
                tipoSalida = tipo;
                string inside = sentence.Substring(tagStart + prefijoTag.Length, tagEnd - (tagStart + prefijoTag.Length)).Trim();
                if (inside.StartsWith(":"))
                {
                    string numStr = inside.Substring(1).Trim();
                    if (int.TryParse(numStr, out int count) && count > 0)
                        cantidadSalida = count;
                    else
                        cantidadSalida = 1;
                }
                else
                {
                    cantidadSalida = 1;
                }

                sentence = sentence.Remove(tagStart, (tagEnd - tagStart) + 1).TrimStart();
            }
            else
            {
                break;
            }
        }
    }

    private IEnumerator EsperarMovimientoJugadorRoutine()
    {
        while (voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            yield return null;
        }

        usingAutoAudioTiming = false;

        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        Vector2 startPosXZ = playerTransform != null
            ? new Vector2(playerTransform.position.x, playerTransform.position.z)
            : Vector2.zero;

        float timer = 0f;

        while (true)
        {
            if (playerTransform != null)
            {
                Vector2 currentPosXZ = new Vector2(playerTransform.position.x, playerTransform.position.z);
                if (Vector2.Distance(startPosXZ, currentPosXZ) >= distanciaMinimaMovimiento)
                    break;
            }

            if (detectarJoystickEnWaitMove && JoystickMandoVRMovido())
                break;

            if (Input.GetKeyDown(teclaDebugSaltarEspera))
                break;

            if (tiempoMaximoEsperaTutorial > 0f)
            {
                timer += Time.deltaTime;
                if (timer >= tiempoMaximoEsperaTutorial)
                    break;
            }

            yield return null;
        }
    }

    private IEnumerator EsperarBotonMandoVRRoutine(TipoBotonMando tipo, int cantidadRequerida)
    {
        while (voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            yield return null;
        }

        usingAutoAudioTiming = false;

        int pulsacionesContadas = 0;
        bool estabaPresionado = EstaBotonMandoPresionado(tipo);
        float timer = 0f;

        while (pulsacionesContadas < cantidadRequerida)
        {
            bool presionadoAhora = EstaBotonMandoPresionado(tipo);

            if (presionadoAhora && !estabaPresionado)
            {
                pulsacionesContadas++;
            }

            estabaPresionado = presionadoAhora;

            if (Input.GetKeyDown(teclaDebugSaltarEspera))
                break;

            if (tiempoMaximoEsperaTutorial > 0f)
            {
                timer += Time.deltaTime;
                if (timer >= tiempoMaximoEsperaTutorial)
                    break;
            }

            yield return null;
        }
    }

    private bool EstaBotonMandoPresionado(TipoBotonMando tipo)
    {
        vrControllers.Clear();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, vrControllers);

        foreach (InputDevice device in vrControllers)
        {
            if (!device.isValid) continue;

            bool trigger = (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool tBtn) && tBtn) ||
                           (device.TryGetFeatureValue(CommonUsages.trigger, out float tVal) && tVal > 0.6f);

            bool grip = (device.TryGetFeatureValue(CommonUsages.gripButton, out bool gBtn) && gBtn) ||
                        (device.TryGetFeatureValue(CommonUsages.grip, out float gVal) && gVal > 0.6f);

            bool primary = device.TryGetFeatureValue(CommonUsages.primaryButton, out bool pBtn) && pBtn;
            bool secondary = device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sBtn) && sBtn;
            bool stickClick = device.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool stBtn) && stBtn;

            switch (tipo)
            {
                case TipoBotonMando.Trigger:
                    if (trigger) return true;
                    break;
                case TipoBotonMando.Grip:
                    if (grip) return true;
                    break;
                case TipoBotonMando.Cualquiera:
                    if (trigger || grip || primary || secondary || stickClick) return true;
                    break;
            }
        }

        return false;
    }

    private bool JoystickMandoVRMovido()
    {
        vrControllers.Clear();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, vrControllers);

        foreach (InputDevice device in vrControllers)
        {
            if (!device.isValid) continue;

            if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis) && axis.magnitude > 0.45f)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator ReproducirYEsperarVideoRoutine(int index)
    {
        isCurrentlyTyping = false;

        while (voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            yield return null;
        }

        usingAutoAudioTiming = false;

        if (midVideoPlayer == null)
        {
            Debug.LogError("[TextAnim] ¡Usaste [VIDEO:X] pero no asignaste el 'Mid Video Player' en el Inspector!");
            yield break;
        }

        VideoClip selectedClip = null;
        if (videoClips != null && index >= 0 && index < videoClips.Length && videoClips[index] != null)
        {
            selectedClip = videoClips[index];
        }
        else if (midVideoPlayer.clip != null)
        {
            selectedClip = midVideoPlayer.clip;
        }

        if (selectedClip == null)
        {
            Debug.LogWarning($"[TextAnim] No se encontró un VideoClip en la casilla {index} de Video Clips ni en el VideoPlayer.");
            yield break;
        }

        if (limpiarTextoDuranteVideo && _textMeshPro != null)
        {
            _textMeshPro.text = "";
        }

        if (midVideoScreen != null)
        {
            midVideoScreen.SetActive(true);
        }

        if (!midVideoPlayer.gameObject.activeSelf)
        {
            midVideoPlayer.gameObject.SetActive(true);
        }

        midVideoPlayer.enabled = true;
        midVideoPlayer.Stop();
        midVideoPlayer.isLooping = false;
        midVideoPlayer.clip = selectedClip;

        isMidVideoPlaying = true;
        midVideoPlayer.Play();

        float safetyTimer = 0f;
        float maxWaitTime = (float)selectedClip.length + 2.0f;

        while (isMidVideoPlaying && safetyTimer < maxWaitTime)
        {
            safetyTimer += Time.deltaTime;
            yield return null;
        }

        isMidVideoPlaying = false;
        midVideoPlayer.Stop();

        if (encenderYApagarObjetoVideoPlayer && midVideoPlayer.gameObject != this.gameObject)
        {
            midVideoPlayer.gameObject.SetActive(false);
        }

        if (encenderYApagarObjetoVideoPlayer && midVideoScreen != null)
        {
            midVideoScreen.SetActive(false);
        }
    }

    private void CalcularTiemposParaBloqueDeAudio(int startIndex, float clipDuration)
    {
        int totalChars = 0;
        int totalPageTransitions = 0;
        int elementsInBlock = 0;

        for (int i = startIndex; i < stringArray.Length; i++)
        {
            string raw = stringArray[i] ?? "";

            if (i > startIndex && (raw.Contains("[AUDIO:") || raw.Contains("[VIDEO:")))
            {
                break;
            }

            bool stopsAfterElement = raw.Contains("[PAUSE]") ||
                                     raw.Contains("[WAIT_MOVE]") ||
                                     raw.Contains("[WAIT_BUTTON") ||
                                     raw.Contains("[WAIT_TRIGGER") ||
                                     raw.Contains("[WAIT_GRIP") ||
                                     raw.Contains("[VIDEO:");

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

            if (stopsAfterElement)
            {
                break;
            }
        }

        if (totalChars == 0)
        {
            usingAutoAudioTiming = false;
            return;
        }

        int totalElementTransitions = Mathf.Max(0, elementsInBlock - 1);
        int totalPausesCount = totalPageTransitions + totalElementTransitions;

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

        float availableTypingTime = Mathf.Max(0.5f, clipDuration - pauseTimeTotal);
        activeCharDelay = availableTypingTime / totalChars;
        usingAutoAudioTiming = true;
    }

    private string LimpiarTodasLasEtiquetas(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        text = text.Replace("[PAUSE]", "").Replace("[ALERT]", "").Replace("[WAIT_MOVE]", "");
        text = text.Replace("[NORMAL]", "").Replace("[HAPPY]", "").Replace("[ANGRY]", "").Replace("[SAD]", "");
        text = text.Replace("[WORRY]", "").Replace("[SURPRISED]", "").Replace("[ACTUALLY]", "").Replace("[EXCITED]", "");

        RemoverBloqueEtiqueta(ref text, "[SCREEN:");
        RemoverBloqueEtiqueta(ref text, "[PANTALLA:");
        RemoverBloqueEtiqueta(ref text, "[WAIT_BUTTON");
        RemoverBloqueEtiqueta(ref text, "[WAIT_TRIGGER");
        RemoverBloqueEtiqueta(ref text, "[WAIT_GRIP");
        RemoverBloqueEtiqueta(ref text, "[AUDIO:");
        RemoverBloqueEtiqueta(ref text, "[VIDEO:");

        return text.Trim();
    }

    private void RemoverBloqueEtiqueta(ref string text, string tagPrefix)
    {
        while (true)
        {
            int start = text.IndexOf(tagPrefix, StringComparison.OrdinalIgnoreCase);
            if (start == -1) break;

            int end = text.IndexOf("]", start);
            if (end != -1)
                text = text.Remove(start, (end - start) + 1);
            else
                break;
        }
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

        audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(typeSound);
    }
}