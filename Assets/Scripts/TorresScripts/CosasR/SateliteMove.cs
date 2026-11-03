using UnityEngine;

public class SateliteMove : MonoBehaviour
{
    [Header("Configuración de Velocidad")]
    [Tooltip("Velocidad de desplazamiento continuo en píxeles por segundo")]
    public float speed = 150f;

    private RectTransform rectTransform;
    private Vector2 currentDirection = Vector2.zero;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        // Se mueve continuamente mientras la dirección no sea cero
        if (currentDirection != Vector2.zero)
        {
            rectTransform.anchoredPosition += currentDirection * speed * Time.deltaTime;
        }
    }

    // Métodos para cuando se PRESIONA el botón físico
    public void StartMoveLeft() => currentDirection = Vector2.left;
    public void StartMoveRight() => currentDirection = Vector2.right;
    public void StartMoveUp() => currentDirection = Vector2.up;
    public void StartMoveDown() => currentDirection = Vector2.down;

    // Método para cuando se SUELTA el botón físico
    public void StopMove() => currentDirection = Vector2.zero;
}