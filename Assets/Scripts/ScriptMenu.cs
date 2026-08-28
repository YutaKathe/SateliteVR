using UnityEngine;
using UnityEngine.SceneManagement;

public class ScriptMenu : MonoBehaviour
{
    // Carga la escena del Nivel 1
    public void EmpezarJuego()
    {
        SceneManager.LoadScene("Nivel1");
    }

    // Carga la escena de Opciones
    public void AbrirOpciones()
    {
        SceneManager.LoadScene("ConfigSonido");
    }

    // Cierra el videojuego
    public void QuitGame()
    {
        Debug.Log("Saliendo del juego..."); // Mensaje para confirmar que funciona en el editor
        Application.Quit();
    }
}
