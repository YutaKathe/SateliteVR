using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class VRControlCombinacion : MonoBehaviour
{
    [SerializeField] private float tiempoMantenerReinicio = 1.5f;
    [SerializeField] private bool permitirMultiplesPulsacionesInicio = true;
    public UnityEvent onIniciar;
    public UnityEvent onReiniciar;

    private InputAction gripDerecho;
    private InputAction gripIzquierdo;
    private InputAction botonA;
    private InputAction botonB;
    private InputAction teclaInicioPC;
    private InputAction teclaReinicioPC;

    private bool iniciado;
    private float temporizadorReinicio;

    private void OnEnable()
    {
        gripDerecho = new InputAction(type: InputActionType.Button, binding: "<XRController>{RightHand}/gripPressed");
        gripIzquierdo = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/gripPressed");
        botonA = new InputAction(type: InputActionType.Button, binding: "<XRController>{RightHand}/primaryButton");
        botonB = new InputAction(type: InputActionType.Button, binding: "<XRController>{RightHand}/secondaryButton");
        teclaInicioPC = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/space");
        teclaReinicioPC = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/r");

        gripDerecho.Enable();
        gripIzquierdo.Enable();
        botonA.Enable();
        botonB.Enable();
        teclaInicioPC.Enable();
        teclaReinicioPC.Enable();
    }

    private void OnDisable()
    {
        gripDerecho.Disable();
        gripIzquierdo.Disable();
        botonA.Disable();
        botonB.Disable();
        teclaInicioPC.Disable();
        teclaReinicioPC.Disable();
    }

    private void Update()
    {
        if (!iniciado || permitirMultiplesPulsacionesInicio)
        {
            bool comboInicioVR = gripDerecho.IsPressed() && botonA.WasPressedThisFrame();
            bool inicioTeclado = teclaInicioPC.WasPressedThisFrame();

            if (comboInicioVR || inicioTeclado)
            {
                iniciado = true;
                onIniciar?.Invoke();
            }
        }

        bool comboReinicioVR = gripIzquierdo.IsPressed() && gripDerecho.IsPressed() && botonB.IsPressed();
        bool reinicioTeclado = teclaReinicioPC.WasPressedThisFrame();

        if (reinicioTeclado)
        {
            EjecutarReinicio();
            return;
        }

        if (comboReinicioVR)
        {
            temporizadorReinicio += Time.deltaTime;
            if (temporizadorReinicio >= tiempoMantenerReinicio)
            {
                temporizadorReinicio = 0f;
                EjecutarReinicio();
            }
        }
        else
        {
            temporizadorReinicio = 0f;
        }
    }

    public void EjecutarReinicio()
    {
        if (onReiniciar != null && onReiniciar.GetPersistentEventCount() > 0)
        {
            onReiniciar.Invoke();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}