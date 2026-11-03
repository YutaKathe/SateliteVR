using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class VrButton : MonoBehaviour
{
    public float deadTime = 0.2f; // Reducido para evitar retrasos al soltar
    public bool deadTimeActive = false;
    public UnityEvent onPressed, onReleased;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Button") && !deadTimeActive)
        {
            onPressed?.Invoke();
            Debug.Log("se toco");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Button"))
        {
            onReleased?.Invoke();
            Debug.Log("se solto");
            StartCoroutine(WaitForDeadTime());
        }
    }

    IEnumerator WaitForDeadTime()
    {
        deadTimeActive = true;
        yield return new WaitForSeconds(deadTime);
        deadTimeActive = false;
    }
}