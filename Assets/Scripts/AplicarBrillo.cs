using UnityEngine;
using UnityEngine.UI;

public class AplicarBrillo : MonoBehaviour
{
    public Image panelBrillo;

    void Start()
    {
        // Lee el valor guardado en PlayerPrefs (o 0.5f si aún no existe)
        float valorBrillo = PlayerPrefs.GetFloat("brillo", 0.5f);

        // Aplica la opacidad (alpha) al panel de brillo de la escena actual
        if (panelBrillo != null)
        {
            panelBrillo.color = new Color(panelBrillo.color.r, panelBrillo.color.g, panelBrillo.color.b, valorBrillo);
        }
    }
}