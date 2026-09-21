using UnityEngine;
using System.Threading.Tasks;
using System.Threading; // Necesario para el token de cancelación

public class SecuenciaMovimientoVR : MonoBehaviour
{
    [System.Serializable]
    public struct PasoRuta
    {
        public string nombrePaso;
        public Transform destino;
        public AudioClip sonidoTexto;
    }

    [Header("Configuración de Ruta")]
    public PasoRuta[] puntosDeRuta;
    public float velocidad = 3f;

    private AudioSource miReproductor;
    private int indiceActual = 0;
    private bool estaMoviendose = false;
    private bool esperandoInteraccion = false;

    // El "freno de mano" para evitar que el código corra si el objeto muere
    private CancellationTokenSource cts;

    void Awake()
    {
        miReproductor = gameObject.AddComponent<AudioSource>();
        miReproductor.playOnAwake = false;
        miReproductor.spatialBlend = 0f;

        // Inicializamos el token de cancelación
        cts = new CancellationTokenSource();
    }

    async void Start()
    {
        if (puntosDeRuta == null || puntosDeRuta.Length == 0)
        {
            Debug.LogError("⚠️ ¡No has añadido ningún paso en la lista 'Puntos De Ruta' del Inspector!");
            return;
        }
        await AvanzarSiguientePaso(cts.Token);
    }

    // Se ejecuta automáticamente si el objeto es destruido o si detienes el juego
    void OnDestroy()
    {
        if (cts != null)
        {
            cts.Cancel(); // Cancela todas las operaciones asíncronas activas
            cts.Dispose();
        }
    }

    public async void AvanzarPorBotonFisicoVR()
    {
        if (estaMoviendose || !esperandoInteraccion) return;

        esperandoInteraccion = false;
        indiceActual++;

        if (indiceActual < puntosDeRuta.Length)
        {
            await AvanzarSiguientePaso(cts.Token);
        }
        else
        {
            Debug.Log("🏁 ¡Fin del trayecto!");
        }
    }

    async Task AvanzarSiguientePaso(CancellationToken token)
    {
        estaMoviendose = true;
        PasoRuta pasoActual = puntosDeRuta[indiceActual];

        if (pasoActual.destino == null)
        {
            Debug.LogError($"⚠️ El paso {indiceActual} ({pasoActual.nombrePaso}) NO TIENE UN DESTINO asignado.");
            estaMoviendose = false;
            esperandoInteraccion = true;
            return;
        }

        // 1. Sonido
        if (pasoActual.sonidoTexto != null)
        {
            miReproductor.clip = pasoActual.sonidoTexto;
            miReproductor.Play();
        }

        // 2. Movimiento protegido con el Token de cancelación
        try
        {
            while (Vector3.Distance(transform.position, pasoActual.destino.position) > 0.05f)
            {
                // Si el juego se detuvo o el objeto murió, esto detiene el bucle inmediatamente
                token.ThrowIfCancellationRequested();

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    pasoActual.destino.position,
                    velocidad * Time.deltaTime
                );

                await Task.Yield();
            }

            // Forzar posición exacta al llegar de forma segura
            if (!token.IsCancellationRequested)
            {
                transform.position = pasoActual.destino.position;
            }
        }
        catch (System.OperationCanceledException)
        {
            // El movimiento se canceló de forma segura porque el objeto fue destruido o saliste de Play
            return;
        }

        // 3. Destino alcanzado
        estaMoviendose = false;
        esperandoInteraccion = true;
    }
}
