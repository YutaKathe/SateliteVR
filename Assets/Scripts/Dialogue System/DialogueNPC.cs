using UnityEngine;

public class DialogueNPC : MonoBehaviour
{
    public DialogueLine[] dialogueLines;

    private bool playerInRange = false;
    public bool dialogueStarted = false;

    private void Update()
    {
        if (playerInRange && dialogueStarted == false && ( Input.GetButtonDown("Jump") || Input.GetButtonDown("Fire1")))
        {
            DialogueManager.instance.StartDialogue(dialogueLines);
            dialogueStarted = true;
        }

        if( dialogueStarted && DialogueManager.instance.dialogueFinished == true)
        {
            dialogueStarted = false;
        }
    }

    private void OnTriggerEnter(Collider collision)
    {
        if(collision.gameObject.tag == "Player")
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider collision)
    {
        if(collision.gameObject.tag == "Player")
        {
            playerInRange = false;
        }
    }
}
