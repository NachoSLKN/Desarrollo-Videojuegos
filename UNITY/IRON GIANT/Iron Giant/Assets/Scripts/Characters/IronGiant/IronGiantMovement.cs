using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public partial class IronGiantMovement : MonoBehaviour
{
    [Header("Ground Movement")]
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float runSpeed = 16f;
    [SerializeField] private float rotationSpeed = 8f;
    [SerializeField] private float groundAcceleration = 14f;
    [SerializeField] private float groundDeceleration = 20f;

    [Header("Camera-relative movement")]
    [Tooltip("Main Camera: movement follows the horizontal direction of the camera.")]
    [SerializeField] private Transform cameraTransform;

    [Header("Flying")]
    [SerializeField] private float flySpeed = 8f;
    [SerializeField] private float verticalFlySpeed = 6f;

    [Header("Flight Effects")]
    [SerializeField] private ParticleSystem leftFootFire;
    [SerializeField] private ParticleSystem leftFootSmoke;
    [SerializeField] private ParticleSystem rightFootFire;
    [SerializeField] private ParticleSystem rightFootSmoke;

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedForce = -2f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.35f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private float animationDampTime = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool showDebug;

    private CharacterController characterController;
    private InputAction interactInput, flightInput;

    private Vector2 moveInput;
    private float flyVerticalInput;
    private float verticalVelocity;
    private Vector3 horizontalVelocity;

    private bool isSprinting;
    public bool FeetPlanted {get;set;}
    public bool CanGrab => !GroundAction && !isFlying && !isPushing && isGrounded;
    private bool isPushing;
    private bool isGrounded;
    private bool isFlying;
    private bool returningToTown;
    public bool HasControl { get; private set; } = true;

    public bool Airborne => isFlying || GroundAction;

    public void Follow(Vector3 direction,bool run)
    {
        if (HasControl) return;
        moveInput=new Vector2(direction.x,direction.z);
        isSprinting=run;
    }

    public void SetControlled(bool active)
    {
        if (HasControl == active) return;
        HasControl = active;
        if (!active) ResetInputState();
    }

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int IsPushingHash =
        Animator.StringToHash("IsPushing");

    private static readonly int IsGroundedHash =
        Animator.StringToHash("IsGrounded");

    private static readonly int IsFlyingHash =
        Animator.StringToHash("IsFlying");

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        var input = GetComponent<PlayerInput>().actions;
        interactInput = input.FindAction("Player/Interact", true).Clone();
        flightInput = input.FindAction("Player/Fly", true).Clone();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform == null)
        {
            Debug.LogWarning(
                "IronGiantMovement: assign the Main Camera in Camera Transform for camera-relative controls.",
                this
            );
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError(
                "No Animator was found on IronGiant_Player or its children.",
                this
            );
        }

        if (groundCheck == null)
        {
            Debug.LogError(
                "GroundCheck has not been assigned.",
                this
            );
        }

        /*
         * Nos aseguramos de que los propulsores estén completamente
         * apagados al comenzar la escena.
         */
        StopFlightEffects(true);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || characterController == null || !characterController.enabled) return;
        if (AdvanceAction()) return;
        if (HasControl && !FeetPlanted)
        {
            UpdateSprintInput();
            if (interactInput.WasPressedThisFrame() || Keyboard.current?.eKey.wasPressedThisFrame == true) Interact();
            if (flightInput.WasPressedThisFrame() || Keyboard.current?.fKey.wasPressedThisFrame == true) ToggleFlight();
        }
        if (windup>0) return;
        CheckGround();

        if (isFlying)
        {
            MoveFlying();
        }
        else
        {
            MoveOnGround();
        }

        UpdateAnimator();
    }

    // Input: movement with keyboard or left stick.
    public void OnMove(InputValue value)
    {
        if (!HasControl) return;
        moveInput = value.Get<Vector2>();

        if (moveInput.sqrMagnitude < 0.01f)
        {
            moveInput = Vector2.zero;
        }
        else
        {
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        }

        if (showDebug)
        {
            Debug.Log($"[MOVE] {moveInput}", this);
        }
    }

    // Input: hold Shift / gamepad button to sprint.
    //public void OnSprint(InputValue value)
    //{
    //    isSprinting = value.isPressed;

    //    if (showDebug)
    //    {
    //        Debug.Log($"[SPRINT] {isSprinting}", this);
    //    }
    //}

    // Input: E toggles pushing mode.
    private void Interact()
    {
        if (isFlying)
        {
            return;
        }

        var hogarth = FindFirstObjectByType<HogarthMovement>();
        if (hogarth && hogarth.enabled && hogarth.TryTakePalm(this)) return;

        isPushing = !isPushing;
        if(isPushing)PlayGroundAction("Push Start");

        if (animator != null)
        {
            animator.SetBool(
                IsPushingHash,
                isPushing
            );
        }
    }

    // Input: F / gamepad button toggles flying mode.
    public void PlayGroundAction(string action)
    {
        if(!animator || !animator.isInitialized || !animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"))return;
        int state=Animator.StringToHash("Base Layer."+action);
        if(animator.HasState(0,state))animator.CrossFadeInFixedTime(state,.08f,0,0);
    }

    internal bool InFlight=>isFlying || lift>0 || windup>0;
    internal void ToggleFlight()
    {
        if (!UpgradeManager.CanFly || GroundAction)
        {
            return;
        }

        if (!isFlying && isGrounded && !isPushing)
        {
            horizontalVelocity = Vector3.zero;
            if(animator) animator.SetFloat(SpeedHash,0);
            windup=launchDuration;
            return;
        }
        SetFlight();
    }

    void SetFlight()
    {
        thrust=0;
        isFlying = !isFlying;
        horizontalVelocity = Vector3.zero;

        if (isFlying)
        {
            verticalVelocity = 0f;
            isPushing = false;

            PlayGroundAction("Flight Launch");
            PlayFlightEffects();
            RockwellComicEffects.Flight(transform.position + Vector3.up * 1.8f);
        }
        else
        {
            /*
             * Dejamos de emitir, pero no borramos las partículas
             * existentes. El humo seguirá flotando hasta desaparecer.
             */
            StopFlightEffects(false);
        }

        if (animator != null)
        {
            animator.SetBool(
                IsFlyingHash,
                isFlying
            );

            animator.SetBool(
                IsPushingHash,
                false
            );
        }

        if (showDebug)
        {
            Debug.Log($"[FLY] {isFlying}", this);
        }
    }

    // Input: used to go up and down while flying.
    public void OnFlyVertical(InputValue value)
    {
        if (!HasControl) return;
        flyVerticalInput = value.Get<float>();

        if (Mathf.Abs(flyVerticalInput) < 0.01f)
        {
            flyVerticalInput = 0f;
        }
    }

    public void ResetFall()
    {
        verticalVelocity=0f;
        isGrounded=true;
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded =
                characterController.isGrounded;
        }
        else
        {
            isGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundCheckRadius,
                groundLayer,
                QueryTriggerInteraction.Ignore
            );
        }

        if (animator != null)
        {
            animator.SetBool(
                IsGroundedHash,
                isGrounded
            );
        }

        if (
            isGrounded &&
            !isFlying &&
            verticalVelocity < 0f
        )
        {
            verticalVelocity = groundedForce;
        }
    }

    // The input is interpreted in the horizontal reference frame of the camera.
    // Preserves analog stick intensity and ignores camera pitch.
    private Vector3 GetCameraRelativeDirection()
    {
        Vector3 inputDirection = new Vector3(moveInput.x, 0f, moveInput.y);

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform == null)
        {
            // Fallback for a scene without a Main Camera; assign it in Inspector.
            return inputDirection;
        }

        Quaternion cameraYaw = Quaternion.Euler(
            0f, cameraTransform.eulerAngles.y, 0f
        );

        return HasControl ? cameraYaw * inputDirection : inputDirection;
    }

    private void MoveOnGround()
    {
        Vector3 direction = GetCameraRelativeDirection();
        if (RockwellCoastalScenery.ReturnToTown(transform, cameraTransform, ref returningToTown, ref direction))
            horizontalVelocity = direction * walkSpeed;
        if (FeetPlanted)
        {
            horizontalVelocity = Vector3.zero;
            direction = Vector3.zero;
        }
        bool isMoving = direction.sqrMagnitude > 0.01f;

        if (isMoving)
        {
            RotateTowards(direction.normalized);
        }

        float movementSpeed = isSprinting ? runSpeed : walkSpeed;
        if (UpgradeManager.HasArmor(UpgradeManager.GiantVariant.Legs)) movementSpeed *= 1.25f;
        Vector3 targetVelocity = direction * movementSpeed;
        float changeRate = isMoving ? groundAcceleration : groundDeceleration;
        if (isSprinting && isMoving) changeRate *= 2f;

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            Mathf.Max(0f, changeRate) * Time.deltaTime
        );

        if (!isGrounded)
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        if (isMoving && isSprinting && isGrounded && HasControl && !isPushing &&
            horizontalVelocity.magnitude>walkSpeed && TryHighStep(direction.normalized)) return;
        Vector3 swimPlanar=horizontalVelocity;
        SwimMotion.Apply(characterController,animator,true,ref swimPlanar,ref verticalVelocity);
        Vector3 velocity = swimPlanar + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    private void MoveFlying()
    {
        Vector3 horizontalDirection = GetCameraRelativeDirection();
        RockwellCoastalScenery.ReturnToTown(transform, cameraTransform, ref returningToTown, ref horizontalDirection);

        if (horizontalDirection.sqrMagnitude > 0.01f)
        {
            RotateTowards(horizontalDirection.normalized);
        }

        float kick = Mathf.SmoothStep(0,1,thrust/BlendTime);
        Vector3 horizontalFlightVelocity = horizontalDirection * (flySpeed*(1-kick));
        thrust=Mathf.Max(0,thrust-Time.deltaTime);
        Vector3 verticalFlightVelocity = Vector3.up * (Mathf.Lerp(flyVerticalInput * verticalFlySpeed,7f,kick));

        characterController.Move(
            (horizontalFlightVelocity + verticalFlightVelocity) * Time.deltaTime
        );
    }

    private void RotateTowards(Vector3 direction)
    {
        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction,
                Vector3.up
            );

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
    }

    private void PlayFlightEffects()
    {
        PlayParticleSystem(leftFootFire);
        PlayParticleSystem(leftFootSmoke);
        PlayParticleSystem(rightFootFire);
        PlayParticleSystem(rightFootSmoke);

        if (showDebug)
        {
            Debug.Log(
                "[FLIGHT FX] Thrusters started.",
                this
            );
        }
    }

    private void StopFlightEffects(
        bool clearExistingParticles
    )
    {
        ParticleSystemStopBehavior stopBehavior =
            clearExistingParticles
                ? ParticleSystemStopBehavior
                    .StopEmittingAndClear
                : ParticleSystemStopBehavior
                    .StopEmitting;

        StopParticleSystem(
            leftFootFire,
            stopBehavior
        );

        StopParticleSystem(
            leftFootSmoke,
            stopBehavior
        );

        StopParticleSystem(
            rightFootFire,
            stopBehavior
        );

        StopParticleSystem(
            rightFootSmoke,
            stopBehavior
        );

        if (showDebug)
        {
            Debug.Log(
                clearExistingParticles
                    ? "[FLIGHT FX] Thrusters stopped and cleared."
                    : "[FLIGHT FX] Thrusters stopped emitting.",
                this
            );
        }
    }

    private static void PlayParticleSystem(
        ParticleSystem particleSystem
    )
    {
        if (particleSystem == null)
        {
            return;
        }

        if (!particleSystem.isEmitting)
        {
            // A stopped emitter can still report playing while old particles fade.
            if (particleSystem.isPlaying)
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Play(
                true
            );
        }
    }

    private static void StopParticleSystem(
        ParticleSystem particleSystem,
        ParticleSystemStopBehavior stopBehavior
    )
    {
        if (particleSystem == null)
        {
            return;
        }

        particleSystem.Stop(
            true,
            stopBehavior
        );
    }

    private void LateUpdate()
    {
        if(lift>0)return;
        if (GroundAction) { PoseAction(); return; }
        if (CanGrab && animator)
            RunStance.Apply(animator,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.94f,animator.GetFloat(SpeedHash))));
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        bool isMoving =
            moveInput.sqrMagnitude > 0.01f;

        float targetSpeed;

        if (isFlying || FeetPlanted || !isMoving)
        {
            targetSpeed = 0f;
        }
        else if (isSprinting)
        {
            targetSpeed = 1f;
        }
        else
        {
            targetSpeed = 0.5f;
        }

        // A heavy run still needs a brisk cadence as the controller accelerates.
        float runningWeight = Mathf.InverseLerp(.5f,1f,animator.GetFloat(SpeedHash));
        float rate = Mathf.Lerp(.53f,.72f,Mathf.Clamp01(horizontalVelocity.magnitude/runSpeed));
        if (UpgradeManager.HasArmor(UpgradeManager.GiantVariant.Legs)) rate *= 1.25f;
        animator.SetFloat("StrideRate",Mathf.Lerp(1f,rate,runningWeight));

        if (targetSpeed <= 0f)
        {
            animator.SetFloat(
                SpeedHash,
                0f
            );
        }
        else
        {
            animator.SetFloat(
                SpeedHash,
                targetSpeed,
                animationDampTime,
                Time.deltaTime
            );
        }

        animator.SetBool(
            IsPushingHash,
            isPushing
        );

        animator.SetBool(
            IsGroundedHash,
            isGrounded
        );

        animator.SetBool(
            IsFlyingHash,
            isFlying
        );
    }

    private void ResetInputState()
    {
        moveInput = Vector2.zero;
        flyVerticalInput = 0f;

        isSprinting = false;
        isPushing = false;
        windup = thrust = stepTime = lift = 0;
        isFlying = false;

        verticalVelocity = 0f;
        horizontalVelocity = Vector3.zero;

        /*
         * Aquí sí limpiamos todo porque el componente
         * está perdiendo el foco o desactivándose.
         */
        StopFlightEffects(true);

        if (animator && animator.isActiveAndEnabled && animator.isInitialized && animator.runtimeAnimatorController)
        {
            animator.SetFloat(
                SpeedHash,
                0f
            );

            animator.SetBool(
                IsPushingHash,
                false
            );

            animator.SetBool(
                IsFlyingHash,
                false
            );
        }
    }

    private void OnEnable()
    {
        interactInput?.Enable();
        flightInput?.Enable();
    }

    private void OnDestroy()
    {
        interactInput?.Dispose();
        flightInput?.Dispose();
    }

    private void OnDisable()
    {
        interactInput?.Disable();
        flightInput?.Disable();
        ResetInputState();
    }

    private void OnApplicationFocus(
        bool hasFocus
    )
    {
        if (!hasFocus)
        {
            ResetInputState();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }

    private void UpdateSprintInput()
    {
        bool keyboardSprint =
            Keyboard.current != null &&
            Keyboard.current.leftShiftKey.isPressed;

        bool gamepadSprint =
            Gamepad.current != null &&
            Gamepad.current.leftStickButton.isPressed;

        isSprinting = keyboardSprint || gamepadSprint;
    }

}
