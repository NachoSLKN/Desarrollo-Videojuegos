using UnityEngine;

public class PlayerCameraManager : MonoBehaviour
{
    private InputManager inputManager;

    public Transform playerTransform;
    public Transform cameraPivot;

    private Vector3 camFollowVelocity = Vector3.zero;

    [Header("Camera Settings")]
    public float camFollowSpeed = 0.1f;
    public float camLookSpeed = 0.1f;
    public float camPivotSpeed = 0.1f;

    public float lookAngle;
    public float pivotAngle;

    public float minimunPivotAngle = -30f;
    public float maximumPivotAngle = 30f;




    [Header("Scoped Settings")]
    public float scopedFOV = 20f;
    public float defaultFOV = 60f;
    bool isScoped = false;
    public new Camera camera;





    private void Awake()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PlayerManager playerManager =
            FindFirstObjectByType<PlayerManager>();

        inputManager =
            FindFirstObjectByType<InputManager>();

        playerTransform = playerManager.transform;

        transform.position = playerTransform.position;
        transform.rotation = Quaternion.identity;

        lookAngle = playerTransform.eulerAngles.y;
        pivotAngle = 0f;
    }

    public void HandleAllCameraMovement()
    {
        FollowTarget();
        RotateCamera();
        HandleScopedFOV();
    }

    private void FollowTarget()
    {
        Vector3 targetPosition = Vector3.SmoothDamp(
            transform.position,
            playerTransform.position,
            ref camFollowVelocity,
            camFollowSpeed
        );

        transform.position = targetPosition;
    }

    private void RotateCamera()
    {
        lookAngle += inputManager.cameraInputX * camLookSpeed;
        pivotAngle -= inputManager.cameraInputY * camPivotSpeed;

        pivotAngle = Mathf.Clamp(
            pivotAngle,
            minimunPivotAngle,
            maximumPivotAngle
        );

        transform.rotation =
            Quaternion.Euler(0f, lookAngle, 0f);

        cameraPivot.localRotation =
            Quaternion.Euler(pivotAngle, 0f, 0f);

        if (isScoped == true)
        {
            camLookSpeed = .3f;
            camPivotSpeed = .3f;
            minimunPivotAngle = -0.5f;
            maximumPivotAngle = 6f;

            playerTransform.rotation = Quaternion.Euler(pivotAngle, lookAngle, 0);

        }
        else
        {
            camLookSpeed = 0.1f;
            camPivotSpeed = .1f;
            minimunPivotAngle = -30f;
            maximumPivotAngle = 30f;


        }


    }


    private void HandleScopedFOV()
    {
        if (inputManager.scopeInput)
        {
            camera.fieldOfView = scopedFOV;
            isScoped = true;

        }
        else
        {
            camera.fieldOfView = defaultFOV;
            isScoped = false;
        }
    }
}