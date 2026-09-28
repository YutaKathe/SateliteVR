using UnityEngine;
using UnityEngine.EventSystems; // Necesario para detectar clics en objetos 3D
using UnityEngine.InputSystem;  // New Input System

public class DialogueNPC : MonoBehaviour, IPointerClickHandler
{
    public DialogueLine[] dialogueLines;

    [HideInInspector]
    public bool dialogueStarted = false;

    private void Update()
    {
        // Reinicia el estado cuando el DialogueManager termina la conversación
        if (dialogueStarted && DialogueManager.instance != null && DialogueManager.instance.dialogueFinished)
        {
            dialogueStarted = false;
        }
    }

    // Este método se activa automáticamente al hacer Clic Izquierdo (o presionar con el Puntero VR) sobre la Esfera
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            TriggerDialogue();
        }
    }

    public void TriggerDialogue()
    {
        if (!dialogueStarted && DialogueManager.instance != null)
        {
            DialogueManager.instance.StartDialogue(dialogueLines);
            dialogueStarted = true;
        }
    }
}