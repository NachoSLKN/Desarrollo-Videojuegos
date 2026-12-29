using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    private InputManager inputManager;
    private PlayerMovement playerMovement;
    private PlayerCameraManager cameraManager;

    private void Awake()
    {
        inputManager = GetComponent<InputManager>();
        playerMovement = GetComponent<PlayerMovement>();
        cameraManager = FindFirstObjectByType<PlayerCameraManager>();
    }

    private void Update()
    {
        // Input y parámetros del Animator.
        if (Time.timeScale > 0f && !WeaponWheel.IsOpen) inputManager.HandleAllInputs();
    }

    private void FixedUpdate()
    {
        // Todo lo relacionado con el Rigidbody.
        if (!WeaponWheel.IsOpen) playerMovement.HandleAllMovement();
    }

    private void LateUpdate()
    {
        // La cámara se actualiza después de mover al personaje.
        if (Time.timeScale > 0f && !WeaponWheel.IsOpen && cameraManager != null) cameraManager.HandleAllCameraMovement();
    }
}