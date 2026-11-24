using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IAFollower : MonoBehaviour
{
    public enum EjeFrontalPantalla
    {
        MenosZ,
        MasZ,
        MasX,
        MenosX,
        MasY,
        MenosY
    }

    [System.Serializable]
    public class PantallaIA
    {
        [Tooltip("Nombre opcional para identificar esta pantalla (también puedes llamarla por este nombre en [SCREEN:Nombre]).")]
        public string nombrePantalla = "Pantalla";
        [Tooltip("Arrastra aquí el MeshRenderer de la pantalla donde aparecerá la IA.")]
        public MeshRenderer meshRenderer;
        [Tooltip("Opcional: Si lo asignas, la IA usará exactamente la posición y rotación de este Transform.")]
        public Transform puntoAnclajeOpcional;

        [Header("Orientación y Dirección en esta Pantalla")]
        [Tooltip("Eje local hacia donde mira el frente de este MeshRenderer en particular.")]
        public EjeFrontalPantalla ejeFrontal = EjeFrontalPantalla.MenosZ;
        [Tooltip("Rotación adicional en grados (X = inclinación, Y = giro horizontal, Z = giro lateral).")]
        public Vector3 rotacionExtra = Vector3.zero;
        [Tooltip("Desplazamiento fino en metros sobre la superficie de esta pantalla.")]
        public Vector3 offsetExtra = Vector3.zero;
        [Tooltip("Multiplicador de escala del Canvas de la IA en esta pantalla (1 = tamaño original).")]
        public float multiplicadorEscala = 1f;

        [Header("Materiales Opcionales")]
        [Tooltip("Material del MeshRenderer cuando la IA está en esta pantalla.")]
        public Material materialEncendido;
        [Tooltip("Material del MeshRenderer cuando la IA salta a otra pantalla.")]
        public Material materialApagado;
    }

    [Header("Lista de Pantallas (MeshRenderer)")]
    [Tooltip("Índice 0 = [SCREEN:0], Índice 1 = [SCREEN:1], etc.")]
    [SerializeField] private List<PantallaIA> pantallas = new List<PantallaIA>();
    [SerializeField] private int pantallaInicial = 0;

    [Header("Previsualización sin Play Mode (Calibrar Rotación)")]
    [Tooltip("Actívalo en el Editor para ver dónde y hacia dónde mira la IA en la pantalla elegida abajo.")]
    [SerializeField] private bool previsualizarEnEditor = false;
    [SerializeField] private int indicePrevisualizacion = 0;

    [Header("Ajustes Generales de Proyección")]
    [Tooltip("Mueve y alinea este objeto (Canvas de la IA) sobre el MeshRenderer activo.")]
    [SerializeField] private bool moverCanvasAPantalla = true;
    [Tooltip("Separación en metros frente al MeshRenderer para evitar parpadeo (Z-Fighting).")]
    [SerializeField] private float separacionFrontal = 0.015f;
    [Tooltip("Si está activo, enciende solo el MeshRenderer actual y oculta los demás.")]
    [SerializeField] private bool activarSoloMeshActual = false;

    [Header("Efecto Visual al Saltar de Pantalla")]
    [Tooltip("Activa la animación de compresión/despliegue tipo monitor CRT y parpadeo holográfico.")]
    [SerializeField] private bool usarEfectoVisualSalto = true;
    [Tooltip("Duración en segundos de la desaparición en la pantalla anterior.")]
    [SerializeField] private float duracionSalida = 0.12f;
    [Tooltip("Duración en segundos de la aparición en la nueva pantalla.")]
    [SerializeField] private float duracionEntrada = 0.22f;
    [Tooltip("Cantidad de parpadeos de opacidad al materializarse en la pantalla.")]
    [Range(0, 6)]
    [SerializeField] private int parpadeosHolograma = 3;
    [Tooltip("Opcional: Sistema de partículas que se reproducirá en la pantalla al saltar.")]
    [SerializeField] private ParticleSystem particulasSalto;

    [Header("Sonido al Saltar de Pantalla")]
    [SerializeField] private AudioSource jumpAudioSource;
    [Tooltip("Sonido principal al aparecer/saltar a una pantalla.")]
    [SerializeField] private AudioClip jumpScreenSound;
    [Tooltip("Opcional: Sonido breve al desaparecer de la pantalla anterior.")]
    [SerializeField] private AudioClip jumpOutSound;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float minPitch = 0.94f;
    [Range(0.8f, 1.2f)]
    [SerializeField] private float maxPitch = 1.06f;

    [Header("Visibilidad Inicial")]
    [Tooltip("Si está activo, la IA permanece oculta durante el video introductorio hasta que inicie el diálogo.")]
    [SerializeField] private bool ocultarHastaIniciar = true;

    private Vector3 escalaBase;
    private bool escalaBaseCapturada = false;
    private Vector3 multiplicadorAnimacion = Vector3.one;
    private CanvasGroup canvasGroup;
    private Canvas iaCanvas;
    private Coroutine transicionRoutine;
    private int indiceActual = -1;
    private bool iniciada = false;

    private void Awake()
    {
        CapturarEscalaBaseSiFalta();
        AsegurarCanvasWorldSpace();

        canvasGroup = GetComponentInChildren<CanvasGroup>(true);
        if (canvasGroup == null)
        {
            GameObject targetObj = iaCanvas != null ? iaCanvas.gameObject : gameObject;
            canvasGroup = targetObj.AddComponent<CanvasGroup>();
        }

        if (jumpAudioSource == null)
        {
            jumpAudioSource = GetComponent<AudioSource>();
            if (jumpAudioSource == null)
            {
                jumpAudioSource = gameObject.AddComponent<AudioSource>();
                jumpAudioSource.playOnAwake = false;
                jumpAudioSource.spatialBlend = 1f;
            }
        }
    }

    private void Start()
    {
        ApagarTodasLasPantallas();

        if (ocultarHastaIniciar)
        {
            SetVisibilidadIA(false);
        }
        else
        {
            StartFollowing();
        }
    }

    private void LateUpdate()
    {
        if (iniciada && moverCanvasAPantalla && indiceActual >= 0 && indiceActual < pantallas.Count)
        {
            ActualizarTransformEnPantalla(pantallas[indiceActual]);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying || !previsualizarEnEditor) return;

        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null || Application.isPlaying || !previsualizarEnEditor) return;
            if (pantallas == null || pantallas.Count == 0) return;

            CapturarEscalaBaseSiFalta();
            AsegurarCanvasWorldSpace();
            SetVisibilidadIA(true);
            multiplicadorAnimacion = Vector3.one;

            int idx = Mathf.Clamp(indicePrevisualizacion, 0, pantallas.Count - 1);
            ActualizarTransformEnPantalla(pantallas[idx]);
        };
    }
