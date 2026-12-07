using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class CasaDesktopController : MonoBehaviour
{
    [SerializeField] private XROrigin rig;
    [SerializeField] private Transform puzzleControls;
    [SerializeField, Min(1)] private float defaultWalkSpeed = 14f;
    [SerializeField, Min(1)] private float interactionReach = 3.5f;
    public float DefaultWalkSpeed => defaultWalkSpeed;
    public float WalkSpeed { get; set; }
    public float LookSensitivity { get; set; } = 0.13f;
    public float SprintMultiplier { get; set; } = 1.5f;
    public float SprintDuration { get; set; } = 4f;
    public float RecoverySeconds { get; set; } = 4f;
    public float Stamina { get; private set; } = 1f;
    public bool Sprinting { get; private set; }
    public bool CanMove { get; set; }
    public const string BindingsKey = "CasaVR.DesktopInput.v1";

    private CharacterController body;
    private InputActionMap actions;
    private InputAction move, look, interact, sprint;
    private float pitch, verticalSpeed;
    private bool exhausted;
    private InputActionRebindingExtensions.RebindingOperation rebinding;

    private void Awake()
    {
        body = rig.GetComponent<CharacterController>();
        WalkSpeed = defaultWalkSpeed;
        actions = new InputActionMap("Casa escritorio");
        move = actions.AddAction("Mover", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        look = actions.AddAction("Mirar", InputActionType.Value, "<Mouse>/delta");
        interact = actions.AddAction("Interactuar", InputActionType.Button, "<Mouse>/leftButton");
        sprint = actions.AddAction("Esprintar", InputActionType.Button, "<Keyboard>/leftShift");
        string saved = PlayerPrefs.GetString(BindingsKey);
        if (!string.IsNullOrEmpty(saved))
        {
            try { actions.LoadBindingOverridesFromJson(saved); }
            catch (System.Exception) { actions.RemoveAllBindingOverrides(); }
        }
    }

    private void OnDestroy()
    {
        rebinding?.Dispose();
        actions?.Disable();
    }

    public void SetDesktop(bool active)
    {
        if (active) actions.Enable();
        else actions.Disable();
        CanMove = false;
        pitch = 0;
        verticalSpeed = 0;
        exhausted = false;
        Stamina = 1;
    }

    public string SprintBinding => sprint.GetBindingDisplayString();
    public string InteractionBinding => interact.GetBindingDisplayString();

    public void Rebind(bool sprintBinding, System.Action finished)
    {
        if (rebinding != null) return;
        var action = sprintBinding ? sprint : interact;
        action.Disable();
        rebinding = action.PerformInteractiveRebinding(0)
            .WithControlsExcluding("<Mouse>/position")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(operation => EndRebind(operation, action, finished, true))
            .OnCancel(operation => EndRebind(operation, action, finished, false));
        if (sprintBinding) rebinding.WithControlsHavingToMatchPath("<Keyboard>");
        rebinding.Start();
    }

    private void EndRebind(InputActionRebindingExtensions.RebindingOperation operation,
        InputAction action, System.Action finished, bool save)
    {
        operation.Dispose();
        rebinding = null;
        if (save)
        {
            PlayerPrefs.SetString(BindingsKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
        action.Enable();
        finished?.Invoke();
    }

    public bool Rebinding => rebinding != null;

    private void Update()
    {
        Sprinting = false;
        if (!CanMove || !actions.enabled) return;

        Vector2 motion = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        Vector2 aim = look.ReadValue<Vector2>() * LookSensitivity;
        rig.transform.Rotate(0, aim.x, 0);
        pitch = Mathf.Clamp(pitch - aim.y, -85f, 85f);
        rig.Camera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

        bool requested = sprint.IsPressed();
        if (!requested && Stamina >= .3f) exhausted = false;
        Sprinting = requested && !exhausted && Stamina > 0 && motion.sqrMagnitude > .01f;
        float dt = Time.deltaTime;
        Stamina = Mathf.Clamp01(Stamina + dt * (Sprinting ? -1f / SprintDuration : 1f / RecoverySeconds));
        if (Stamina <= 0) exhausted = true;

        if (body.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;
        verticalSpeed += Physics.gravity.y * dt;
        float speed = WalkSpeed * (Sprinting ? SprintMultiplier : 1f);
        Vector3 velocity = rig.transform.TransformDirection(new Vector3(motion.x * speed, 0, motion.y * speed));
        velocity.y = verticalSpeed;
        body.Move(velocity * dt);

        if (interact.WasPressedThisFrame())
            TryInteract();
    }

    public bool TryInteract()
    {
        if (!CanMove) return false;
        Transform head = rig.Camera.transform;
        var hits = Physics.RaycastAll(head.position, head.forward, interactionReach,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(rig.transform)) continue;
            var target = hit.collider.GetComponentInParent<XRSimpleInteractable>();
            if (!target || !target.transform.IsChildOf(puzzleControls) || !target.isActiveAndEnabled)
                return false;
            target.selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs
            {
                interactableObject = target
            });
            return true;
        }

        return false;
    }
}