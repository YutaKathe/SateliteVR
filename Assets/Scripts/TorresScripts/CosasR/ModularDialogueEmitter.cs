using UnityEngine;
using TMPro;

public class ModularDialogueEmitter : MonoBehaviour
{
    [Header("Canal de Alerta")]
    [SerializeField] private VoidEventSO onSystemAlertChannel;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI dialogueText;

    // Llama a este método para procesar y mostrar cada frase
    public void DisplaySentence(string sentence)
    {
        // 1. Detectar si la frase contiene el tag de evento
        if (sentence.Contains("[ALERT]"))
        {
            // Disparar el evento desacoplado
            if (onSystemAlertChannel != null)
                onSystemAlertChannel.Raise();

            // Limpiar la etiqueta para que el jugador no la lea en pantalla
            sentence = sentence.Replace("[ALERT]", "").TrimStart();
        }

        if (dialogueText != null)
            dialogueText.text = sentence;
    }
}