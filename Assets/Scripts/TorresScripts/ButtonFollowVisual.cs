using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ButtonFollowVisual : MonoBehaviour
{
    public Transform visualTarget;
    public Vector3 localAxis;
    public float resetSpeed = 5;
    public float followAngleThreshold = 45;

    [Header("Sincronización con VrButton (Auto-detectado)")]
    [SerializeField] private VrButton vrButton;

    private bool freeze = false;
    private Vector3 initialLocalPos;
    private Vector3 offset;
    private Transform pokeAttachTransform;
    private XRBaseInteractable interactable;
    private bool isFollowing = false;

    void Start()
    {
        initialLocalPos = visualTarget.localPosition;
        interactable = GetComponent<XRBaseInteractable>();

        if (vrButton == null)
        {
            vrButton = GetComponent<VrButton>();
            if (vrButton == null) vrButton = GetComponentInChildren<VrButton>();
            if (vrButton == null) vrButton = GetComponentInParent<VrButton>();
        }

        if (interactable != null)
        {
            interactable.hoverEntered.AddListener(Follow);
            interactable.hoverExited.AddListener(Reset);
            interactable.selectEntered.AddListener(Freeze);
        }
    }

    private bool PuedeMoverse()
    {
        return vrButton == null || vrButton.PuedeHundirseFisicamente;
    }

    public void Follow(BaseInteractionEventArgs hover)
    {
        if (!PuedeMoverse()) return;

        if (hover.interactorObject is XRPokeInteractor)
        {
            XRPokeInteractor interactor = (XRPokeInteractor)hover.interactorObject;
            isFollowing = true;
            pokeAttachTransform = interactor.attachTransform;
            offset = visualTarget.position - pokeAttachTransform.position;

            float pokeAngle = Vector3.Angle(offset, visualTarget.TransformDirection(localAxis));
            if (pokeAngle > followAngleThreshold)
            {
                isFollowing = false;
                freeze = true;
            }
        }
    }

    public void Reset(BaseInteractionEventArgs hover)
    {
        if (hover.interactorObject is XRPokeInteractor)
        {
            isFollowing = false;
            freeze = false;
        }
    }

    public void Freeze(BaseInteractionEventArgs hover)
    {
        if (!PuedeMoverse()) return;

        if (hover.interactorObject is XRPokeInteractor)
        {
            freeze = true;
        }
    }

    void Update()
    {
        // Si el botón se bloquea o desactiva mientras lo tocaban, libera la malla para que suba a su sitio
        if (!PuedeMoverse())
        {
            isFollowing = false;
            freeze = false;
        }

        if (freeze)
            return;

        if (isFollowing && pokeAttachTransform != null)
        {
            Vector3 localTargetPosition = visualTarget.InverseTransformPoint(pokeAttachTransform.position + offset);
            Vector3 constrainedLocalTargetPosition = Vector3.Project(localTargetPosition, localAxis);
            visualTarget.position = visualTarget.TransformPoint(constrainedLocalTargetPosition);
        }
        else
        {
            visualTarget.localPosition = Vector3.Lerp(visualTarget.localPosition, initialLocalPos, Time.deltaTime * resetSpeed);
        }
    }
}