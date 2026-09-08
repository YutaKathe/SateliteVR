using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ControladorDialogos : MonoBehaviour
{
    [Header("Referencias de la UI")]
    public TextMeshProUGUI textoEnPantalla; // Arrastra el texto de la UI aquí
    public Button botonSiguiente;          // Arrastra el botón de la UI aquí

    [Header("Tus Diálogos")]
    [TextArea(2, 5)]
    public string[] misDialogos; // Aquí escribes tu lista de textos personalizados en Unity

    private int indiceActual = 0;

    void Start()
    {
        // Vincular el botón para que avance al hacer clic
        if (botonSiguiente != null)
        {
            botonSiguiente.onClick.AddListener(SiguienteTexto);
        }

        // Mostrar el primer diálogo al iniciar
        MostrarTexto();
    }

    public void SiguienteTexto()
    {
        // Verificar si quedan diálogos por mostrar
        if (misDialogos != null && indiceActual < misDialogos.Length - 1)
        {
            indiceActual++;
            MostrarTexto();
        }
        else
        {
            // Opcional: Qué hacer al llegar al final de la lista
            if (botonSiguiente != null)
            {
                botonSiguiente.interactable = false; // Desactiva el botón al terminar
            }
        }
    }

    private void MostrarTexto()
    {
        if (textoEnPantalla != null && misDialogos.Length > 0)
        {
            textoEnPantalla.text = misDialogos[indiceActual];
        }
    }
}