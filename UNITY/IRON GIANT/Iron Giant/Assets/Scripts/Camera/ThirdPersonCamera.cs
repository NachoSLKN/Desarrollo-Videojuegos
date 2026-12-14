using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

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

    [SerializeField] private LayerMask collisionLayers;
    [SerializeField, Min(.05f)] private float collisionRadius = .22f;

    private IronGiantCannon armPose;
    private float shoulderView;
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

        if (lockCursor) CaptureCursor();
        else ReleaseCursor();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !lockCursor || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame && !FindFirstObjectByType<ChapterPresentation>())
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

    public void FaceDirection(Vector3 direction)
    {
        float heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        yaw = Mathf.MoveTowardsAngle(yaw, heading, 300f * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || target == null)
        {
            return;
        }

        if (!initialized)
        {
            InitializeOrbit();
        }

        // El movimiento del ratón se mide en píxeles por frame: no multiplicar por deltaTime.
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool canReadMouse = lockCursor
            ? Cursor.lockState == CursorLockMode.Locked
            : !pointerOverUI;
        if (Mouse.current != null && canReadMouse)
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
        // The entire forearm projects behind the shoulder in the centred rear view.
        // Shift the orbit pivot while keeping mouse rotation and collision testing.
        if(!armPose && target.name=="CameraTarget")armPose=target.GetComponentInParent<IronGiantCannon>();
        bool aiming=armPose && armPose.HasRangedArm && Mouse.current?.rightButton.isPressed==true;
        shoulderView=Mathf.MoveTowards(shoulderView,aiming?1f:0f,Time.deltaTime*5.5f);
        if(shoulderView>0)
        {
            float height=GiantAppearance.Shared.height;
            float blend=Mathf.SmoothStep(0,1,shoulderView);
            var offset=orbitRotation*new Vector3(.42f,.19f,0)*Mathf.Min(height,distance*.53f);
            if(collisionLayers.value!=0 && Physics.SphereCast(pivot,collisionRadius,offset.normalized,
                out var obstruction,offset.magnitude,collisionLayers,QueryTriggerInteraction.Ignore))
                offset=offset.normalized*Mathf.Max(0,obstruction.distance-.15f);
            pivot+=offset*blend;
        }
        Vector3 desiredPosition = ResolveOrbit(pivot, orbitRotation);

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref followVelocity, followSmoothTime);

        Vector3 lookDirection = pivot - transform.position;
        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }
    }

    private Vector3 ResolveOrbit(Vector3 pivot, Quaternion rotation)
    {
        Vector3 direction = rotation * Vector3.back;
        if (collisionLayers.value != 0 && Physics.SphereCast(pivot, collisionRadius, direction,
            out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
            return pivot + direction * Mathf.Max(.15f, hit.distance - .09f);
        return pivot + direction * distance;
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
        transform.position = ResolveOrbit(pivot, rotation);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        followVelocity = Vector3.zero;
        initialized = true;
    }

    public void SetGiantHeight(float meters)
    {
        float factor=meters/3.2f;
        minDistance*=factor;
        maxDistance*=factor;
        distance*=factor*.74f;
        zoomSensitivity*=factor;
        initialized=false;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        armPose=target?target.GetComponentInParent<IronGiantCannon>():null;
        shoulderView=0;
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
        transform.position = ResolveOrbit(pivot, rotation);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
    }

    private void CaptureCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        ReleaseCursor();
    }
}
