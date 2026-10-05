using UnityEngine;

public class Rotate : MonoBehaviour
{
 
    public bool rotateX = false;
    public bool rotateY = false;
    public bool rotateZ = false;

    public float speed = 50f;

    private void Update()
    {
        Vector3 rotation = Vector3.zero;
        if (rotateX) rotation += Vector3.right;
        if (rotateY) rotation += Vector3.up;
        if (rotateZ) rotation += Vector3.down;

        transform.Rotate(rotation * speed * Time.deltaTime);
    }
}
