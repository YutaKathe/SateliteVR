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
          
            Quaternion currentRotation = other.transform.rotation;
            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(lastTrackedRotation);

           
            deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle > 180f) angle -= 360f;

            if (!float.IsNaN(axis.x) && !float.IsNaN(axis.y) && !float.IsNaN(axis.z) && Time.deltaTime > 0)
            {
             
                Vector3 angularVelocity = axis * (angle * Mathf.Deg2Rad / Time.deltaTime);

             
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
