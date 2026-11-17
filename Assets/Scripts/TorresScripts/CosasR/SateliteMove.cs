using UnityEngine;

public class SateliteMove : MonoBehaviour
{
    [Header("Configuración de Velocidad")]
    [Tooltip("Velocidad de desplazamiento continuo en píxeles por segundo")]
    public float speed = 150f;

    [Header("Límites de Pantalla (Bordes del Monitor)")]
    [Tooltip("Si está activo, usa automáticamente el tamaño del panel padre para que el satélite no se salga.")]
    public bool usarLimitesDelPanelPadre = true;
    [Tooltip("Margen interno en píxeles para que el satélite no toque el borde exacto del monitor.")]
    public float margenBorde = 10f;
    [Tooltip("Opcional: Arrastra el RectTransform del panel del minijuego. Si lo dejas vacío, toma el padre directo.")]
    [SerializeField] private RectTransform panelContenedor;

    [Header("Límites Manuales (Si desactivas 'Usar Límites Del Panel Padre')")]
    public Vector2 limiteX = new Vector2(-350f, 350f);
    public Vector2 limiteY = new Vector2(-200f, 200f);

    private RectTransform rectTransform;
    private Vector2 currentDirection = Vector2.zero;
    private Vector2 initialPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            initialPosition = rectTransform.anchoredPosition;
        }

        if (panelContenedor == null && transform.parent != null)
        {
            panelContenedor = transform.parent.GetComponent<RectTransform>();
        }
    }

    private void Update()
    {
        // Se mueve continuamente mientras la dirección no sea cero, respetando los bordes
        if (currentDirection != Vector2.zero && rectTransform != null)
        {
            Vector2 nuevaPos = rectTransform.anchoredPosition + currentDirection * speed * Time.deltaTime;
            rectTransform.anchoredPosition = AplicarLimites(nuevaPos);
        }
    }

    private Vector2 AplicarLimites(Vector2 pos)
    {
        if (usarLimitesDelPanelPadre && panelContenedor != null)
        {
            Rect rectPadre = panelContenedor.rect;
            Rect rectSatelite = rectTransform.rect;

            float mitadAnchoSat = (rectSatelite.width * rectTransform.localScale.x) * 0.5f + margenBorde;
            float mitadAltoSat = (rectSatelite.height * rectTransform.localScale.y) * 0.5f + margenBorde;

            float minX = rectPadre.xMin + mitadAnchoSat;
            float maxX = rectPadre.xMax - mitadAnchoSat;
            float minY = rectPadre.yMin + mitadAltoSat;
            float maxY = rectPadre.yMax - mitadAltoSat;

            // Prevención por si el panel contenedor es más pequeño que el icono
            if (minX > maxX) { float centroX = (minX + maxX) * 0.5f; minX = maxX = centroX; }
            if (minY > maxY) { float centroY = (minY + maxY) * 0.5f; minY = maxY = centroY; }

            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
        }
        else
        {
            pos.x = Mathf.Clamp(pos.x, limiteX.x, limiteX.y);
            pos.y = Mathf.Clamp(pos.y, limiteY.x, limiteY.y);
        }

        return pos;
    }

    public void ResetPosition()
    {
        currentDirection = Vector2.zero;
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = initialPosition;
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