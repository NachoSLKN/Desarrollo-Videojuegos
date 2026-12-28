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
    public ThirdPersonCamera ChildOrbit => smallOrbit;
    public GameObject Hogarth => hogarth;
    public bool IsCinematic => cinematic;
    public bool IsWar => Giant == war;
    public bool FirstPerson { get; set; }
    public bool BodyViewActive => FirstPerson && !locked && !cinematic && !recovery;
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

#if UNITY_EDITOR
    // OnEnable runs again after a domain reload, unlike Start.
    void OnEnable(){if(Application.isPlaying)UpgradeManager.BeginTrial(this);}
#endif
    private void Start()
    {
        if(!SeaPrologue.Active && !ForestChapter.Active) GameSlots.Checkpoint(GameSlots.Chapter.Rockwell);
        Giant = UpgradeManager.TestingGear || (UpgradeManager.Instance && UpgradeManager.Instance.Purchased!=UpgradeManager.GiantVariant.Normal) ? war : normal;
        PlayerVariantLoader.MatchBaseRig(normal.transform, war.transform);
        if(Giant==normal)normal.AddComponent<ArmorTryOn>().Bind(war,this);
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
        bool arrived=ForestChapter.WaitingAtDean && !ForestChapter.Active && !SeaPrologue.Active && StoryArchive.Replay==null;
        if(arrived)
        {
            ForestChapter.TakeArrival(this);
            PartnerStays=true;
        }
        GroundActorSpawn(Giant);
        deanGate=FindFirstObjectByType<JunkyardEntrance>()?.transform;
        Giant.AddComponent<GiantVehicleThrow>();
        bool fromWorkshop = DeanShopUI.ConsumeGiantReturn(gameObject.scene.name);
        giantOrbit.BindBody(this,Giant);
        smallOrbit.BindBody(this,hogarth);
        SetCharacter(arrived || (startAsHogarth && !fromWorkshop));
        var actions = hogarth.GetComponent<PlayerInput>().actions;
        switchCharacter = actions.FindAction("Player/SwitchCharacter", true).Clone();
        switchCharacter.Enable();
        gameObject.AddComponent<LoadoutWheel>().Bind(this);
        if(fromWorkshop && DeanShopUI.TakeReveal() is DeanShopUI.Offer upgrade)
            StartCoroutine(ShowUpgrade(upgrade));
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

    readonly System.Collections.Generic.List<Vector3> trail = new();
    bool following, lastLeader;
    System.Collections.IEnumerator ShowUpgrade(DeanShopUI.Offer offer)
    {
        var camera=Camera.main;
        if(!camera || !BeginCinematic())yield break;
        bool explorer=offer==DeanShopUI.Offer.Explorer;
        var actor=explorer?hogarth:Giant;
        var motion=actor.GetComponent<ArmorDeployment>();
        var siege=actor.GetComponent<SiegeArmor>();
        var before=camera.transform.position;
        var rotation=camera.transform.rotation;
        var fov=camera.fieldOfView;
        bool first=FirstPerson;
        FirstPerson=false;
        var ui=FindFirstObjectByType<ChapterPresentation>();
        var overlay=ui?ui.Overlay:null;
        bool shown=overlay && overlay.enabled;
        if(overlay)overlay.enabled=false;
        var cc=actor.GetComponent<CharacterController>();
        float height=cc.height*actor.transform.lossyScale.y;
        var foot=actor.transform.TransformPoint(cc.center)-Vector3.up*(height*.5f);
        var forward=Vector3.ProjectOnPlane(actor.transform.forward,Vector3.up).normalized;
        if(offer==DeanShopUI.Offer.Cape)forward=-forward;
        bool legs=(DeanShopUI.PartsFor(offer)&UpgradeManager.GiantVariant.Legs)!=0;
        bool laser=offer==DeanShopUI.Offer.EyeLaser;
        float duration=motion?2.95f:1.75f;
        var previous=DeanShopUI.ArrivalParts;
        void Deploy(float progress){
            if(motion)motion.Sample(progress,previous);
            if(siege && UpgradeManager.Equipped==UpgradeManager.GiantVariant.FullArmor)
                siege.Sample(previous==UpgradeManager.GiantVariant.FullArmor?1:progress);
        }
        try{
            Deploy(0);
            while(SceneTransition.IsLoading)yield return null;
            // Keep the entire mechanism in view at the end of the camera move.
            for(float t=0;t<duration;t+=Time.deltaTime){
                if(t>.25f && (Keyboard.current?.spaceKey.wasPressedThisFrame==true || Gamepad.current?.buttonSouth.wasPressedThisFrame==true))break;
                float u=Mathf.SmoothStep(0,1,t/duration);
                float rise=Mathf.SmoothStep(0,1,t/(duration*.67f));
                Deploy(Mathf.Clamp01((t-.18f)/2.25f));
                float aim=legs?Mathf.Lerp(.29f,.54f,rise):laser?.91f:Mathf.Lerp(.56f,.52f,rise);
                float distance=laser?.46f:Mathf.Lerp(legs?.94f:1.28f,1.56f,u);
                var center=foot+Vector3.up*(height*aim);
                var radial=Quaternion.AngleAxis(Mathf.Lerp(-24,14,u),Vector3.up)*forward;
                var eye=center+(radial*distance+Vector3.up*Mathf.Lerp(.06f,-.15f,u))*height;
                camera.fieldOfView=46;
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(center-eye));
                yield return null;
            }
        }finally{
            if(actor)Deploy(1);
            if(camera){
                camera.fieldOfView=fov;
                camera.transform.SetPositionAndRotation(before,rotation);
            }
            if(overlay)overlay.enabled=shown;
            FirstPerson=first;
            if(this && Giant && hogarth)EndCinematic();
        }
    }

    public bool PartnerStays { get; private set; }
    public bool CanCommandPartner => !locked && !cinematic && !recovery && !AnnieDiner.Busy &&
        !RooftopLift.Waiting && !ForestChapter.Active && !SeaPrologue.Active && StoryArchive.Replay==null &&
        Giant && Giant.activeInHierarchy && hogarth && hogarth.activeInHierarchy && boyMotor && !boyMotor.IsAttached;

    public void TogglePartner()
    {
        if (!CanCommandPartner) return;
        PartnerStays=!PartnerStays;
        trail.Clear();
        following=false;
        FollowLeader();
    }
    HogarthMovement boyMotor;
    IronGiantMovement giantMotor;

    void FollowLeader()
    {
        if (!Giant || !hogarth) return;
        if (!boyMotor) boyMotor=hogarth.GetComponent<HogarthMovement>();
        if (!giantMotor || giantMotor.gameObject!=Giant) giantMotor=Giant.GetComponent<IronGiantMovement>();
        if (!boyMotor || !giantMotor) return;
        if (lastLeader!=IsHogarth)
        {
            trail.Clear();
            following=false;
            lastLeader=IsHogarth;
        }
        Vector3 input=Vector3.zero;
        bool run=false;
        if (PartnerStays || locked || cinematic || recovery || RooftopLift.Waiting || AnnieDiner.Busy || ForestChapter.Active ||
            SeaPrologue.Active || StoryArchive.Replay!=null || boyMotor.IsAttached || !Giant.activeInHierarchy ||
            !hogarth.activeInHierarchy || giantMotor.Airborne || Time.timeScale<=0)
        {
            trail.Clear();
            following=false;
        }
        else
        {
            var leader=IsHogarth?hogarth.transform:Giant.transform;
            var follower=IsHogarth?Giant.transform:hogarth.transform;
            Vector3 flat=Vector3.ProjectOnPlane(leader.position-follower.position,Vector3.up);
            float gap=flat.magnitude;
            if(trail.Count==0 || Vector3.Distance(leader.position,trail[^1])>1.3f)trail.Add(leader.position);
            if(trail.Count>90)trail.RemoveAt(0);
            if(gap<3.65f){following=false;trail.Clear();}
            if(gap>4.1f)following=true;
            if(following)
            {
                var body=follower.GetComponent<CharacterController>();
                var start=body.bounds.center;
                float radius=body.bounds.extents.x;
                bool Clear(Vector3 delta)
                {
                    if(delta.sqrMagnitude<.01f)return true;
                    var low=start-Vector3.up*(body.bounds.extents.y-radius-.29f);
                    var high=start+Vector3.up*(body.bounds.extents.y-radius);
                    return !Physics.CapsuleCast(low,high,radius*.92f,delta.normalized,out var hit,delta.magnitude,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(leader);
                }
                Vector3 path=flat;
                if(Clear(flat))trail.Clear();
                else
                {
                    for(int i=trail.Count-1;i>=0;i--)
                    {
                        var delta=Vector3.ProjectOnPlane(trail[i]-follower.position,Vector3.up);
                        if(delta.magnitude<1 || !Clear(delta))continue;
                        path=delta;
                        if(i>0)trail.RemoveRange(0,i);
                        break;
                    }
                }
                var ahead=start+path.normalized*(radius+.7f);
                if(Physics.Raycast(ahead,Vector3.down,out var terrain,body.bounds.extents.y+1.6f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && terrain.normal.y>.55f)
                {
                    run=gap>(IsHogarth?9:6);
                    input=path.normalized*Mathf.Clamp01((gap-3.48f)/(run?7f:1.55f));
                }
            }
        }
        if(IsHogarth)giantMotor.Follow(input,run);
        else boyMotor.Follow(input,run);
    }

    private void Update()
    {
        FollowLeader();
        if(!locked && !cinematic && Time.timeScale>0 && (Keyboard.current?.vKey.wasPressedThisFrame==true || Gamepad.current?.rightStickButton.wasPressedThisFrame==true))
            FirstPerson=!FirstPerson;
        if (Time.timeScale <= 0f || locked || AnnieDiner.Busy || switchCharacter?.WasPressedThisFrame() != true) return;
        if (RooftopLift.Playing || RooftopLift.Waiting) return;
        if (cinematic) pendingSwitch = !pendingSwitch;
        else SetCharacter(!IsHogarth);
    }

    private void OnDestroy() => switchCharacter?.Dispose();

    Transform deanGate;
    Animator restingGiant;
    float seated;
    Transform yardCar,offcut;
    GiantVehicleThrow idleJaw;
    float yardTime;
    bool eating;

    void StowScrap()
    {
        if(yardCar && yardCar.gameObject.activeSelf)yardCar.gameObject.SetActive(false);
        if(offcut && offcut.gameObject.activeSelf)offcut.gameObject.SetActive(false);
        if(idleJaw && !idleJaw.Busy)idleJaw.OpenMouth(0);
        idleJaw=null;
        yardTime=0;
        eating=false;
    }

    void PlayWithScrap(float blend,float length,Vector3 forward,Vector3 across,Transform head)
    {
        var jaw=Giant.GetComponent<GiantVehicleThrow>();
        if(!jaw || jaw.Busy || blend<.8f){StowScrap();return;}
        if(!yardCar)
        {
            var street=GetComponent<RockwellRoadside>();
            if(!street)street=FindFirstObjectByType<RockwellRoadside>();
            if(!street)return;
            yardCar=street.DisplayCar(street.transform,false);
            if(!yardCar)return;
            offcut=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            offcut.name="Bent scrap beam";
            offcut.SetParent(street.transform,true);
            offcut.GetComponent<Collider>().enabled=false;
            offcut.localScale=new Vector3(.38f,.19f,2.4f);
            var paint=offcut.GetComponent<MeshRenderer>();
            paint.sharedMaterial=GiantAppearance.Shared.metal;
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_BaseColor",new Color(.68f,.36f,.18f));
            paint.SetPropertyBlock(tint);
        }
        idleJaw=jaw;
        yardTime+=Time.deltaTime;
        float t=yardTime%10;
        float lift=Mathf.SmoothStep(0,1,(t-4)/1.8f)*(1-Mathf.SmoothStep(0,1,(t-6.32f)/1.55f));
        float inspect=Mathf.SmoothStep(0,1,t/1.3f)*(1-Mathf.SmoothStep(0,1,(t-3.1f)/1.1f));
        float weight=Mathf.SmoothStep(0,1,(blend-.8f)*5);
        head.rotation=Quaternion.AngleAxis(12*lift,across)*Quaternion.AngleAxis(-17*inspect,Vector3.up)*head.rotation;
        Vector3 mouth=head.position+forward*1.35f-Vector3.up*.42f;
        Transform Bone(HumanBodyBones id)=>restingGiant.GetBoneTransform(id);
        var hips=Bone(HumanBodyBones.Hips);
        var left=Bone(HumanBodyBones.LeftHand);
        var right=Bone(HumanBodyBones.RightHand);
        Vector3 lap=hips.position+(forward*.57f+Vector3.up*.37f)*length;
        Vector3 carGoal=lap-across*length*.34f+Vector3.up*(inspect*.24f*length);
        GiantVehicleThrow.SolveLimb(Bone(HumanBodyBones.LeftUpperArm),Bone(HumanBodyBones.LeftLowerArm),left,
            Vector3.Lerp(left.position,carGoal,weight),-across-Vector3.up);
        var palm=Bone(HumanBodyBones.LeftMiddleProximal);
        yardCar.gameObject.SetActive(true);
        var carRotation=Quaternion.LookRotation(forward)*Quaternion.Euler(12*Mathf.Sin(3*t)*inspect,45+72*inspect,16*Mathf.Sin(t*2)*inspect);
        yardCar.SetPositionAndRotation((palm?palm.position:left.position+forward*.85f)+Vector3.up*.53f,carRotation);
        var snack=Vector3.Lerp(lap+across*length*.36f,mouth+forward*1.2f,lift);
        GiantVehicleThrow.SolveLimb(Bone(HumanBodyBones.RightUpperArm),Bone(HumanBodyBones.RightLowerArm),right,
            Vector3.Lerp(right.position,snack,weight),across-Vector3.up);
        var end=Vector3.Lerp(right.position+forward*1.2f,mouth,lift);
        var direction=end-right.position;
        offcut.gameObject.SetActive(t<6.12f || t>9.6f);
        if(direction.sqrMagnitude>.001f)
            offcut.SetPositionAndRotation(end-direction.normalized*1.16f,Quaternion.LookRotation(direction));
        float bite=Mathf.SmoothStep(0,1,(t-5.22f)/.46f)*(1-Mathf.SmoothStep(0,1,(t-5.92f)/.22f));
        if(t>6.12f && t<7.7f)bite=.36f*Mathf.Abs(Mathf.Sin((t-6.12f)*6));
        jaw.OpenMouth(bite*weight);
        if(!eating && t>=6.12f){eating=true;RockwellComicEffects.Scrap(mouth);}
        if(t<1)eating=false;
    }

    void RestAtDean()
    {
        if(!Giant || !Giant.activeInHierarchy || locked || cinematic || recovery || ForestChapter.Active || SeaPrologue.Active)
        { StowScrap(); seated=0; return; }
        bool wait=IsHogarth && PartnerStays && deanGate &&
            Vector3.ProjectOnPlane(Giant.transform.position-deanGate.position,Vector3.up).sqrMagnitude<18*18 &&
            !Giant.GetComponent<IronGiantMovement>().Airborne;
        seated=Mathf.MoveTowards(seated,wait?1:0,Time.deltaTime*(wait?.63f:2.4f));
        if(!wait)StowScrap();
        if(seated<=0)return;
        if(!restingGiant || restingGiant.gameObject!=Giant)restingGiant=Giant.GetComponent<Animator>();
        if(!restingGiant || !restingGiant.isInitialized || !restingGiant.isHuman)return;
        Transform Bone(HumanBodyBones id)=>restingGiant.GetBoneTransform(id);
        var hips=Bone(HumanBodyBones.Hips);
        var spine=Bone(HumanBodyBones.Spine);
        var left=Bone(HumanBodyBones.LeftFoot);
        var right=Bone(HumanBodyBones.RightFoot);
        Vector3 l=left.position,r=right.position;
        float length=Vector3.Distance(hips.position,(l+r)*.5f);
        float blend=Mathf.SmoothStep(0,1,seated);
        float breath=Mathf.Sin(Time.time*1.36f);
        var forward=Giant.transform.forward;
        var across=Giant.transform.right;
        hips.position-=(Vector3.up*(.83f+.007f*breath)+forward*.12f)*length*blend;
        spine.rotation=Quaternion.AngleAxis((10+breath*2)*blend,across)*spine.rotation;
        var head=Bone(HumanBodyBones.Head);
        head.rotation=Quaternion.AngleAxis(12*Mathf.Sin(Time.time*.43f)*blend,Vector3.up)*head.rotation;
        void SetSide(bool a,Vector3 start,Transform foot)
        {
            float side=a?-1:1;
            var thigh=Bone(a?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            var knee=Bone(a?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            var goal=start+(forward*(a?.58f:.69f)+across*side*.17f)*length*blend;
            var rot=foot.rotation;
            GiantVehicleThrow.SolveLimb(thigh,knee,foot,goal,Vector3.up+forward*(1-blend)+across*side*.24f);
            foot.rotation=Quaternion.AngleAxis(-blend*32,across)*rot;
            var arm=Bone(a?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var elbow=Bone(a?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=Bone(a?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            GiantVehicleThrow.SolveLimb(arm,elbow,hand,Vector3.Lerp(hand.position,knee.position+Vector3.up*length*.1f,blend),side*across-Vector3.up);
        }
        SetSide(true,l,left);
        SetSide(false,r,right);
        if(wait)PlayWithScrap(blend,length,forward,across,head);
    }

    private void LateUpdate()
    {
        RestAtDean();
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
        if (AnnieDiner.Busy || !Giant || locked || cinematic) return false;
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
