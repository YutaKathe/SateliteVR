using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PhysicalSpin : MonoBehaviour
{
    private Rigidbody rb;
    private Quaternion lastTrackedRotation;
    private Collider touchingCollider;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Identifica que es una mano o controlador (por ejemplo, por su Tag o componentes)
        if (other.CompareTag("Player") || other.name.ToLower().Contains("hand") || other.name.ToLower().Contains("controller"))
        {
            touchingCollider = other;
            lastTrackedRotation = other.transform.rotation;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (touchingCollider == other)
        {
            // Calcula la rotación relativa (delta) que hizo la mano en este frame
            Quaternion currentRotation = other.transform.rotation;
            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(lastTrackedRotation);

            // Convierte el delta a un vector de velocidad angular de torsión
            deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle > 180f) angle -= 360f;

            if (!float.IsNaN(axis.x) && !float.IsNaN(axis.y) && !float.IsNaN(axis.z) && Time.deltaTime > 0)
            {
                // Convierte el ángulo a radianes por segundo (velocidad angular de la física)
                Vector3 angularVelocity = axis * (angle * Mathf.Deg2Rad / Time.deltaTime);

                // Aplica el torque a la esfera usando la velocidad calculada de la mano
                rb.AddTorque(angularVelocity, ForceMode.Acceleration);
            }

            lastTrackedRotation = currentRotation;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (touchingCollider == other)
        {
            touchingCollider = null;
        }
    }
}
