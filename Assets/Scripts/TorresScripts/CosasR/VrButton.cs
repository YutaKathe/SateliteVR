using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class VrButton : MonoBehaviour
{
    [Header("Estado del Botón")]
    [Tooltip("Si está desactivado, el botón ignora las manos del jugador.")]
    public bool botonHabilitado = true;

    [Header("Configuración de Tiempo")]
    public float deadTime = 0.2f; // Reducido para evitar retrasos al soltar
    public bool deadTimeActive = false;

    public UnityEvent onPressed, onReleased;

    private void OnTriggerEnter(Collider other)
    {
        if (!botonHabilitado) return;

        if (other.CompareTag("Button") && !deadTimeActive)
        {
            onPressed?.Invoke();
            Debug.Log("se toco");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!botonHabilitado) return;

        if (other.CompareTag("Button"))
        {
            onReleased?.Invoke();
            Debug.Log("se solto");
            StartCoroutine(WaitForDeadTime());
        }
    }

    public void SetHabilitado(bool estado)
    {
        botonHabilitado = estado;

        // Si se desactiva mientras el jugador lo tenía presionado, fuerza la liberación
        if (!estado)
        {
            onReleased?.Invoke();
            deadTimeActive = false;
        }
    }

    IEnumerator WaitForDeadTime()
    {
        deadTimeActive = true;
        yield return new WaitForSeconds(deadTime);
        deadTimeActive = false;
    }
}