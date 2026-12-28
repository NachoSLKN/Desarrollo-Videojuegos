using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class HogarthMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float rotationSpeed = 10f;

    [SerializeField] private Transform movementCamera;
    [SerializeField, Min(0f)] private float runSpeed = 6.25f;
    [SerializeField, Min(0f)] private float acceleration = 22f;
    [SerializeField, Min(0f)] private float deceleration = 26f;
    [SerializeField, Range(0f, 1f)] private float airControl = .55f;
    [SerializeField, Min(.1f)] private float jumpHeight = 1.45f;
    [SerializeField, Min(0f)] private float coyoteTime = .10f;
    [SerializeField, Min(0f)] private float jumpBuffer = .12f;
    private Vector3 planarVelocity;
    private float coyoteRemaining;
    private float bufferedJump;
    private float airTime;
    private bool startedSprint;
    private static readonly int GroundJump=Animator.StringToHash("Base Layer.Ground Jump");

    private void PlayAction(int state,float blend=.065f) => PlayAction(animator,state,blend);

    internal static void TakeOff(Animator body) => PlayAction(body,GroundJump,.045f);
    internal static void LandSoftly(Animator body) => PlayAction(body,Animator.StringToHash("Base Layer.Soft Landing"),.065f);

    static void PlayAction(Animator animator,int state,float blend)
    {
        if(animator && animator.isActiveAndEnabled && animator.isInitialized && animator.HasState(0,state))
            animator.CrossFadeInFixedTime(state,blend,0,0);
    }

    public void PlayPickup()
    {
        if(HasControl && !heldGiant && !isHanging && characterController.isGrounded && moveInput.sqrMagnitude<.04f)
            PlayAction(Animator.StringToHash("Base Layer.Scrap Pickup"));
    }
    private bool sprinting;
    public bool HasControl { get; private set; } = true;
    public bool IsAttached => heldGiant;
    public bool IsOnLedge => isHanging;
    private IronGiantMovement heldGiant;
    private CharacterController giantBody;
    private Transform palm;
    private float climbAngle, climbY;
    private InputAction interactInput, movementInput, jumpInput, sprintInput;

    public void PlaceAtDoor(Vector3 position, Quaternion rotation)
    {
        characterController.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        planarVelocity = Vector3.zero;
        verticalVelocity = bufferedJump = coyoteRemaining = 0;
        characterController.enabled = true;
    }

    private void Interact()
    {
        if (heldGiant)
        {
            ReleaseGiant(false);
            return;
        }

        if (!isHanging && TownInteraction.Use(this,interactInput)) return;
        if (!isHanging && AnnieDiner.Interact(this)) return;
        foreach (var giant in FindObjectsByType<IronGiantMovement>(FindObjectsSortMode.None))
        {
            if (!giant.enabled || !giant.TryGetComponent(out CharacterController body) || !body.enabled) continue;
            if ((body.bounds.ClosestPoint(transform.position) - transform.position).sqrMagnitude > 1.65f * 1.65f) continue;
            if (RooftopLift.Request(giant,this)) return;
            Attach(giant, body, null);
            break;
        }
    }

    public bool TryTakePalm(IronGiantMovement giant)
    {
        if (heldGiant == giant && palm)
        {
            ReleaseGiant(false);
            return true;
        }

        if (!giant.TryGetComponent(out CharacterController body)) return false;
        if (heldGiant != giant && (body.bounds.ClosestPoint(transform.position) - transform.position).sqrMagnitude > 2.1f * 2.1f)
            return false;

        var giantAnimator = giant.GetComponent<Animator>();
        Transform hand = giantAnimator && giantAnimator.isHuman ? giantAnimator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        if (!hand)
        {
            foreach (Transform bone in giant.GetComponentsInChildren<Transform>())
            {
                if (bone.name != "mixamorig:RightHand") continue;
                hand = bone;
                break;
            }
        }
        if (!hand) return false;
        if (RooftopLift.TryBegin(giant, this, hand)) return true;
        Attach(giant, body, hand);
        return true;
    }

    private void Attach(IronGiantMovement giant, CharacterController body, Transform hand)
    {
        heldGiant = giant;
        giantBody = body;
        palm = hand;
        Vector3 offset = giant.transform.InverseTransformPoint(transform.position) - body.center;
        climbAngle = Mathf.Atan2(offset.x, offset.z);
        climbY = Mathf.Clamp(offset.y, -body.height * 0.35f, body.height * 0.55f);
        isHanging = isJumpingFromWall = false;
        bufferedJump = coyoteRemaining = 0f;
        verticalVelocity = 0f;
        planarVelocity = Vector3.zero;
        characterController.enabled = false;
        if (animator)
        {
            animator.SetBool(IsHangingHash, !palm);
            animator.SetBool(IsGroundedHash, palm != null);
            animator.SetFloat(SpeedHash, 0f);
        }
    }

    private bool returningToTown;

    private void LateUpdate()
    {
        if (!heldGiant)
        {
            if (!ReferenceEquals(heldGiant, null)) ReleaseGiant(false);
            else if (!isHanging && characterController && characterController.isGrounded && animator)
                RunStance.Apply(animator,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.94f,animator.GetFloat(SpeedHash))));
            return;
        }
        if (!heldGiant.gameObject.activeInHierarchy)
        {
            ReleaseGiant(false);
            return;
        }

        if (palm)
        {
            transform.position = palm.position + heldGiant.transform.up * 0.14f;
            transform.rotation = heldGiant.transform.rotation;
            return;
        }

        if (animator) animator.SetFloat(HangDirectionHash, HasControl ? moveInput.x : 0f);
        if (HasControl)
        {
            climbAngle += moveInput.x * (1.9f * Time.deltaTime);
            climbY = Mathf.Clamp(climbY + moveInput.y * (1.1f * Time.deltaTime),
                -giantBody.height * 0.35f, giantBody.height * 0.61f);
        }
        Vector3 outward = new Vector3(Mathf.Sin(climbAngle), 0f, Mathf.Cos(climbAngle));
        Transform giant = heldGiant.transform;
        transform.position = giant.TransformPoint(giantBody.center + Vector3.up * climbY + outward * (giantBody.radius + 0.28f));
        transform.rotation = Quaternion.LookRotation(-giant.TransformDirection(outward), giant.up);
    }

    private void ReleaseGiant(bool jump)
    {
        Vector3 away = -transform.forward;
        if (heldGiant && palm)
            away = heldGiant.transform.right;
        heldGiant = null;
        giantBody = null;
        palm = null;
        transform.position += away * 0.5f;
        characterController.enabled = true;
        if (animator) animator.SetBool(IsHangingHash, false);
        verticalVelocity = jump ? 3f : -0.5f;
        PlayAction(jump?GroundJump:Animator.StringToHash("Base Layer.Falling_Loop"));
        planarVelocity = jump ? away * 2.5f : Vector3.zero;
        ledgeRegrabTimer = ledgeRegrabDelay;
    }

    public void Follow(Vector3 direction,bool run)
    {
        if (HasControl) return;
        moveInput=new Vector2(direction.x,direction.z);
        sprinting=run;
    }

    public void SetControlled(bool active)
    {
        if (HasControl == active) return;
        HasControl = active;
        if (active) return;

        moveInput = Vector2.zero;
        planarVelocity = Vector3.zero;
        bufferedJump = coyoteRemaining = 0f;
        sprinting = false;
        isHanging = isJumpingFromWall = false;
        wallJumpTimer = 0f;
    }

    public void QueueJump()
    {
        if (!HasControl) return;
        if (isHanging) JumpFromWall();
        else bufferedJump = Mathf.Max(.001f, jumpBuffer);
    }

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedForce = -2f;

    [Header("Simple Ledge Detection")]
    [SerializeField] private Transform ledgeWallCheck;
    [SerializeField] private LayerMask ledgeLayer;

    [Tooltip("Radius of the sphere used to detect objects on the Ledge layer.")]
    [SerializeField] private float wallCheckDistance = 0.55f;

    [Header("Wall Jump")]
    [SerializeField] private float wallJumpUpForce = 5f;
    [SerializeField] private float wallJumpBackForce = 3f;
    [SerializeField] private float wallJumpControlDelay = 0.25f;

    [Tooltip("Time before Hogarth can grab the same wall again after jumping.")]
    [SerializeField] private float ledgeRegrabDelay = 0.5f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private float animationDampTime = 0.12f;

    [Header("Debug")]
    [SerializeField] private bool showInputDebug = true;
    [SerializeField] private bool drawLedgeDebug = true;

    private CharacterController characterController;

    private Vector2 moveInput;
    private float verticalVelocity;

    private bool isHanging;
    private bool isJumpingFromWall;

    private Vector3 wallJumpHorizontalVelocity;
    private float wallJumpTimer;
    private float ledgeRegrabTimer;

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int IsGroundedHash =
        Animator.StringToHash("IsGrounded");

    private static readonly int IsHangingHash =
        Animator.StringToHash("IsHanging");

    private static readonly int HangDirectionHash =
        Animator.StringToHash("HangDirection");

    private static readonly int JumpFromWallHash =
        Animator.StringToHash("JumpFromWall");

    private void Awake()
    {
        explorerOutfit=GetComponent<CharacterOutfits>();
        characterController = GetComponent<CharacterController>();
        var input = GetComponent<PlayerInput>().actions;
        interactInput = input.FindAction("Player/Interact", true).Clone();
        movementInput = input.FindAction("Player/Move", true).Clone();
        jumpInput = input.FindAction("Player/Jump", true).Clone();
        sprintInput = input.FindAction("Player/Sprint", true).Clone();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError(
                "No Animator was found on Hogarth_Player or its children.",
                this
            );
        }

        if (ledgeWallCheck == null)
        {
            Debug.LogWarning(
                "LedgeWallCheck has not been assigned.",
                this
            );
        }
    }

    private void OnEnable()
    {
        interactInput?.Enable();
        movementInput?.Enable();
        jumpInput?.Enable();
        sprintInput?.Enable();
    }

    private void OnDestroy()
    {
        interactInput?.Dispose();
        movementInput?.Dispose();
        jumpInput?.Dispose();
        sprintInput?.Dispose();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (HasControl)
        {
            Vector2 intent = movementInput.ReadValue<Vector2>();
            Keyboard keyboard = Keyboard.current;
            if (intent.sqrMagnitude < 0.001f && keyboard != null)
            {
                float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                intent = new Vector2(x, y);
            }
            moveInput = Vector2.ClampMagnitude(intent, 1f);
            sprinting = sprintInput.IsPressed() || Keyboard.current?.leftShiftKey.isPressed == true;
            if (interactInput.WasPressedThisFrame() || Keyboard.current?.eKey.wasPressedThisFrame == true) Interact();
            if (jumpInput.WasPressedThisFrame())
            {
                if (heldGiant) ReleaseGiant(true);
                else QueueJump();
            }
        }
        if (characterController == null || !characterController.enabled) return;
        UpdateTimers();

        if (isHanging)
        {
            UpdateHanging();
            UpdateAnimator();
            return;
        }

        if (HasControl && !characterController.isGrounded && verticalVelocity <= 0f) CheckForLedge();
        MoveCharacter();
        UpdateActions();
        UpdateAnimator();
    }

    private void UpdateActions()
    {
        if(!animator || !animator.isInitialized || isHanging || heldGiant || (TryGetComponent<SwimMotion>(out var swim) && swim.Swimming))
        {
            airTime=0;
            return;
        }
        bool running=sprinting && moveInput.sqrMagnitude>.25f;
        var state=animator.GetCurrentAnimatorStateInfo(0);
        if(!characterController.isGrounded)
        {
            float before=airTime;
            airTime+=Time.deltaTime;
            if(before<.12f && airTime>=.12f && verticalVelocity<0 && !isJumpingFromWall && !state.IsName("Ground Jump") && !state.IsName("Jump From Wall"))
                PlayAction(Animator.StringToHash("Base Layer.Falling_Loop"));
        }
        else
        {
            if(airTime>.14f && verticalVelocity< -10f)
                PlayAction(Animator.StringToHash("Base Layer.Hard Landing"));
            else if(airTime>.12f && verticalVelocity<=0)
                LandSoftly(animator);
            else if(running && !startedSprint && state.IsName("Happy Idle") && verticalVelocity<=0)
                PlayAction(Animator.StringToHash("Base Layer.Sprint Start"));
            else if(moveInput.sqrMagnitude>.04f && state.IsName("Scrap Pickup") && !animator.IsInTransition(0))
                PlayAction(Animator.StringToHash("Base Layer.Standar Walk"));
            airTime=0;
        }
        startedSprint=running;
    }

    private void UpdateTimers()
    {
        if (ledgeRegrabTimer > 0f)
        {
            ledgeRegrabTimer -= Time.deltaTime;
        }
    }

    CharacterOutfits explorerOutfit;
    private void MoveCharacter()
    {
        Vector3 direction = new Vector3(
            moveInput.x,
            0f,
            moveInput.y
        );

        if (!movementCamera && Camera.main) movementCamera = Camera.main.transform;
        if (HasControl && movementCamera) direction = Quaternion.Euler(0f, movementCamera.eulerAngles.y, 0f) * direction;
        if (RockwellCoastalScenery.ReturnToTown(transform, movementCamera, ref returningToTown, ref direction))
        {
            isJumpingFromWall = false;
            planarVelocity = direction * walkSpeed;
        }

        float inputMagnitude =
            Mathf.Clamp01(direction.magnitude);

        bool canUseMovementInput =
            !isJumpingFromWall ||
            wallJumpTimer <= 0f;

        if (!canUseMovementInput)
        {
            direction = Vector3.zero;
            inputMagnitude = 0f;
        }

        bool isMoving = inputMagnitude > 0.01f;

        bool aim=explorerOutfit && explorerOutfit.ExplorerAiming && movementCamera;
        if (isMoving || aim)
        {
            direction.Normalize();

            Quaternion targetRotation =
                Quaternion.LookRotation(
                    aim ? Quaternion.Euler(0,movementCamera.eulerAngles.y,0)*Vector3.forward : direction,
                    Vector3.up
                );

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        float dt = Time.deltaTime;
        if (characterController.isGrounded && verticalVelocity <= 0f) coyoteRemaining = coyoteTime;
        else coyoteRemaining = Mathf.Max(0f, coyoteRemaining - dt);
        UpdateGravity();
        if (bufferedJump > 0f && (coyoteRemaining > 0f || (characterController.isGrounded && verticalVelocity <= 0f)))
        {
            verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
            TakeOff(animator);
            airTime=0;
            bufferedJump = 0f;
            coyoteRemaining = 0f;
        }
        bufferedJump = Mathf.Max(0f, bufferedJump - dt);

        Vector3 horizontalVelocity;

        if (isJumpingFromWall && wallJumpTimer > 0f)
        {
            wallJumpTimer -= Time.deltaTime;
            horizontalVelocity = wallJumpHorizontalVelocity;
        }
        else
        {
            isJumpingFromWall = false;

            bool running = sprinting;
            Vector3 desired = direction * (running ? runSpeed : walkSpeed) * inputMagnitude;
            float blend = characterController.isGrounded ? 1f : airControl;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired,
                (isMoving ? acceleration : deceleration) * blend * dt);
            horizontalVelocity = planarVelocity;
        }

        SwimMotion.Apply(characterController,animator,false,ref horizontalVelocity,ref verticalVelocity);
        Vector3 velocity =
            horizontalVelocity +
            Vector3.up * verticalVelocity;

        characterController.Move(
            velocity * Time.deltaTime
        );
    }

    private void UpdateGravity()
    {
        if (
            characterController.isGrounded &&
            verticalVelocity < 0f
        )
        {
            verticalVelocity = groundedForce;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void CheckForLedge()
    {
        if (isHanging)
        {
            return;
        }

        if (isJumpingFromWall)
        {
            return;
        }

        if (ledgeRegrabTimer > 0f)
        {
            return;
        }

        if (ledgeWallCheck == null)
        {
            return;
        }

        bool touchedLedge = Physics.CheckSphere(
            ledgeWallCheck.position,
            wallCheckDistance,
            ledgeLayer,
            QueryTriggerInteraction.Ignore
        );

        if (touchedLedge)
        {
            EnterSimpleHangingState();
        }
    }

    private void EnterSimpleHangingState()
    {
        isHanging = true;
        isJumpingFromWall = false;

        verticalVelocity = 0f;
        moveInput = Vector2.zero;

        wallJumpTimer = 0f;
        wallJumpHorizontalVelocity = Vector3.zero;

        if (animator && animator.isActiveAndEnabled && animator.isInitialized && animator.runtimeAnimatorController)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetFloat(HangDirectionHash, 0f);
            animator.SetBool(IsHangingHash, true);
        }

        if (showInputDebug)
        {
            Debug.Log(
                "[HOGARTH] Simple ledge detected. Hanging activated.",
                this
            );
        }
    }

    private void UpdateHanging()
    {
        verticalVelocity = 0f;

        if (animator != null)
        {
            animator.SetFloat(
                HangDirectionHash,
                moveInput.x
            );
        }
    }

    private void JumpFromWall()
    {
        isHanging = false;
        isJumpingFromWall = true;

        wallJumpTimer = wallJumpControlDelay;
        ledgeRegrabTimer = ledgeRegrabDelay;

        wallJumpHorizontalVelocity =
            -transform.forward * wallJumpBackForce;

        verticalVelocity = wallJumpUpForce;

        if (animator != null)
        {
            animator.SetBool(IsHangingHash, false);
            animator.SetFloat(HangDirectionHash, 0f);
            animator.SetTrigger(JumpFromWallHash);
        }

        if (showInputDebug)
        {
            Debug.Log(
                "[HOGARTH] Jumped from wall.",
                this
            );
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(
            IsGroundedHash,
            characterController.isGrounded
        );

        animator.SetBool(
            IsHangingHash,
            isHanging
        );

        if (isHanging || isJumpingFromWall)
        {
            animator.SetFloat(SpeedHash, 0f);
            return;
        }

        float targetSpeed =
            moveInput.sqrMagnitude > 0.01f
                ? Mathf.Clamp01(moveInput.magnitude) * (sprinting ? 1f : .5f)
                : 0f;

        // Median planted-foot speed at the authored 1x blend-tree rate.
        float strideSpeed = 5.89f * animator.humanScale * transform.lossyScale.y;
        float pace = planarVelocity.magnitude;
        float runningWeight = Mathf.InverseLerp(.5f,1f,animator.GetFloat(SpeedHash));
        animator.SetFloat("StrideRate",Mathf.Lerp(.90f,Mathf.Clamp(pace/Mathf.Max(.1f,strideSpeed),.15f,2),runningWeight));

        if (targetSpeed <= 0f)
        {
            animator.SetFloat(SpeedHash, 0f);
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
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawLedgeDebug)
        {
            return;
        }

        if (ledgeWallCheck == null)
        {
            return;
        }

        Gizmos.DrawWireSphere(
            ledgeWallCheck.position,
            wallCheckDistance
        );
    }

    private void OnDisable()
    {
        interactInput?.Disable();
        movementInput?.Disable();
        jumpInput?.Disable();
        sprintInput?.Disable();
        ResetInputState();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            ResetInputState();
        }
    }

    private void ResetInputState()
    {
        moveInput = Vector2.zero; planarVelocity = Vector3.zero; bufferedJump = coyoteRemaining = 0f; sprinting = false;
        verticalVelocity = 0f;

        isHanging = false;
        isJumpingFromWall = false;

        wallJumpTimer = 0f;
        ledgeRegrabTimer = 0f;
        wallJumpHorizontalVelocity = Vector3.zero;

        if (animator && animator.isActiveAndEnabled && animator.isInitialized && animator.runtimeAnimatorController)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetFloat(HangDirectionHash, 0f);

            animator.SetBool(
                IsGroundedHash,
                false
            );

            animator.SetBool(
                IsHangingHash,
                false
            );

            animator.ResetTrigger(
                JumpFromWallHash
            );
        }
    }
}
