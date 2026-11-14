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

    [Header("Cierre y Modo Quiosco (< 10 Minutos)")]
    [Tooltip("Segundos de espera tras la última frase de despedida antes de reiniciar la escena.")]
    [SerializeField] private float esperaParaReiniciarAlFinal = 5f;
    [Tooltip("Límite duro de toda la sesión (540s = 9 min). Si se alcanza, reinicia automáticamente.")]
    [SerializeField] private float tiempoLimiteGlobalSesion = 540f;
    [SerializeField] private KeyCode teclaReinicioOperador = KeyCode.R;

    [Header("Estado Actual (Solo Lectura)")]
    [SerializeField] private FaseJuego faseActual = FaseJuego.IntroYBienvenida;

    private int puntosVistos = 0;
    private float timerExploracion = 0f;
    private float timerGlobal = 0f;
    private bool transicionAlertaEnCurso = false;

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
        // 1. Control de tiempo global de seguridad y tecla de operador
        timerGlobal += Time.deltaTime;
        if ((tiempoLimiteGlobalSesion > 0f && timerGlobal >= tiempoLimiteGlobalSesion) || Input.GetKeyDown(teclaReinicioOperador))
        {
            ReiniciarEscena();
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

    // Se llama automáticamente cuando TextAnim llega a un tag [PAUSE]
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

    // Se llama automáticamente desde DetectorZone cada vez que entra un CylinderItem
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

    // Conecta este método al evento OnCollision de tu CanvasCollisionDetector (junto con OnMinigameResolved)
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
        if (faseActual == FaseJuego.Terminado) return;
        faseActual = FaseJuego.Terminado;

        StartCoroutine(SecuenciaReinicioFinal());
    }

    private IEnumerator SecuenciaReinicioFinal()
    {
        yield return new WaitForSeconds(esperaParaReiniciarAlFinal);
        ReiniciarEscena();
    }

    public void ReiniciarEscena()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}