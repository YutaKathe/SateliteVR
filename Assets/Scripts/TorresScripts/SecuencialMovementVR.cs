using UnityEngine;
using System.Threading.Tasks;
using System.Threading; 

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

    private CancellationTokenSource cts;

    void Awake()
    {
        miReproductor = gameObject.AddComponent<AudioSource>();
        miReproductor.playOnAwake = false;
        miReproductor.spatialBlend = 0f;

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

    void OnDestroy()
    {
        if (cts != null)
        {
            cts.Cancel(); 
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

        if (pasoActual.sonidoTexto != null)
        {
            miReproductor.clip = pasoActual.sonidoTexto;
            miReproductor.Play();
        }

        try
        {
            while (Vector3.Distance(transform.position, pasoActual.destino.position) > 0.05f)
            {
          
                token.ThrowIfCancellationRequested();

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    pasoActual.destino.position,
                    velocidad * Time.deltaTime
                );

                await Task.Yield();
            }

      
            if (!token.IsCancellationRequested)
            {
                transform.position = pasoActual.destino.position;
            }
        }
        catch (System.OperationCanceledException)
        {
 
            return;
        }


        estaMoviendose = false;
        esperandoInteraccion = true;
    }
}
