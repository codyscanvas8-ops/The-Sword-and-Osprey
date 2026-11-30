using UnityEngine;
using UnityEngine.InputSystem;

public class IdleOrbitCamera : MonoBehaviour
{
    public Transform woodenBoard;

    public float idleDelay = 60f;
    public float orbitSpeed = 12f;

    Camera cam;
    Vector3 homePosition;
    Quaternion homeRotation;
    float homeSize;

    Vector2 lastMouse;
    float lastActivity;
    float angle;

    void Start()
    {
        cam = GetComponent<Camera>();

        // Remember the original gameplay camera.
        homePosition = transform.position;
        homeRotation = transform.rotation;
        homeSize = cam.orthographicSize;

        if (Mouse.current != null)
            lastMouse = Mouse.current.position.ReadValue();

        lastActivity = Time.unscaledTime;
    }

    void Update()
    {
        if (woodenBoard == null) return;

        if (Mouse.current != null)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();

            if ((mouse - lastMouse).sqrMagnitude > 0.25f)
                lastActivity = Time.unscaledTime;

            lastMouse = mouse;
        }

        bool idle = Time.unscaledTime - lastActivity >= idleDelay;

        // Get the real centre of the board, even if offset.
        Vector3 centre = woodenBoard.GetComponent<Renderer>()
            .bounds.center;

        Vector3 targetPosition = homePosition;
        Quaternion targetRotation = homeRotation;

        if (idle)
        {
            angle += orbitSpeed * Time.unscaledDeltaTime;

            float radians = angle * Mathf.Deg2Rad;

            targetPosition = centre + new Vector3(
                Mathf.Sin(radians) * 9f,
                8f,
                Mathf.Cos(radians) * 9f
            );

            targetRotation = Quaternion.LookRotation(
                centre - targetPosition);
        }

        // Smoothly orbit or return to the original view.
        float smooth = 1f - Mathf.Exp(
            -3f * Time.unscaledDeltaTime);

        transform.position = Vector3.Lerp(
            transform.position, targetPosition, smooth);

        transform.rotation = Quaternion.Slerp(
            transform.rotation, targetRotation, smooth);

        if (cam.orthographic)
            cam.orthographicSize = Mathf.Lerp(
                cam.orthographicSize,
                idle ? 6f : homeSize,
                smooth);
    }
}

