using UnityEngine;

public class PinTestClick : MonoBehaviour
{
    // Se activa al hacer clic con el ratón sobre el Collider 3D
    private void OnMouseDown()
    {
        Debug.Log("Hola Mundo - Clic detectado con OnMouseDown en: " + gameObject.name);
    }
}