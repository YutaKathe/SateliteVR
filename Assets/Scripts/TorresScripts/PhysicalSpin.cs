using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PhysicalSpin : MonoBehaviour
{
    [Header("Ajustes de Frenado")]
    [Tooltip("Si está activo, se detiene inmediatamente al soltar/salir del trigger.")]
    public bool frenarEnSecoAlSoltar = false;

    [Tooltip("Fuerza de desaceleración cuando no hay nadie tocándolo (mayor valor = frena más rápido).")]
    public float friccionAlSoltar = 5f;

    private Rigidbody rb;
    private Quaternion lastTrackedRotation;
    private Collider touchingCollider;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (EsObjetoValido(other))
        {
            touchingCollider = other;
            lastTrackedRotation = other.transform.rotation;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (touchingCollider == other)
        {
            Quaternion currentRotation = other.transform.rotation;
            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(lastTrackedRotation);

            deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle > 180f) angle -= 360f;

            if (!float.IsNaN(axis.x) && !float.IsNaN(axis.y) && !float.IsNaN(axis.z) && Time.deltaTime > 0)
            {
                Vector3 targetAngularVelocity = axis * (angle * Mathf.Deg2Rad / Time.deltaTime);
                rb.AddTorque(targetAngularVelocity, ForceMode.Acceleration);
            }

            lastTrackedRotation = currentRotation;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (touchingCollider == other)
        {
            touchingCollider = null;

            if (frenarEnSecoAlSoltar)
            {
                // Corta de raíz toda la velocidad angular acumulada
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void FixedUpdate()
    {
        // Si nadie lo está tocando y no se frenó en seco, desacelera suavemente
        if (touchingCollider == null && !frenarEnSecoAlSoltar && rb.angularVelocity.sqrMagnitude > 0.001f)
        {
            rb.angularVelocity = Vector3.MoveTowards(
                rb.angularVelocity,
                Vector3.zero,
                friccionAlSoltar * Time.fixedDeltaTime
            );
        }
    }

    private bool EsObjetoValido(Collider other)
    {
        return other.CompareTag("Player") ||
               other.name.ToLower().Contains("hand") ||
               other.name.ToLower().Contains("controller");
    }
}