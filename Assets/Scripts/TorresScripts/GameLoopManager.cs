using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameLoopManager : MonoBehaviour
{
    public enum FaseJuego
    {
        IntroYBienvenida,
        ExplorandoPlaneta,
        EmergenciaSatelite,
        DespedidaFinal,
        Terminado
    }

    [Header("Referencias Principales")]
    [SerializeField] private TextAnim textAnim;
    [SerializeField] private DetectorZone detectorZone;
    [Tooltip("Opcional: Si lo dejas vacío, lo busca automáticamente en la escena.")]
    [SerializeField] private TerminalStateManager terminalStateManager;

    [Header("Configuración Fase Exploración (Planeta)")]
    [Tooltip("Cuántos puntos de interés debe ver el jugador para pasar a la alerta.")]
    [SerializeField] private int puntosParaActivarAlerta = 6;
    [Tooltip("Tiempo máximo en segundos en la fase del planeta antes de forzar la alerta (evita que se estanque).")]
    [SerializeField] private float tiempoMaximoExploracion = 90f;
    [Tooltip("Tiempo de lectura del último punto antes de que salte la alerta.")]
    [SerializeField] private float esperaTrasUltimoPunto = 4f;

    [Header("Configuración Fase Minijuego (Satélite)")]
    [Tooltip("Tiempo máximo en segundos para resolver la consola antes de autocompletarla.")]
    [SerializeField] private float tiempoMaximoMinijuego = 60f;

    [Header("Panel Sacarse las Gafas y Fundido a Negro")]
    [Tooltip("Arrastra aquí el CanvasGroup del panel negro con el texto de sacarse las gafas (hijo de la cámara VR).")]
    [SerializeField] private CanvasGroup panelSacarseGafas;
    [Tooltip("Opcional: Si también quieres oscurecer la esfera Shroud Renderer de IntroVideoController, arrástrala aquí.")]
    [SerializeField] private Renderer shroudRenderer;
    [Tooltip("Opcional: Arrastra el CanvasGroup del HUD de la IA para ocultarlo al aparecer el panel negro.")]
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [Tooltip("Duración en segundos del fundido a negro.")]
    [SerializeField] private float duracionFadeNegro = 2.0f;

    [Header("Reinicio por Operador y Modo Quiosco")]
    [Tooltip("Tecla que debe presionar el operador al final de la sesión (o en cualquier momento) para reiniciar todo.")]
    [SerializeField] private KeyCode teclaReinicioOperador = KeyCode.R;
    [Tooltip("Escribe el nombre exacto de tu escena de Menú. Si lo dejas vacío, recargará la escena actual.")]
    [SerializeField] private string nombreEscenaMenu = "Menu";
    [Tooltip("Segundos de espera tras la última frase de despedida antes de iniciar el fundido a negro.")]
    [SerializeField] private float esperaParaCerrarAlFinal = 3f;
    [Tooltip("Límite duro de toda la sesión (540s = 9 min). Si se alcanza, muestra el panel final y espera la tecla R.")]
    [SerializeField] private float tiempoLimiteGlobalSesion = 540f;

    [Header("Estado Actual (Solo Lectura)")]
    [SerializeField] private FaseJuego faseActual = FaseJuego.IntroYBienvenida;

    private int puntosVistos = 0;
    private float timerExploracion = 0f;
    private float timerMinijuego = 0f;
    private float timerGlobal = 0f;
    private bool esperandoResolucionMinijuego = false;
    private bool transicionAlertaEnCurso = false;
    private bool cerrandoSesion = false;
    private float volumenInicial = 1f;

    void Awake()
    {
        volumenInicial = AudioListener.volume > 0.01f ? AudioListener.volume : 1f;
        AudioListener.volume = volumenInicial;

        if (terminalStateManager == null)
        {
            terminalStateManager = FindFirstObjectByType<TerminalStateManager>();
        }
    }

    void Start()
    {
        if (panelSacarseGafas != null)
        {
            panelSacarseGafas.alpha = 0f;
            panelSacarseGafas.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (detectorZone != null)
            detectorZone.onPuntoInteresMostrado.AddListener(RegistrarPuntoExploracion);

        if (textAnim != null)
        {
            textAnim.onDialoguePaused.AddListener(AlPausarseDialogo);
            textAnim.onAllDialoguesFinished.AddListener(AlTerminarTodosLosDialogos);
        }
    }

    void OnDisable()
    {
        if (detectorZone != null)
            detectorZone.onPuntoInteresMostrado.RemoveListener(RegistrarPuntoExploracion);

        if (textAnim != null)
        {
            textAnim.onDialoguePaused.RemoveListener(AlPausarseDialogo);
            textAnim.onAllDialoguesFinished.RemoveListener(AlTerminarTodosLosDialogos);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaReinicioOperador))
        {
            ReiniciarTodo();
            return;
        }

        if (cerrandoSesion) return;

        // 1. Control de tiempo global de seguridad (9 minutos)
        timerGlobal += Time.deltaTime;
        if (tiempoLimiteGlobalSesion > 0f && timerGlobal >= tiempoLimiteGlobalSesion)
        {
            IniciarSecuenciaSalidaAlMenu(0f);
            return;
        }

        // 2. Temporizador de respaldo durante la exploración del planeta
        if (faseActual == FaseJuego.ExplorandoPlaneta && !transicionAlertaEnCurso)
        {
            timerExploracion += Time.deltaTime;
            if (timerExploracion >= tiempoMaximoExploracion)
            {
                AvanzarAFaseEmergencia();
            }
        }

        // 3. Temporizador de respaldo durante el minijuego del satélite
        if (faseActual == FaseJuego.EmergenciaSatelite && esperandoResolucionMinijuego && tiempoMaximoMinijuego > 0f)
        {
            timerMinijuego += Time.deltaTime;
            if (timerMinijuego >= tiempoMaximoMinijuego)
            {
                Debug.Log("[CICLO] Tiempo máximo del minijuego alcanzado. Autocompletando fase.");
                ForzarResolucionMinijuegoPorTiempo();
            }
        }
    }

    private void AlPausarseDialogo()
    {
        if (faseActual == FaseJuego.IntroYBienvenida)
        {
            faseActual = FaseJuego.ExplorandoPlaneta;
            timerExploracion = 0f;
            Debug.Log("[CICLO] Fase de Exploración iniciada.");
        }
        else if (faseActual == FaseJuego.EmergenciaSatelite)
        {
            timerMinijuego = 0f;
            esperandoResolucionMinijuego = true;
            Debug.Log("[CICLO] Esperando a que el jugador resuelva el minijuego del satélite.");
        }
    }

    public void RegistrarPuntoExploracion()
    {
        if (faseActual != FaseJuego.ExplorandoPlaneta || transicionAlertaEnCurso) return;

        puntosVistos++;
        Debug.Log($"[CICLO] Punto de interés visto ({puntosVistos}/{puntosParaActivarAlerta})");

        if (puntosVistos >= puntosParaActivarAlerta)
        {
            StartCoroutine(EsperarYActivarEmergencia());
        }
    }

    private IEnumerator EsperarYActivarEmergencia()
    {
        transicionAlertaEnCurso = true;
        yield return new WaitForSeconds(esperaTrasUltimoPunto);
        AvanzarAFaseEmergencia();
    }

    public void AvanzarAFaseEmergencia()
    {
        if (faseActual != FaseJuego.ExplorandoPlaneta) return;

        faseActual = FaseJuego.EmergenciaSatelite;
        esperandoResolucionMinijuego = false;
        Debug.Log("[CICLO] Iniciando Fase de Emergencia.");

        if (textAnim != null)
        {
            textAnim.ReanudarDialogo();
        }
    }

    private void ForzarResolucionMinijuegoPorTiempo()
    {
        if (terminalStateManager != null)
        {
            terminalStateManager.OnMinigameResolved();
        }

        NotificarMinijuegoCompletado();
    }

    // Conecta este método al evento OnCollision de tu CanvasCollisionDetector
    public void NotificarMinijuegoCompletado()
    {
        if (faseActual == FaseJuego.DespedidaFinal || faseActual == FaseJuego.Terminado) return;

        esperandoResolucionMinijuego = false;
        faseActual = FaseJuego.DespedidaFinal;
        Debug.Log("[CICLO] Minijuego superado. Reproduciendo despedida final.");

        if (textAnim != null)
        {
            textAnim.ReanudarDialogo();
        }
    }

    private void AlTerminarTodosLosDialogos()
    {
        if (faseActual == FaseJuego.Terminado || cerrandoSesion) return;
        faseActual = FaseJuego.Terminado;

        IniciarSecuenciaSalidaAlMenu(esperaParaCerrarAlFinal);
    }

    public void IniciarSecuenciaSalidaAlMenu(float esperaInicial)
    {
        if (cerrandoSesion) return;
        cerrandoSesion = true;
        StartCoroutine(SecuenciaFadeYEsperaOperador(esperaInicial));
    }

    private IEnumerator SecuenciaFadeYEsperaOperador(float delayInicial)
    {
        if (delayInicial > 0f)
        {
            yield return new WaitForSeconds(delayInicial);
        }

        if (panelSacarseGafas != null)
        {
            panelSacarseGafas.alpha = 0f;
            panelSacarseGafas.gameObject.SetActive(true);
        }

        Material fadeMat = null;
        int colorPropId = 0;
        Color baseColor = Color.black;

        if (shroudRenderer != null)
        {
            shroudRenderer.gameObject.SetActive(true);
            fadeMat = shroudRenderer.material;
            colorPropId = fadeMat.HasProperty("_BaseColor")
                ? Shader.PropertyToID("_BaseColor")
                : Shader.PropertyToID("_Color");
            baseColor = fadeMat.GetColor(colorPropId);
        }

        float startHudAlpha = (hudCanvasGroup != null) ? hudCanvasGroup.alpha : 1f;
        float startVolume = AudioListener.volume;
        float elapsed = 0f;

        while (elapsed < duracionFadeNegro)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duracionFadeNegro);

            if (panelSacarseGafas != null)
            {
                panelSacarseGafas.alpha = t;
            }

            if (fadeMat != null)
            {
                Color c = new Color(baseColor.r, baseColor.g, baseColor.b, t);
                fadeMat.SetColor(colorPropId, c);
            }

            if (hudCanvasGroup != null)
            {
                hudCanvasGroup.alpha = Mathf.Lerp(startHudAlpha, 0f, t);
            }

            AudioListener.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }

        if (panelSacarseGafas != null)
        {
            panelSacarseGafas.alpha = 1f;
        }

        AudioListener.volume = 0f;
        Debug.Log($"[CICLO] Fin de la sesión. Esperando a que el operador presione '{teclaReinicioOperador}' para reiniciar.");
    }

    public void ReiniciarTodo()
    {
        StopAllCoroutines();
        AudioListener.volume = volumenInicial;

        if (!string.IsNullOrEmpty(nombreEscenaMenu) && Application.CanStreamedLevelBeLoaded(nombreEscenaMenu))
        {
            SceneManager.LoadScene(nombreEscenaMenu);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}