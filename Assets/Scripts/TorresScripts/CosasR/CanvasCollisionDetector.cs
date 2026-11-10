using UnityEngine;
using UnityEngine.Events;

public class CanvasCollisionDetector : MonoBehaviour
{
    [Header("Imágenes a evaluar")]
    [SerializeField] private RectTransform playerImage;
    [SerializeField] private RectTransform targetImage;

    [Header("Margen de choque")]
    [Tooltip("Distancia en píxeles de Canvas para considerar que chocaron")]
    [SerializeField] private float contactDistance = 50f;

    [Header("Qué ocurre al chocar")]
    public UnityEvent onCollision;

    private bool hasCollided = false;

    void Update()
    {
        if (hasCollided) return;
        if (playerImage == null || targetImage == null) return;

        // Medir distancia entre los centros de las dos imágenes
        float distance = Vector2.Distance(playerImage.anchoredPosition, targetImage.anchoredPosition);

        if (distance <= contactDistance)
        {
            hasCollided = true;
            Debug.Log("<color=green>[MINIJUEGO]</color> ¡Choque detectado!");
            onCollision?.Invoke();
        }
    }

    public void ResetCollision()
    {
        hasCollided = false;
    }
}