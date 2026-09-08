using UnityEngine;

public class RotarPlaneta : MonoBehaviour
{
    [Header("Configuración de Rotación")]
    public float velocidadRotacion = 15f;
    public bool invertirDireccion = false;

    private Vector3 ultimaPosicionMouse;
    private bool estaArrastrando = false;

    void OnMouseDown()
    {
        // Se activa al hacer clic o presionar el gatillo sobre la esfera
        estaArrastrando = true;
        ultimaPosicionMouse = Input.mousePosition;
    }

    void OnMouseUp()
    {
        // Se desactiva al soltar el clic o el gatillo
        estaArrastrando = false;
    }

    void Update()
    {
        if (estaArrastrando)
        {
            // Calcular cuánto se movió el puntero/mando en X e Y
            Vector3 diferencia = Input.mousePosition - ultimaPosicionMouse;

            // Determinar la dirección del giro
            float direccion = invertirDireccion ? -1f : 1f;

            // Rotar el planeta en el eje Y (giro horizontal) y en el eje X (giro vertical)
            float rotacionX = diferencia.y * velocidadRotacion * Time.deltaTime * direccion;
            float rotacionY = -diferencia.x * velocidadRotacion * Time.deltaTime * direccion;

            // Aplicar la rotación al objeto en espacio global
            transform.Rotate(Vector3.up, rotacionY, Space.World);
            transform.Rotate(Vector3.right, rotacionX, Space.World);

            // Guardar la posición actual para la siguiente trama (frame)
            ultimaPosicionMouse = Input.mousePosition;
        }
    }
}