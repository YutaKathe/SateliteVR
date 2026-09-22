using UnityEngine;

[System.Serializable] // <--- AGREGA ESTO AQUÍ
public class DialogueLine
{
    public string speakerName;

    [TextArea(3, 5)] // <--- ESTO HACE QUE APAREZCA EL CUADRO DE TEXTO GRANDE
    public string dialogueText;

    public Sprite speakerPortrait;
}