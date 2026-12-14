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
    [SerializeField] private TerrainCollider spawnGround;
    private Transform followedPart;
    private InputAction switchCharacter;
    private bool locked;
    private bool recovery;
    private bool cinematic;
    private bool pendingSwitch;
    public GameObject Giant { get; private set; }
    public GameObject Hogarth => hogarth;
    public bool IsCinematic => cinematic;
    public bool IsWar => Giant == war;
    public bool IsHogarth { get; private set; }

    public void Dress(UpgradeManager.Outfit item,bool wear)
    {
        if(item==UpgradeManager.Outfit.Explorer)hogarth.GetComponent<CharacterOutfits>()?.Select(wear?1:0);
        else
        {
            normal.GetComponent<CharacterOutfits>()?.Select(wear?1:0);
            war.GetComponent<CharacterOutfits>()?.Select(wear?1:0);
        }
    }

    private void Start()
    {
        if(!SeaPrologue.Active && !ForestChapter.Active) GameSlots.Checkpoint(GameSlots.Chapter.Rockwell);
        Giant = UpgradeManager.Equipped == UpgradeManager.GiantVariant.Normal ? normal : war;
        PlayerVariantLoader.MatchBaseRig(normal.transform, war.transform);
        giantOrbit.SetGiantHeight(GiantAppearance.Shared.height);
        CharacterOutfits.BindUpgradedGiant(normal, war);
        normal.SetActive(Giant == normal);
        war.SetActive(Giant == war);
        // An already active rig may have received OnEnable before the inventory was bound.
        if(Giant==war)war.GetComponent<IronGiantCannon>()?.RefreshArmor();
        if(UpgradeManager.Instance && !SeaPrologue.Active && StoryArchive.Replay==null){
            if(UpgradeManager.Instance.Wearing(UpgradeManager.Outfit.Cape))
            {
                normal.GetComponent<CharacterOutfits>()?.Select(1);
                war.GetComponent<CharacterOutfits>()?.Select(1);
            }
            if(UpgradeManager.Instance.Wearing(UpgradeManager.Outfit.Explorer))hogarth.GetComponent<CharacterOutfits>()?.Select(1);
        }
        // The visual origin is at the soles. The Rockwell capsule is centred on the actor.
        var visual = hogarth.transform.Find("Hogarth_Visual");
        if (visual && hogarth.TryGetComponent(out CharacterController capsule))
        {
            var local = visual.localPosition;
            local.y = capsule.center.y - capsule.height * .5f;
            visual.localPosition = local;
        }
        GroundActorSpawn(hogarth);
        hogarth.AddComponent<ComicThought>().Bind(this);
        GroundActorSpawn(Giant);
        Giant.AddComponent<GiantVehicleThrow>();
        bool fromWorkshop = DeanShopUI.ConsumeGiantReturn(gameObject.scene.name);
        SetCharacter(startAsHogarth && !fromWorkshop);
        var actions = hogarth.GetComponent<PlayerInput>().actions;
        switchCharacter = actions.FindAction("Player/SwitchCharacter", true).Clone();
        switchCharacter.Enable();
    }

    private void GroundActorSpawn(GameObject actor)
    {
        if (!spawnGround && Terrain.activeTerrain)spawnGround=Terrain.activeTerrain.GetComponent<TerrainCollider>();
        if (!spawnGround || !actor.TryGetComponent(out CharacterController controller)) return;
        Vector3 position = actor.transform.position;
        var ray = new Ray(new Vector3(position.x, spawnGround.bounds.max.y + 2f, position.z), Vector3.down);
        if (!spawnGround.Raycast(ray,out RaycastHit hit,spawnGround.bounds.size.y+4f))
        {
            ray.origin = position+Vector3.up*3f;
            if (!Physics.Raycast(ray,out hit,12f,1<<spawnGround.gameObject.layer,QueryTriggerInteraction.Ignore))
                return;
        }
        float feetOffset = actor.transform.TransformVector(controller.center - Vector3.up * (controller.height * .5f)).y;
        bool enabled = controller.enabled;
        controller.enabled = false;
        position.y = hit.point.y - feetOffset + Mathf.Min(.028f,controller.skinWidth*.3f);
        actor.transform.position = position;
        controller.enabled = enabled;
        if(actor.TryGetComponent<IronGiantMovement>(out var movement))movement.ResetFall();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || locked || switchCharacter?.WasPressedThisFrame() != true) return;
        if (cinematic) pendingSwitch = !pendingSwitch;
        else SetCharacter(!IsHogarth);
    }

    private void OnDestroy() => switchCharacter?.Dispose();

    private void LateUpdate()
    {
        // The tall rig has a pivot above its soles. Recover only after an actual terrain crossing.
        if(!recovery && !cinematic && Giant && Giant.activeInHierarchy && spawnGround &&
            Giant.TryGetComponent<CharacterController>(out var cc) && cc.enabled && !cc.isGrounded)
        {
            var p=Giant.transform.position;
            if(!RockwellCoastalScenery.WaterAt(p,out _) &&
                spawnGround.Raycast(new Ray(new Vector3(p.x,spawnGround.bounds.max.y+2,p.z),Vector3.down),
                    out var floor,spawnGround.bounds.size.y+4) && cc.bounds.min.y<floor.point.y-1f)
                GroundActorSpawn(Giant);
        }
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
        Giant.transform.SetPositionAndRotation(point, Quaternion.identity);
        Giant.SetActive(true);
        GroundActorSpawn(Giant);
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
        SetCharacter(pendingSwitch ? !IsHogarth : IsHogarth);
        pendingSwitch = false;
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
        if (actor.TryGetComponent(out CharacterController controller)) controller.enabled = (active || isHogarth || isGiant) && (!isHogarth || !hogarthMovement.IsAttached);
        if (actor.TryGetComponent(out PlayerInput input)) input.enabled = active;
    }
}
