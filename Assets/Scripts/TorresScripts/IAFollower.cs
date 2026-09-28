using UnityEngine;

public class IAFollower : MonoBehaviour
{
    [Header("Camera Target")]
    [SerializeField] private Transform vrCamera; // Drag your Main Camera here

    [Header("Positioning")]
    [SerializeField] private float forwardDistance = 1.5f; // How far in front of the player
    [SerializeField] private float heightOffset = -0.3f;    // Slightly below eye level so it doesn't block vision
    [SerializeField] private float sideOffset = 0.4f;      // Slightly to the right or left (optional)

    [Header("Movement Smoothing")]
    [SerializeField] private float followSpeed = 4f;       // Lower = smoother/lagging behind; Higher = stiffer
    [SerializeField] private float rotationSpeed = 5f;     // How fast it rotates to face you

    [Header("Idle Bobbing Effect")]
    [SerializeField] private float bobFrequency = 1.5f;    // Speed of floating rhythm
    [SerializeField] private float bobAmplitude = 0.05f;   // Height of the float (keep low for VR comfort)

    void Update()
    {
        if (vrCamera == null) return;

        Vector3 targetPosition = vrCamera.position
            + (vrCamera.forward * forwardDistance)
            + (vrCamera.up * heightOffset)
            + (vrCamera.right * sideOffset);

        float bobbing = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        targetPosition.y += bobbing;

        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        Vector3 lookDirection = vrCamera.position - transform.position;
        lookDirection.y = 0; 

        if (lookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
