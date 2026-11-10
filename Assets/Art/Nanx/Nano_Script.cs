using UnityEngine;
using Yarn.Unity;

public class Nano_Script : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] DialogueRunner runner;

    void Start()
    {
        runner.AddCommandHandler<string>("anim", Play);
    }

    public void Play(string expressions)
    {
        Debug.Log("Comando anim recibido: " + expressions);
        animator.Play(expressions);
    }
}
