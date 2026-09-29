using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class ScreenDisplay : MonoBehaviour
{
    [Header("Componentes Pantalla")]
    [SerializeField] private MeshRenderer quadRenderer;
    [SerializeField] private TextMeshPro tituloText;
    [SerializeField] private TextMeshPro descText;

    [Header("Textura por Defecto")]
    [SerializeField] private Texture texturaVacia;

    private Material displayMaterial;

    private void Awake()
    {
        if (quadRenderer != null)
        {
            displayMaterial = quadRenderer.material;
        }
    }

    public void MostrarInfo(PuntosInteresData data)
    {
        if (data == null) return;

        if (tituloText != null) tituloText.text = data.nombre;
        if (descText != null) descText.text = data.dato;

        if (displayMaterial != null && data.imageUbic != null)
        {
            displayMaterial.mainTexture = data.imageUbic;
        }

    }

    public void LimpiarPantalla()
    {
        if (tituloText != null) tituloText.text = "";
        if (descText != null) descText.text = "";

        if (displayMaterial != null)
        {
            displayMaterial.mainTexture = texturaVacia;
        }

    }
}