#endif

    private void CapturarEscalaBaseSiFalta()
    {
        if (!escalaBaseCapturada)
        {
            escalaBase = transform.lossyScale;
            if (escalaBase.sqrMagnitude < 0.000001f)
                escalaBase = Vector3.one * 0.002f;
            escalaBaseCapturada = true;
        }
    }

    private void AsegurarCanvasWorldSpace()
    {
        if (iaCanvas == null)
            iaCanvas = GetComponentInChildren<Canvas>(true);

        if (iaCanvas != null && moverCanvasAPantalla && iaCanvas.renderMode != RenderMode.WorldSpace)
        {
            iaCanvas.renderMode = RenderMode.WorldSpace;
        }
    }

    public void StartFollowing()
    {
        if (iniciada) return;
        iniciada = true;

        SetVisibilidadIA(true);

        if (pantallas != null && pantallas.Count > 0)
        {
            int idx = Mathf.Clamp(pantallaInicial, 0, pantallas.Count - 1);
            SaltarAPantalla(idx, reproducirSonido: false);
        }
    }

    public void SaltarAPantallaPorNombre(string nombre, bool reproducirSonido = true)
    {
        if (pantallas == null || string.IsNullOrWhiteSpace(nombre)) return;

        for (int i = 0; i < pantallas.Count; i++)
        {
            if (pantallas[i] != null &&
                string.Equals(pantallas[i].nombrePantalla.Trim(), nombre.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                SaltarAPantalla(i, reproducirSonido);
                return;
            }
        }

        Debug.LogWarning($"[IAFollower] No se encontró ninguna pantalla llamada '{nombre}' en la lista Pantallas.");
    }

    public void SaltarAPantalla(int index, bool reproducirSonido = true)
    {
        if (pantallas == null || index < 0 || index >= pantallas.Count)
        {
            Debug.LogWarning($"[IAFollower] Índice de pantalla inválido: {index}. Revisa la lista en el Inspector.");
            return;
        }

        PantallaIA destino = pantallas[index];
        if (destino == null || destino.meshRenderer == null)
        {
            Debug.LogWarning($"[IAFollower] La pantalla {index} ('{destino?.nombrePantalla}') no tiene asignado un MeshRenderer.");
            return;
        }

        bool yaEstabaEnOtraPantalla = iniciada && indiceActual >= 0 && indiceActual != index;
        iniciada = true;

        if (transicionRoutine != null)
        {
            StopCoroutine(transicionRoutine);
        }

        if (usarEfectoVisualSalto && gameObject.activeInHierarchy)
        {
            transicionRoutine = StartCoroutine(SecuenciaSaltoPantalla(index, yaEstabaEnOtraPantalla, reproducirSonido));
        }
        else
        {
            AplicarCambioDePantalla(index);
            multiplicadorAnimacion = Vector3.one;
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            if (reproducirSonido && yaEstabaEnOtraPantalla)
            {
                ReproducirSonido(jumpScreenSound);
            }
        }
    }

    private IEnumerator SecuenciaSaltoPantalla(int indexDestino, bool hacerAnimacionSalida, bool reproducirSonido)
    {
        if (hacerAnimacionSalida)
        {
            if (reproducirSonido && jumpOutSound != null)
            {
                ReproducirSonido(jumpOutSound);
            }

            float elapsedOut = 0f;
            float durOut = Mathf.Max(0.01f, duracionSalida);

            while (elapsedOut < durOut)
            {
                elapsedOut += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedOut / durOut);

                float scaleX = Mathf.Lerp(1f, 1.35f, t);
                float scaleY = Mathf.Lerp(1f, 0.02f, t);
                multiplicadorAnimacion = new Vector3(scaleX, scaleY, 1f);

                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
                }

                yield return null;
            }
        }

        AplicarCambioDePantalla(indexDestino);

        if (particulasSalto != null)
        {
            particulasSalto.transform.position = transform.position;
            particulasSalto.transform.rotation = transform.rotation;
            particulasSalto.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particulasSalto.Play();
        }

        if (reproducirSonido)
        {
            ReproducirSonido(jumpScreenSound);
        }

        float elapsedIn = 0f;
        float durIn = Mathf.Max(0.01f, duracionEntrada);

        while (elapsedIn < durIn)
        {
            elapsedIn += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedIn / durIn);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            float scaleX = Mathf.Lerp(1.3f, 1f, easeOut);
            float scaleY = Mathf.Lerp(0.02f, 1f, easeOut);
            multiplicadorAnimacion = new Vector3(scaleX, scaleY, 1f);

            if (canvasGroup != null)
            {
                if (parpadeosHolograma > 0 && t < 0.85f)
                {
                    float onda = Mathf.Sin(t * parpadeosHolograma * Mathf.PI * 2f);
                    canvasGroup.alpha = onda >= 0f ? 1f : 0.25f;
                }
                else
                {
                    canvasGroup.alpha = 1f;
                }
            }

            yield return null;
        }

        multiplicadorAnimacion = Vector3.one;
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        transicionRoutine = null;
    }

    private void AplicarCambioDePantalla(int index)
    {
        PantallaIA destino = pantallas[index];
        AsegurarCanvasWorldSpace();
        SetVisibilidadIA(true);

        for (int i = 0; i < pantallas.Count; i++)
        {
            PantallaIA p = pantallas[i];
            if (p == null || p.meshRenderer == null) continue;

            bool esDestino = (i == index);

            if (activarSoloMeshActual)
            {
                p.meshRenderer.enabled = esDestino;
            }

            if (esDestino && p.materialEncendido != null)
            {
                p.meshRenderer.material = p.materialEncendido;
            }
            else if (!esDestino && p.materialApagado != null)
            {
                p.meshRenderer.material = p.materialApagado;
            }
        }

        indiceActual = index;

        if (moverCanvasAPantalla)
        {
            ActualizarTransformEnPantalla(destino);
        }
    }

    private void ActualizarTransformEnPantalla(PantallaIA destino)
    {
        if (destino == null || destino.meshRenderer == null) return;

        Transform targetTransform = destino.puntoAnclajeOpcional != null
            ? destino.puntoAnclajeOpcional
            : destino.meshRenderer.transform;

        if (transform.parent != targetTransform)
        {
            transform.SetParent(targetTransform, true);
        }

        Vector3 normalFrontal = ObtenerNormalFrontal(targetTransform, destino.ejeFrontal);
        Quaternion rotacionBase = ObtenerRotacionAlineada(targetTransform, destino.ejeFrontal);

        Vector3 centroBase = destino.puntoAnclajeOpcional != null
            ? destino.puntoAnclajeOpcional.position
            : destino.meshRenderer.bounds.center;

        transform.position = centroBase
                           + (normalFrontal * separacionFrontal)
                           + targetTransform.TransformDirection(destino.offsetExtra);

        transform.rotation = rotacionBase * Quaternion.Euler(destino.rotacionExtra);

        float mult = destino.multiplicadorEscala > 0f ? destino.multiplicadorEscala : 1f;
        Vector3 parentLossy = targetTransform.lossyScale;
        transform.localScale = new Vector3(
            (escalaBase.x * mult * multiplicadorAnimacion.x) / Mathf.Max(0.0001f, parentLossy.x),
            (escalaBase.y * mult * multiplicadorAnimacion.y) / Mathf.Max(0.0001f, parentLossy.y),
            (escalaBase.z * mult * multiplicadorAnimacion.z) / Mathf.Max(0.0001f, parentLossy.z)
        );
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (jumpAudioSource == null || clip == null) return;
        jumpAudioSource.pitch = Random.Range(minPitch, maxPitch);
        jumpAudioSource.PlayOneShot(clip);
    }

    private Vector3 ObtenerNormalFrontal(Transform t, EjeFrontalPantalla eje)
    {
        switch (eje)
        {
            case EjeFrontalPantalla.MasZ: return t.forward;
            case EjeFrontalPantalla.MasX: return t.right;
            case EjeFrontalPantalla.MenosX: return -t.right;
            case EjeFrontalPantalla.MasY: return t.up;
            case EjeFrontalPantalla.MenosY: return -t.up;
            case EjeFrontalPantalla.MenosZ:
            default: return -t.forward;
        }
    }

    private Quaternion ObtenerRotacionAlineada(Transform t, EjeFrontalPantalla eje)
    {
        switch (eje)
        {
            case EjeFrontalPantalla.MasZ:
                return Quaternion.LookRotation(-t.forward, t.up);
            case EjeFrontalPantalla.MasX:
                return Quaternion.LookRotation(-t.right, t.up);
            case EjeFrontalPantalla.MenosX:
                return Quaternion.LookRotation(t.right, t.up);
            case EjeFrontalPantalla.MasY:
                return Quaternion.LookRotation(-t.up, t.forward);
            case EjeFrontalPantalla.MenosY:
                return Quaternion.LookRotation(t.up, t.forward);
            case EjeFrontalPantalla.MenosZ:
            default:
                return Quaternion.LookRotation(t.forward, t.up);
        }
    }

    private void ApagarTodasLasPantallas()
    {
        if (pantallas == null) return;

        foreach (PantallaIA p in pantallas)
        {
            if (p == null || p.meshRenderer == null) continue;

            if (activarSoloMeshActual)
                p.meshRenderer.enabled = false;

            if (p.materialApagado != null)
                p.meshRenderer.material = p.materialApagado;
        }
    }

    private void SetVisibilidadIA(bool visible)
    {
        if (iaCanvas == null)
            iaCanvas = GetComponentInChildren<Canvas>(true);

        if (iaCanvas != null) iaCanvas.enabled = visible;

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = visible;
        }
    }
}
