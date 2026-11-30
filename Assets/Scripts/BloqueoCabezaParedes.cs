using UnityEngine;
using Unity.XR.CoreUtils;

/// <summary>
/// Impide que el jugador atraviese paredes caminando físicamente con el visor.
/// Cada frame revisa el recorrido de la cabeza (cámara). Si choca con una pared,
/// desplaza el XR Origin en sentido contrario para que la cabeza quede pegada a la pared
/// en vez de cruzarla. Opcionalmente oscurece la vista mientras se empuja contra la pared.
///
/// Uso: agregar a cualquier objeto de la escena (por ejemplo al XR Origin),
/// asignar el XR Origin y poner las paredes en la capa indicada en "Capa Paredes".
/// Las paredes necesitan un collider (BoxCollider recomendado), NO marcado como Is Trigger.
/// </summary>
[DefaultExecutionOrder(1000)]
public class BloqueoCabezaParedes : MonoBehaviour
{
    [SerializeField] XROrigin xrOrigin;

    [Tooltip("Capa(s) de las paredes que no se pueden atravesar.")]
    [SerializeField] LayerMask capaParedes;

    [Tooltip("Radio aproximado de la cabeza, en metros.")]
    [SerializeField] float radioCabeza = 0.15f;

    [Tooltip("Separación mínima que se deja entre la cabeza y la pared.")]
    [SerializeField] float margen = 0.01f;

    [Tooltip("Saltos mayores a esta distancia (teleport) no se revisan.")]
    [SerializeField] float distanciaTeleport = 1.0f;

    [Header("Fundido opcional")]
    [Tooltip("CanvasGroup negro pegado a la cámara (Screen Space - Camera). Puede quedar vacío.")]
    [SerializeField] CanvasGroup fundidoNegro;
    [SerializeField] float velocidadFundido = 4f;

    Transform camara;
    Vector3 ultimaPosicionValida;
    bool empujandoPared;

    void Start()
    {
        if (xrOrigin == null) xrOrigin = FindFirstObjectByType<XROrigin>();
        camara = xrOrigin.Camera.transform;
        ultimaPosicionValida = camara.position;
    }

    void LateUpdate()
    {
        Vector3 actual = camara.position;
        Vector3 delta = actual - ultimaPosicionValida;
        float distancia = delta.magnitude;
        empujandoPared = false;

        if (distancia > distanciaTeleport)
        {
            // Fue un teleport u otro salto grande: se acepta tal cual.
            ultimaPosicionValida = actual;
            ActualizarFundido();
            return;
        }

        if (distancia > 0.0001f &&
            Physics.SphereCast(ultimaPosicionValida, radioCabeza, delta / distancia, out RaycastHit hit,
                               distancia + margen, capaParedes, QueryTriggerInteraction.Ignore))
        {
            // Punto hasta donde la cabeza sí puede llegar.
            Vector3 permitida = ultimaPosicionValida + (delta / distancia) * Mathf.Max(0f, hit.distance - margen);
            Vector3 correccion = permitida - actual;
            correccion.y = 0f; // Solo se corrige en horizontal.

            xrOrigin.transform.position += correccion;
            Physics.SyncTransforms(); // Para que el CharacterController del XR Origin tome la nueva posición.

            actual = camara.position;
            empujandoPared = true;
        }

        ultimaPosicionValida = actual;
        ActualizarFundido();
    }

    void ActualizarFundido()
    {
        if (fundidoNegro == null) return;
        float objetivo = empujandoPared ? 1f : 0f;
        fundidoNegro.alpha = Mathf.MoveTowards(fundidoNegro.alpha, objetivo, velocidadFundido * Time.deltaTime);
    }
}
