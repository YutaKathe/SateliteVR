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
        estaArrastrando = true;
        ultimaPosicionMouse = Input.mousePosition;
    }

    void OnMouseUp()
    {
        estaArrastrando = false;
    }

    void Update()
    {
        if (estaArrastrando)
        {
          Vector3 diferencia = Input.mousePosition - ultimaPosicionMouse;

            float direccion = invertirDireccion ? -1f : 1f;

            float rotacionX = diferencia.y * velocidadRotacion * Time.deltaTime * direccion;
            float rotacionY = -diferencia.x * velocidadRotacion * Time.deltaTime * direccion;

            transform.Rotate(Vector3.up, rotacionY, Space.World);
            transform.Rotate(Vector3.right, rotacionX, Space.World);

            ultimaPosicionMouse = Input.mousePosition;
        }
    }
}