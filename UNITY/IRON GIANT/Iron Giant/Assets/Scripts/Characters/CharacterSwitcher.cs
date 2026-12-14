using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterSwitcher : MonoBehaviour
{
    [Header("Characters")]
    [SerializeField] private GameObject ironGiant;
    [SerializeField] private GameObject hogarth;

    [Header("HUD")]
    [SerializeField] private GameObject giantPortrait;
    [SerializeField] private GameObject hogarthPortrait;
    [SerializeField] private GameObject giantHealthBar;
    [SerializeField] private GameObject hogarthHealthBar;

    [Header("Giant Abilities")]
    [SerializeField] private IronGiantEyeBeam giantEyeBeam;

    [Header("Lock On UI")]
    [SerializeField] private LockOnIndicatorUI lockOnIndicatorUI;

    private bool controllingGiant = true;
    private InputAction switchAction;
    private int lastSwitchFrame = -1;

    private PlayerInput giantPlayerInput;
    private PlayerInput hogarthPlayerInput;

    private CharacterLockOn giantLockOn;
    private CharacterLockOn hogarthLockOn;

    [Header("Camera")]
    [SerializeField] private ThirdPersonCamera thirdPersonCamera;
    [SerializeField] private Transform giantCameraTarget;
    [SerializeField] private Transform hogarthCameraTarget;

    private void Update()
    {
        if (switchAction?.WasPressedThisFrame() == true)
            SwitchCharacter();
    }



    private void Awake()
    {
        giantPlayerInput = ironGiant.GetComponent<PlayerInput>();
        hogarthPlayerInput = hogarth.GetComponent<PlayerInput>();

        giantLockOn = ironGiant.GetComponent<CharacterLockOn>();
        hogarthLockOn = hogarth.GetComponent<CharacterLockOn>();
        switchAction = hogarthPlayerInput.actions.FindAction("Player/SwitchCharacter", true).Clone();
        switchAction.Enable();
    }

    private void OnDestroy() => switchAction?.Dispose();

    private void Start()
    {
        SetActiveCharacter(true);
    }

    internal void BindGiantVariant(GameObject normal, GameObject selected)
    {
        if (ironGiant != normal || selected == normal) return;

        giantPlayerInput.enabled = false;
        ironGiant = selected;
        giantPlayerInput = selected.GetComponent<PlayerInput>();
        giantLockOn = selected.GetComponent<CharacterLockOn>();
        giantEyeBeam = selected.GetComponentInChildren<IronGiantEyeBeam>(true);
        giantCameraTarget = selected.transform.Find("CameraTarget") ?? selected.transform;
    }

    public void SwitchCharacter()
    {
        if (lastSwitchFrame == Time.frameCount) return;
        lastSwitchFrame = Time.frameCount;
        controllingGiant = !controllingGiant;
        SetActiveCharacter(controllingGiant);
    }

    private void SetActiveCharacter(bool useGiant)
    {
        SetControl(useGiant ? hogarthPlayerInput : giantPlayerInput, false);
        SetControl(useGiant ? giantPlayerInput : hogarthPlayerInput, true);

        giantLockOn.ClearTarget();
        hogarthLockOn.ClearTarget();

        giantPortrait.SetActive(useGiant);
        StyleHUD(useGiant ? giantPortrait : hogarthPortrait,
            useGiant ? new Color32(255, 174, 74, 255) : new Color32(116, 225, 246, 255));
        giantHealthBar.SetActive(useGiant);

        hogarthPortrait.SetActive(!useGiant);
        hogarthHealthBar.SetActive(!useGiant);

        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.SetTarget(
                useGiant ? giantCameraTarget : hogarthCameraTarget
            );
        }

        if (lockOnIndicatorUI != null)
        {
            lockOnIndicatorUI.SetCharacterLockOn(
                useGiant ? giantLockOn : hogarthLockOn
            );
        }
    }

    private static void StyleHUD(GameObject portrait, Color accent)
    {
        if (!portrait.TryGetComponent(out UnityEngine.UI.Graphic image)) return;
        var outline = portrait.GetComponent<UnityEngine.UI.Outline>() ?? portrait.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(3f, -3f);
    }

    private static void SetControl(PlayerInput input, bool active)
    {
        bool isHogarth = input.TryGetComponent(out HogarthMovement hogarthMovement);
        if (isHogarth)
        {
            hogarthMovement.enabled = true;
            hogarthMovement.SetControlled(active);
        }
        bool isGiant = input.TryGetComponent(out IronGiantMovement giantMovement);
        if (isGiant)
        {
            giantMovement.enabled = true;
            giantMovement.SetControlled(active);
        }
        if (input.TryGetComponent(out CharacterController controller)) controller.enabled = (active || isHogarth || isGiant) && (!isHogarth || !hogarthMovement.IsAttached);
        if (input.TryGetComponent(out Animator animator)) animator.enabled = true;
        input.enabled = active;
    }
}
