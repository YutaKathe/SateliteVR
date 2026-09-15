using UnityEngine;

public class DialogueLine : MonoBehaviour
{
    public string speakerName;
    [TextArea(1, 3)]
    public string dialogueText;
    public Sprite speakerPortrait;
}
