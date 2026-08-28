using UnityEngine;
using UnityEngine.UI;

public class LogicaBrillo : MonoBehaviour
{
    public Slider slider;
    public float sliderValue;
    public Image panelBrillo;

    void Start()
    {
        // Carga el valor guardado o usa 0.5f por defecto
        sliderValue = PlayerPrefs.GetFloat("brillo", 0.5f);

        if (slider != null)
        {
            slider.value = sliderValue;
        }

        AplicarColor(sliderValue);
    }

    public void ChangeSlider(float valor)
    {
        sliderValue = valor;
        PlayerPrefs.SetFloat("brillo", sliderValue);
        AplicarColor(sliderValue);
    }

    private void AplicarColor(float valor)
    {
        if (panelBrillo != null)
        {
            panelBrillo.color = new Color(panelBrillo.color.r, panelBrillo.color.g, panelBrillo.color.b, valor);
        }
    }
}