using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewVoidEvent", menuName = "Events/Void Event Channel")]
public class VoidEventSO : ScriptableObject
{
    private event Action OnEventRaised;

    public void Raise()
    {
        OnEventRaised?.Invoke();
    }

    public void RegisterListener(Action listener)
    {
        OnEventRaised += listener;
    }

    public void UnregisterListener(Action listener)
    {
        OnEventRaised -= listener;
    }
}