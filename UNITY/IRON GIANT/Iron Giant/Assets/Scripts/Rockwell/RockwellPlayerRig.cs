using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Binds the existing player controllers and orbit cameras to the prototype's active role.</summary>
public sealed class RockwellPlayerRig : MonoBehaviour
{
    [SerializeField] private GameObject normal;
    [SerializeField] private GameObject war;
    [SerializeField] private GameObject hogarth;
    [SerializeField] private ThirdPersonCamera giantOrbit;
    [SerializeField] private ThirdPersonCamera smallOrbit;
    [SerializeField] private Transform hogarthTarget;
    [SerializeField] private Transform recoveryPivot;
    [SerializeField] private bool startAsHogarth;
    private Transform followedPart;
    private InputAction switchCharacter;
    private bool locked;
    private bool recovery;
    private bool cinematic;
    public GameObject Giant { get; private set; }
    public bool IsCinematic => cinematic;
    public bool IsWar => Giant == war;
    public bool IsHogarth { get; private set; }

    private void Start()
    {
        Giant = UpgradeManager.Instance && UpgradeManager.Instance.CurrentVariant == UpgradeManager.GiantVariant.LeftArmWar ? war : normal;
        normal.SetActive(Giant == normal);
        war.SetActive(Giant == war);
        SetCharacter(startAsHogarth);
        var actions = hogarth.GetComponent<PlayerInput>().actions;
        switchCharacter = actions.FindAction("Player/SwitchCharacter", true).Clone();
        switchCharacter.Enable();
    }

    private void Update()
    {
        if (!locked && !cinematic && switchCharacter?.WasPressedThisFrame() == true)
            SetCharacter(!IsHogarth);
    }

    private void OnDestroy() => switchCharacter?.Dispose();

    private void LateUpdate()
    {
        if (recovery && followedPart)
            recoveryPivot.position = followedPart.position;
    }

    public void SetCharacter(bool useHogarth)
    {
        if (locked || cinematic || !Giant) return;
        IsHogarth = useHogarth;
        SetInput(useHogarth ? Giant : hogarth, false);
        SetInput(useHogarth ? hogarth : Giant, true);
        var eyes = Giant.GetComponentInChildren<IronGiantEyeBeam>(true);
        if (eyes) eyes.enabled = !useHogarth;
        giantOrbit.enabled = !useHogarth;
        smallOrbit.enabled = useHogarth;
        if (useHogarth) smallOrbit.SetTarget(hogarthTarget);
        else giantOrbit.SetTarget(Giant.transform.Find("CameraTarget") ?? Giant.transform);
    }

    public void SuspendForRecovery()
    {
        IsHogarth = false;
        locked = true;
        SetInput(Giant, false);
        SetInput(hogarth, false);
        Giant.GetComponent<IronGiantMovement>().enabled = false;
        var eyes = Giant.GetComponentInChildren<IronGiantEyeBeam>(true);
        if (eyes) eyes.enabled = false;
        HideGiant();
    }

    public void HideGiant() => Giant.SetActive(false);

    public void FollowPart(Transform part)
    {
        recovery = true;
        followedPart = part;
        recoveryPivot.position = part.position;
        giantOrbit.enabled = false;
        smallOrbit.enabled = true;
        smallOrbit.SetTarget(recoveryPivot);
    }

    public void RestoreGiant(Vector3 point)
    {
        recovery = false;
        followedPart = null;
        Giant.transform.SetPositionAndRotation(point + Vector3.up * .95f, Quaternion.identity);
        Giant.SetActive(true);
        Giant.GetComponent<IronGiantMovement>().enabled = true;
        locked = false;
        SetCharacter(false);
    }

    public bool BeginCinematic()
    {
        if (!Giant || locked || cinematic) return false;
        cinematic = true;
        var eyes = Giant.GetComponentInChildren<IronGiantEyeBeam>(true);
        if (eyes) eyes.enabled = false;
        SetInput(Giant, false);
        SetInput(hogarth, false);
        hogarth.GetComponent<HogarthMovement>().enabled = false;
        Giant.GetComponent<IronGiantMovement>().enabled = false;
        giantOrbit.enabled = smallOrbit.enabled = false;
        return true;
    }

    public void EndCinematic()
    {
        if (!cinematic) return;
        cinematic = false;
        Giant.GetComponent<IronGiantMovement>().enabled = true;
        hogarth.GetComponent<HogarthMovement>().enabled = true;
        SetCharacter(IsHogarth);
    }

    private static void SetInput(GameObject actor, bool active)
    {
        if (!actor) return;
        bool isGiant = actor.TryGetComponent(out IronGiantMovement giantMovement);
        if (isGiant)
        {
            giantMovement.enabled = true;
            giantMovement.SetControlled(active);
        }
        bool isHogarth = actor.TryGetComponent(out HogarthMovement hogarthMovement);
        if (isHogarth)
        {
            hogarthMovement.enabled = true;
            hogarthMovement.SetControlled(active);
        }
        if (actor.TryGetComponent(out CharacterController controller)) controller.enabled = active || isHogarth || isGiant;
        if (actor.TryGetComponent(out PlayerInput input)) input.enabled = active;
    }
}
