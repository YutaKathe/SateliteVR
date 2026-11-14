using UnityEngine;
using UnityEngine.Events;

public class DetectorZone : MonoBehaviour
{
    [Header("Filtro de Detección")]
    [SerializeField] private string tagObjetivo = "Interes";

    [Header("Referencia a la Pantalla")]
    [SerializeField] private ScreenDisplay pantalla;

    [Header("Evento para Ciclo de Juego")]
    public UnityEvent onPuntoInteresMostrado;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(tagObjetivo)) return;

        CylinderItem cilindro = other.GetComponentInParent<CylinderItem>();

        if (cilindro == null)
        {
            Debug.LogWarning($"El objeto '{other.name}' tiene el tag '{tagObjetivo}' pero le falta el script CylinderItem.");
            return;
        }

        if (cilindro.Data == null)
        {
            Debug.LogError($"El cilindro '{other.name}' no tiene asignado su ScriptableObject.");
            return;
        }

        if (pantalla == null)
        {
            Debug.LogError("No se asignó la referencia de 'Pantalla' en el DetectorZone.");
            return;
        }

        Debug.Log($"Mostrando información de: {cilindro.Data.nombre}");
        pantalla.MostrarInfo(cilindro.Data);
        onPuntoInteresMostrado?.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(tagObjetivo)) return;
        if (pantalla != null) pantalla.LimpiarPantalla();
    }
}