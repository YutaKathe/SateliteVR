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

    [Header("Configuración Fase Exploración (Planeta)")]
    [Tooltip("Cuántos puntos de interés debe ver el jugador para pasar a la alerta.")]
    [SerializeField] private int puntosParaActivarAlerta = 6;
    [Tooltip("Tiempo máximo en segundos en la fase del planeta antes de forzar la alerta (evita que se estanque).")]
    [SerializeField] private float tiempoMaximoExploracion = 90f;
    [Tooltip("Tiempo de lectura del último punto antes de que salte la alerta.")]
    [SerializeField] private float esperaTrasUltimoPunto = 4f;

    [Header("Panel Sacarse las Gafas y Fundido a Negro")]
    [Tooltip("Arrastra aquí el CanvasGroup del panel negro con el texto de sacarse las gafas (hijo de la cámara VR).")]
    [SerializeField] private CanvasGroup panelSacarseGafas;
    [Tooltip("Opcional: Si también quieres oscurecer la esfera Shroud Renderer de IntroVideoController, arrástrala aquí.")]
    [SerializeField] private Renderer shroudRenderer;
    [Tooltip("Opcional: Arrastra el CanvasGroup del HUD de la IA para ocultarlo al aparecer el panel negro.")]
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [Tooltip("Duración en segundos del fundido a negro.")]
    [SerializeField] private float duracionFadeNegro = 2.0f;
    [Tooltip("Segundos que el mensaje permanece en pantalla para que el jugador se quite el visor antes de ir al menú.")]
    [SerializeField] private float tiempoMostrandoMensaje = 6.0f;

    [Header("Retorno al Menú y Modo Quiosco")]
    [Tooltip("Escribe el nombre exacto de tu escena de Menú. Si lo dejas vacío, recargará la escena actual.")]
    [SerializeField] private string nombreEscenaMenu = "Menu";
    [Tooltip("Segundos de espera tras la última frase de despedida antes de iniciar el fundido a negro.")]
    [SerializeField] private float esperaParaCerrarAlFinal = 3f;
    [Tooltip("Límite duro de toda la sesión (540s = 9 min). Si se alcanza, muestra el panel y manda al menú.")]
    [SerializeField] private float tiempoLimiteGlobalSesion = 540f;
    [SerializeField] private KeyCode teclaReinicioOperador = KeyCode.R;

    [Header("Estado Actual (Solo Lectura)")]
    [SerializeField] private FaseJuego faseActual = FaseJuego.IntroYBienvenida;

    private int puntosVistos = 0;
    private float timerExploracion = 0f;
    private float timerGlobal = 0f;
    private bool transicionAlertaEnCurso = false;
    private bool cerrandoSesion = false;

    void Start()
    {
        // Asegura que el panel negro de sacarse las gafas inicie completamente invisible y apagado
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
        if (cerrandoSesion) return;

        // 1. Control de tiempo global de seguridad y tecla de operador
        timerGlobal += Time.deltaTime;
        if ((tiempoLimiteGlobalSesion > 0f && timerGlobal >= tiempoLimiteGlobalSesion) || Input.GetKeyDown(teclaReinicioOperador))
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
        Debug.Log("[CICLO] Iniciando Fase de Emergencia.");

        if (textAnim != null)
        {
            textAnim.ReanudarDialogo();
        }
    }

    // Conecta este método al evento OnCollision de tu CanvasCollisionDetector
    public void NotificarMinijuegoCompletado()
    {
        if (faseActual == FaseJuego.DespedidaFinal || faseActual == FaseJuego.Terminado) return;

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
        StartCoroutine(SecuenciaFadeYMenu(esperaInicial));
    }

    private IEnumerator SecuenciaFadeYMenu(float delayInicial)
    {
        if (delayInicial > 0f)
        {
            yield return new WaitForSeconds(delayInicial);
        }

        // Activar el panel de sacarse las gafas con opacidad 0 para empezar el fundido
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

        // 1. Hacer el fundido a negro, mostrar el aviso de las gafas y bajar el volumen general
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

        // 2. Mantener el mensaje en pantalla para que el usuario se saque las gafas tranquilo
        yield return new WaitForSeconds(tiempoMostrandoMensaje);

        // 3. Restaurar el volumen maestro y cargar la escena del Menú
        AudioListener.volume = startVolume;
        CargarEscenaMenu();
    }

    public void CargarEscenaMenu()
    {
        if (!string.IsNullOrEmpty(nombreEscenaMenu) && Application.CanStreamedLevelBeLoaded(nombreEscenaMenu))
        {
            SceneManager.LoadScene(nombreEscenaMenu);
        }
        else
        {
            Debug.LogWarning($"[CICLO] No se encontró la escena '{nombreEscenaMenu}' en Build Settings. Recargando escena actual.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}