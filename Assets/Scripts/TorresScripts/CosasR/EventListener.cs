using UnityEngine;
using UnityEngine.Events;

public class EventListener : MonoBehaviour
{
    [Header("Canal a escuchar")]
    [SerializeField] private VoidEventSO eventChannel;

    [Header("Respuesta")]
    public UnityEvent onEventTriggered;

    private void OnEnable()
    {
        if (eventChannel != null)
            eventChannel.RegisterListener(Response);
    }

    private void OnDisable()
    {
        if (eventChannel != null)
            eventChannel.UnregisterListener(Response);
    }

    private void Response()
    {
        onEventTriggered?.Invoke();
    }
}