using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cámara orbital de tercera persona para CharacterTest.
/// Es independiente de la rotación del jugador: WASD lo mueve respecto a la cámara.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float lookHeight = 2.2f;

    [Header("Órbita")]
    [SerializeField, Min(1f)] private float distance = 7f;
    [SerializeField] private float initialPitch = 15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Min(0f)] private float gamepadLookSpeed = 145f;

    [Header("Suavizado")]
    [SerializeField, Min(0.01f)] private float followSmoothTime = 0.10f;

    [Header("Zoom")]
    [SerializeField, Min(1f)] private float minDistance = 3f;
    [SerializeField, Min(1f)] private float maxDistance = 12f;
    [SerializeField, Min(0f)] private float zoomSensitivity = 0.01f;

    [Header("Cursor (escena de pruebas)")]
    [SerializeField] private bool lockCursor = true;

    private float yaw;
    private float pitch;
    private Vector3 followVelocity;
    private bool initialized;

    private void Start()
    {
        if (target != null)
        {
            InitializeOrbit();
        }

        if (lockCursor)
        {
            CaptureCursor();
        }
    }

    private void Update()
    {
        if (!lockCursor || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            CaptureCursor();
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (!initialized)
        {
            InitializeOrbit();
        }

        // El movimiento del ratón se mide en píxeles por frame: no multiplicar por deltaTime.
        if (Mouse.current != null && (!lockCursor || Cursor.lockState == CursorLockMode.Locked))
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;

            float scroll = Mouse.current.scroll.ReadValue().y;
            distance -= scroll * zoomSensitivity;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.rightStick.ReadValue();
            if (stick.sqrMagnitude > 0.01f)
            {
                yaw += stick.x * gamepadLookSpeed * Time.deltaTime;
                pitch -= stick.y * gamepadLookSpeed * Time.deltaTime;
            }
        }

        pitch = Mathf.Clamp(pitch, Mathf.Min(minPitch, maxPitch), Mathf.Max(minPitch, maxPitch));
        distance = Mathf.Clamp(distance, Mathf.Min(minDistance, maxDistance), Mathf.Max(minDistance, maxDistance));

        Vector3 pivot = GetPivot();
        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPosition = pivot + orbitRotation * new Vector3(0f, 0f, -distance);

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref followVelocity, followSmoothTime);

        Vector3 lookDirection = pivot - transform.position;
        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }
    }

    private Vector3 GetPivot()
    {
        return target.position + Vector3.up * lookHeight;
    }

    private void InitializeOrbit()
    {
        yaw = target.eulerAngles.y;
        pitch = initialPitch;
        distance = Mathf.Clamp(distance, Mathf.Min(minDistance, maxDistance), Mathf.Max(minDistance, maxDistance));

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = GetPivot();
        transform.position = pivot + rotation * new Vector3(0f, 0f, -distance);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        followVelocity = Vector3.zero;
        initialized = true;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        followVelocity = Vector3.zero;

        if (target == null)
        {
            return;
        }

        if (!initialized)
        {
            InitializeOrbit();
            return;
        }

        // Conservar el ángulo al cambiar de personaje, pero saltar a su nueva posición.
        Vector3 pivot = GetPivot();
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = pivot + rotation * new Vector3(0f, 0f, -distance);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
    }

    private void CaptureCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
