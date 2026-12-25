using UnityEngine;

public class CameraFacing : MonoBehaviour
{
    public Camera cameraToLookAt;

    void Start()
    {
        if (cameraToLookAt == null)
        {
            cameraToLookAt = Camera.main;
        }
    }

    void Update()
    {
        // Unity 6 safe fallback: If still null, find any active camera in the scene
        if (cameraToLookAt == null)
        {
            cameraToLookAt = Object.FindFirstObjectByType<Camera>();
            if (cameraToLookAt == null) return; // Protects against crashes if no camera exists
        }

        // Face the camera fully
        transform.LookAt(cameraToLookAt.transform.position);

        // Flip 180 degrees so the front of the sprite faces the lens
        transform.Rotate(0f, 180f, 0f);
    }
}