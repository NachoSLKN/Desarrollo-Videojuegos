using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(150)]
public sealed class ForestChapter : MonoBehaviour
{
    public enum Phase { Exploring, Encounter, Chasing, Escaped, Failed, Recovering }

    [SerializeField] private InputActionAsset controls;
    [SerializeField] private Camera forestCamera;
    [SerializeField] private GameObject hogarthPrefab;
    [SerializeField] private GameObject giantPrefab;
    [SerializeField] private Material giantCartoon;
    [SerializeField] private AnimationClip giantHit;
    private StationCables cables;
    private float turnedAt,recoveryTime;
    [SerializeField] AnimationClip getUp;
    private Transform[] contacts;
    private Transform[] smoke;
    private Material vapor;
    private const float Fall=1.48f,DownSeconds=15f,Wake=Fall+DownSeconds,Rise=3.95f;
    [SerializeField] private AnimationClip giantWalk;
    [SerializeField, Min(1)] private float giantHeight = 26f;
    [SerializeField, Range(0,.35f)] private float footfallShake = .028f;
    public int Footfalls {get; private set;}
    private int support;
    private float lastImpact = -10;
    private const float PlayerHeight = 1.65f;
    private const float PursuitSpeed = 4.65f;
    private static readonly Color Ink = new(.10f, .12f, .16f);
    private static readonly Color Cream = new(.98f, .89f, .70f);
    private static readonly Color Orange = new(.94f, .54f, .29f);
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("IsGrounded");

    public Phase State { get; private set; }
    public bool Grounded { get; private set; }
    public bool Paused { get; private set; }

    private InputActionAsset actions;
    private InputAction move, jump, sprint, interact, cancel;
    private Animator animator, pursuerAnimator;
    private Transform pursuerModel, leftFoot, rightFoot;
    private PlayableGraph pursuitGraph;
    private float restModelY;

    private Transform playerVisual, pursuer, player;
    private EncounterEyes revealEyes;
    private Text objective, help;
    private Transform soleA,soleB;
    private CharacterOutfits explorer;
    private int groundedFrames;
    private GameObject keyPrompt;
    private GameObject messageBand;
    private LineRenderer arc;
    private Vector3 terminal;
    private Vector3[] road;
    private float[] distances;
    private float distance, giantDistance, speed, lift, vertical, deadline, previousTimeScale;
    private int taps, facing = 1;
    private float pressedAt=-1;
    private ForestBirds birds;
    private RoadPines trees;
    private const int Required = 5;
    private float End => distances[^1];
    private bool Replay => StoryArchive.Replay is "pines" or "arrival";
    private static bool requested;
    public static bool Active {get; private set;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){ requested = Active = false; }

    public static bool Begin()
    {
        requested = true;
        if(SceneTransition.TryLoad(SeaPrologue.Scene)) return true;
        requested = false;
        return false;
    }

    public static void Attach(LineRenderer discharge, Vector3 contact, Terrain terrain)
    {
        if(!requested) return;
        requested = false;
        Create(discharge,contact,terrain);
    }

    // The prologue already owns this Rockwell world and its cinematic camera.
    public static void Create(LineRenderer discharge, Vector3 contact, Terrain terrain)
    {
        if(Active)return;
        var chapter = Instantiate(Resources.Load<ForestChapter>("ForestRoad"));
        chapter.ground=terrain;
        chapter.arc = discharge;
        chapter.terminal = contact;
        Active = true;
    }

    [SerializeField] private Vector2[] trail;
    private Terrain ground;
    private void Start()
    {
        var rig = FindFirstObjectByType<RockwellPlayerRig>();
        if(!rig || (!rig.IsCinematic && !rig.BeginCinematic())) { Debug.LogError("Forest road requires the Rockwell rig"); return; }
        rig.Giant.SetActive(false);
        rig.Hogarth.SetActive(false);
        var ui = FindFirstObjectByType<ChapterPresentation>();
        ui.BindForest(this);
        ui.Overlay.enabled=true;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        forestCamera = Camera.main;
        forestCamera.orthographic = true;
        forestCamera.useOcclusionCulling=false;
        forestCamera.clearFlags=CameraClearFlags.SolidColor;
        forestCamera.backgroundColor=new Color(.13f,.15f,.14f);
        forestCamera.farClipPlane=125;
        RenderSettings.fog=false;
        // Navigation follows terrain height, independent of any visible road geometry.
        road=new Vector3[trail.Length];
        distances=new float[trail.Length];
        for(int i=0;i<trail.Length;i++)
        {
            var point=new Vector3(trail[i].x,0,trail[i].y);
            point.y=ground.SampleHeight(point)+ground.transform.position.y;
            road[i]=point;
            if(i>0) distances[i]=distances[i-1]+Vector3.Distance(road[i-1],point);
        }
        actions = Instantiate(controls);
        var playerMap = actions.FindActionMap("Player", true);
        move = playerMap.FindAction("Move", true);
        jump = playerMap.FindAction("Jump", true);
        sprint = playerMap.FindAction("Sprint", true);
        interact = playerMap.FindAction("Interact", true);
        cancel = actions.FindAction("UI/Cancel", true);
        move.Enable();
        jump.Enable();
        sprint.Enable();
        interact.Enable();
        cancel.Enable();


        trees=gameObject.AddComponent<RoadPines>();
        trees.Plant(road);
        trees.Foreground(road,distances,ground);
        BuildPlayer();
        BuildPursuer();
        SpawnDeer();
        birds=gameObject.AddComponent<ForestBirds>();
        birds.Plant(road,ground);
        BuildingToon.Dress(transform);
        BuildHud();
        distance = Replay ? End-9 : 0;
        giantDistance = End;
        pursuer.gameObject.SetActive(true);
        PlayPursuerClip(giantHit);
        cables=pursuer.gameObject.AddComponent<StationCables>();
        cables.Bind(pursuerAnimator,terminal,giantHeight);
        arc.positionCount=20;
        if(StoryArchive.Replay=="arrival")
        {
            SetPhase(Phase.Escaped);
            StartCoroutine(LeaveForest());
        }
        else if(!Replay && GameSlots.Current==GameSlots.Chapter.Chase) SetPhase(Phase.Chasing);
        else if(!Replay && GameSlots.Current==GameSlots.Chapter.Rescue)
        {
            distance=End-9;
            SetPhase(Phase.Encounter);
        }
        else SetPhase(Phase.Exploring);
        Place();
    }

    Vector3 Point(float metres)
    {
        metres = Mathf.Clamp(metres,0,End);
        int i = System.Array.BinarySearch(distances,metres);
        if(i>=0) return road[i];
        i=~i;
        return Vector3.Lerp(road[i-1],road[i],Mathf.InverseLerp(distances[i-1],distances[i],metres));
    }

    Vector3 Along(float d) => Vector3.ProjectOnPlane(Point(d+4)-Point(d-4),Vector3.up).normalized;

    void SetPhase(Phase phase)
    {
        if(phase!=State || phase==Phase.Exploring)
        {
            if(phase==Phase.Exploring) GameSlots.Checkpoint(GameSlots.Chapter.Forest);
            if(phase==Phase.Encounter) GameSlots.Checkpoint(GameSlots.Chapter.Rescue);
            if(phase==Phase.Chasing && !Replay) GameSlots.Checkpoint(GameSlots.Chapter.Chase);
        }
        bool keepMotion=State==Phase.Recovering && phase==Phase.Chasing;
        State=phase;
        messageBand.SetActive(!Paused && phase is Phase.Encounter or Phase.Failed);
        keyPrompt.SetActive(phase==Phase.Encounter);
        if(phase==Phase.Encounter) { taps=0; deadline=Time.time+5; }
        if(phase==Phase.Chasing)
        {
            if(!keepMotion){ facing=-1; distance=End-9; }
            giantDistance=End;
            arc.enabled=false;
            cables.Release();
            trees.ResetTrees();
            turnedAt=Time.time;
            BeginWalk();
        }
        if(!keepMotion) speed=lift=vertical=0;
    }

    void Update()
    {
        if(!actions || State==Phase.Escaped) return;
        if(cancel.WasPressedThisFrame() || GameControls.PausePressed)
        {
            if(Replay){ StoryArchive.ExitReplay(); return; }
            if(!Paused || !panel.Back())SetPaused(!Paused);
        }
        if(Paused) return;
        if(Keyboard.current?.lKey.wasPressedThisFrame==true && explorer) explorer.ToggleLamp();
        float dt=Time.deltaTime;
        if(State==Phase.Recovering)
        {
            recoveryTime+=dt;
            SampleRecovery();
            if(Replay || recoveryTime<Fall || State==Phase.Escaped)return;
        }
        if(State==Phase.Failed)
        {
            objective.text="THE GIANT CAUGHT UP";
            help.text="SPACE OR E   /   RETRY FROM THE STATION";
            if(interact.WasPressedThisFrame() || jump.WasPressedThisFrame()) SetPhase(Phase.Chasing);
            return;
        }
        if(State==Phase.Encounter)
        {
            if(Time.time>=deadline) SetPhase(Phase.Encounter);
            if(interact.WasPressedThisFrame() || Replay && Time.time>=deadline-4+taps*.45f)
            {
                taps++;
                pressedAt=Time.time;
            }
            float pulse=1+.17f*Mathf.Sin(Time.time*9);
            float press=Mathf.Clamp01((Time.time-pressedAt)/.17f);
            keyPrompt.transform.localScale=Vector3.one*Mathf.SmoothStep(.61f,pulse,press);
            objective.text=$"CUT THE POWER     {taps} / {Required}     {deadline-Time.time:0.0}s";
            help.text="TAP REPEATEDLY TO SAVE THE GIANT";
            if(taps>=Required)
            {
                BeginRecovery();
            }
            return;
        }
        float axis=move.ReadValue<Vector2>().x;
        if(Mathf.Abs(axis)>.1f) facing=axis>0?1:-1;
        speed=Mathf.MoveTowards(speed,axis*(sprint.IsPressed()?8.5f:5),45*dt);
        distance=Mathf.Clamp(distance+speed*dt,0,End-9);
        if(jump.WasPressedThisFrame() && lift<=0) vertical=7.7f;
        vertical-=23*dt;
        lift=Mathf.Max(0,lift+vertical*dt);
        if(lift==0) vertical=0;
        Grounded=lift==0;
        animator.SetFloat(SpeedId,Mathf.Abs(speed)/8.5f,.1f,dt);
        animator.SetBool(GroundedId,Grounded);
        if(State==Phase.Recovering)return;
        if(State==Phase.Exploring)
        {
            if(distance>=End-9 && Grounded)
            {
                SetPhase(Phase.Encounter);
                StoryArchive.Photograph(forestCamera,"pines");
            }
        }
        else
        {
            if(Time.time-turnedAt>.68f) giantDistance-=dt*Mathf.Max(PursuitSpeed,Mathf.Min(8.5f,(giantDistance-distance)*.55f));
            if(giantDistance-distance<1.65f) SetPhase(Phase.Failed);
            else if(distance<=0){ SetPhase(Phase.Escaped); StartCoroutine(LeaveForest()); }
        }
    }

    bool arriving;
    float arrivalTime;
    Vector3 town;

    IEnumerator LeaveForest()
    {
        bool gallery=Replay;
        arriving=true;
        var ui=FindFirstObjectByType<ChapterPresentation>();
        if(ui)ui.Overlay.enabled=false;
        var coast=FindFirstObjectByType<RockwellCoastalScenery>();
        town=coast ? coast.TownCenter : Point(0)-Along(0)*65;
        distance=0;
        giantDistance=6;
        cables.Release();
        arc.enabled=false;
        BeginWalk();
        Grounded=true;
        animator.SetBool(GroundedId,true);
        animator.SetFloat(SpeedId,PursuitSpeed/8.5f);
        forestCamera.farClipPlane=600;
        bool exposed=false;
        for(arrivalTime=0;arrivalTime<9;arrivalTime+=Time.deltaTime)
        {
            if(!exposed && arrivalTime>6)
            {
                exposed=true;
                if(!gallery)StoryArchive.Photograph(forestCamera,"arrival");
            }
            if(arrivalTime>1 && (jump.WasPressedThisFrame() || cancel.WasPressedThisFrame()))break;
            yield return null;
        }
        if(gallery){StoryArchive.ExitReplay();yield break;}
        if(!exposed)StoryArchive.Photograph(forestCamera,"arrival");
        StoryArchive.Complete("arrival");
        if(!SceneTransition.TryLoad(SeaPrologue.Scene))
        {
            arriving=false;
            if(ui)ui.Overlay.enabled=true;
            forestCamera.orthographic=true;
            forestCamera.farClipPlane=125;
            SetPhase(Phase.Failed);
        }
    }

    Vector3 OnGround(Vector3 p)
    {
        if(ground)p.y=ground.SampleHeight(p)+ground.transform.position.y;
        return p;
    }

    void PlaceArrival()
    {
        // Track the pair out of the pines, then cut to the north entrance.
        float t=arrivalTime-3;
        if(t<0)
        {
            distance=-t*PursuitSpeed;
            giantDistance=distance+6;
            facing=-1;
            turnedAt=Time.time-1;
            PlaceTrail();
        var ui=FindFirstObjectByType<ChapterPresentation>();
        if(ui)ui.Overlay.enabled=false;
            return;
        }
        var roadCenter=town+new Vector3(-18,0,55-t*PursuitSpeed);
        player.position=OnGround(roadCenter+new Vector3(4,0,-1))+Vector3.up*(PlayerHeight*.5f);
        playerVisual.rotation=Quaternion.LookRotation(Vector3.back);
        pursuer.SetPositionAndRotation(OnGround(roadCenter-Vector3.right*2),playerVisual.rotation);
        forestCamera.orthographic=false;
        forestCamera.nearClipPlane=.15f;
        forestCamera.fieldOfView=49;
        float crane=Mathf.SmoothStep(0,1,t/6);
        var focus=OnGround(roadCenter)+Vector3.up*8;
        var eye=focus+Vector3.Lerp(new Vector3(2,9,29),new Vector3(-6,19,32),crane);
        forestCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
    }

    readonly ComicPause panel=new();
    void OnGUI(){if(Paused)panel.Draw(SetPaused,this);}
    public bool WearsExplorer => explorer && explorer.Selection==1;
    public void Dress(UpgradeManager.Outfit item,bool wear)
    {
        if(item==UpgradeManager.Outfit.Explorer)
        {
            explorer.Select(wear?1:0);
            if(explorer.Lamp)explorer.Lamp.enabled=true;
        }
        else pursuerModel.GetComponent<CharacterOutfits>()?.Select(wear?1:0);
    }

    public void SetPaused(bool pause)
    {
        if(Paused==pause || State==Phase.Escaped) return;
        Paused=pause;
        if(pause) previousTimeScale=Time.timeScale;
        Time.timeScale=pause?0:previousTimeScale;
        messageBand.SetActive(!pause && State is Phase.Failed or Phase.Encounter);
    }

    [SerializeField] GameObject deerPrefab;
    public GameObject DeerPrefab=>deerPrefab;
    [System.Serializable]
    sealed class Deer
    {
        public Animator body;
        public float home,position,side,target,until,speed,cover,alert,escape,pace,depth,wander;
        public bool fleeing;
    }
    Deer[] herd=new Deer[13];
    void SpawnDeer()
    {
        var group=new GameObject("Forest wildlife");
        group.transform.SetParent(transform,false);
        group.SetActive(false);
        // Uneven gaps between clearings, close neighbours within a family.
        var spacing=new float[herd.Length];
        int family=0;
        float total=0;
        for(int i=1;i<spacing.Length;i++)
        {
            if(family==0)
            {
                total+=Random.Range(18f,62f);
                family=Random.value<.47f?Random.Range(1,3):0;
            }
            else {total+=Random.Range(2.4f,5.6f);family--;}
            spacing[i]=total;
        }
        float first=Random.Range(5f,18f),last=End-Random.Range(24f,49f);
        float depth=0;
        for(int i=0;i<herd.Length;i++)
        {
            var animal=Instantiate(deerPrefab,group.transform);
            // The publisher's example player scripts must never take Hogarth's input.
            foreach(var script in animal.GetComponentsInChildren<MonoBehaviour>(true))script.enabled=false;
            foreach(var collider in animal.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            var body=animal.GetComponent<Animator>();
            body.applyRootMotion=false;
            body.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            float at=Mathf.Lerp(first,last,spacing[i]/total);
            bool neighbour=i>0&&spacing[i]-spacing[i-1]<7;
            depth=neighbour?Mathf.Clamp(depth+Random.Range(.9f,1.9f),1.3f,5.1f):Random.Range(1.35f,4.35f);
            herd[i]=new Deer{body=body,home=at,position=at,target=at,side=depth,
                alert=Random.Range(3.9f,7.6f),escape=Random.Range(7.7f,11.8f),
                pace=Random.Range(.58f,1.21f),depth=Random.Range(5f,10f),wander=Random.Range(1.1f,4.6f),
                until=Time.time+Random.Range(.45f,9f)};
            animal.transform.localScale*=Random.Range(.84f,1.08f);
            animal.transform.rotation=Quaternion.AngleAxis(Random.Range(-38f,38f),Vector3.up)*
                Quaternion.LookRotation(Along(at)*(Random.value<.5f?-1:1));
        }
        group.SetActive(true);
        foreach(var deer in herd)deer.body.Play(0,0,Random.value);
    }

    void UpdateDeer()
    {
        float dt=Time.deltaTime;
        foreach(var deer in herd)
        {
            if(deer==null||!deer.body)continue;
            float gap=deer.position-distance;
            bool approach=Mathf.Abs(gap)<deer.alert && gap*speed>.15f;
            bool startled=State==Phase.Chasing && Mathf.Abs(deer.position-giantDistance)<11;
            if(deer.cover>0 && Mathf.Abs(gap)>28 && Mathf.Abs(deer.home-distance)>28 && !deer.fleeing)
            {
                deer.cover=0;
                deer.position=deer.target=deer.home;
            }
            if((approach || startled) && !deer.fleeing && deer.cover<1)
            {
                deer.fleeing=true;
                deer.target=Mathf.Clamp(deer.position+(startled?-1:Mathf.Sign(gap))*Random.Range(13f,20f),1,End-12);
                deer.until=Time.time+Random.Range(1.7f,3.2f);
            }
            if(Time.time>=deer.until)
            {
                if(deer.fleeing || Mathf.Abs(deer.position-deer.target)>.1f)
                {
                    deer.fleeing=false;
                    deer.target=deer.position;
                    deer.until=Time.time+Random.Range(2f,5f);
                }
                else
                {
                    deer.target=Mathf.Clamp(Mathf.MoveTowards(deer.position,deer.home,2)+Random.Range(-deer.wander,deer.wander),1,End-12);
                    deer.until=Time.time+Random.Range(3f,7f);
                }
            }
            deer.cover=Mathf.MoveTowards(deer.cover,deer.fleeing?deer.depth:deer.cover,dt*deer.escape*.4f);
            float delta=deer.target-deer.position;
            float gait=Mathf.Abs(delta)<.08f?0:deer.fleeing?deer.escape:deer.pace;
            deer.speed=Mathf.MoveTowards(deer.speed,gait,dt*22);
            deer.position=Mathf.MoveTowards(deer.position,deer.target,deer.speed*dt);
            var axis=Along(deer.position);
            var pos=Point(deer.position)+Quaternion.AngleAxis(-90,Vector3.up)*axis*(deer.side+deer.cover);
            pos.y=ground.SampleHeight(pos)+ground.transform.position.y;
            var model=deer.body.transform;
            model.position=pos;
            if(gait>0) model.rotation=Quaternion.RotateTowards(model.rotation,Quaternion.LookRotation(axis*Mathf.Sign(delta)),dt*(deer.fleeing?690:135));
            deer.body.SetFloat("Vert",Mathf.Clamp01(deer.speed),.12f,dt);
            deer.body.SetFloat("State",Mathf.InverseLerp(1,7,deer.speed),.1f,dt);
        }
    }

    void Place()
    {
        if(arriving)PlaceArrival();
        else PlaceTrail();
    }

    void PlaceTrail()
    {
        Vector3 p=Point(distance), along=Along(distance);
        player.position=p+Vector3.up*(lift+PlayerHeight*.5f);
        playerVisual.rotation=Quaternion.LookRotation(along*facing);
        var stationFacing=Quaternion.LookRotation(Vector3.ProjectOnPlane(arc.transform.parent.position-Point(End),Vector3.up));
        float turn=State is Phase.Exploring or Phase.Encounter or Phase.Recovering ? 0 : Mathf.SmoothStep(0,1,(Time.time-turnedAt)/.68f);
        pursuer.SetPositionAndRotation(Point(giantDistance),Quaternion.Slerp(stationFacing,Quaternion.LookRotation(-Along(giantDistance)),turn));
        float reveal=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,40,giantDistance-distance));
        float half=Mathf.Lerp(4.2f,giantHeight*.70f,reveal);
        forestCamera.orthographicSize=half;
        Vector3 look=Quaternion.AngleAxis(-90,Vector3.up)*along;
        var focus=p+along*Mathf.Lerp(1.5f,5,reveal)+Vector3.up*(half*.69f);
        var rotation=Quaternion.LookRotation(look)*Quaternion.Euler(12,0,0);
        forestCamera.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*18,rotation);
        forestCamera.nearClipPlane=18-Mathf.Lerp(3.2f,6,reveal);
    }

    void LateUpdate()
    {
        if(!actions || Paused) return;
        Place();
        if(!arriving)trees.Pass(distance,giantDistance,State is Phase.Chasing or Phase.Failed);
        UpdateDeer();
        birds.Observe(player.position,Mathf.Abs(speed),State==Phase.Chasing?pursuer:null);
        if(lift==0 && soleA && soleB && groundedFrames++<5)
        {
            float floor=player.position.y-PlayerHeight*.5f;
            playerVisual.position+=Vector3.up*(floor+.075f-Mathf.Min(soleA.position.y,soleB.position.y));
        }
        GroundPursuerFeet();
        if(explorer)explorer.PoseProps();
        if(State==Phase.Recovering) Vent();
        bool live=State==Phase.Exploring || State==Phase.Encounter;
        arc.enabled=live;
        if(live)
        {
            var reaction=pursuitGraph.GetRootPlayable(0);
            if(reaction.GetTime()>=giantHit.length)
            {
                reaction.SetTime(0);
                reaction.SetDone(false);
            }
            var chest=cables.Wrap();
            arc.startWidth=.16f;
            arc.endWidth=.10f;
            for(int i=0;i<arc.positionCount;i++)
            {
                float t=i/(arc.positionCount-1f);
                arc.SetPosition(i,Vector3.Lerp(terminal,chest,t)+Random.insideUnitSphere*(Mathf.Sin(t*Mathf.PI)*.85f));
            }
            revealEyes.Express(EncounterEyes.Mood.Concerned,.75f+.25f*Mathf.Sin(Time.time*36));
        }
        else revealEyes.Express(EncounterEyes.Mood.Curious,State==Phase.Recovering ? Mathf.Clamp01((recoveryTime-Wake)*3f) : 1);
        if(Grounded) GroundTracks.Walk(playerVisual,soleA,soleB,false);
        if(State==Phase.Chasing || arriving) FootstepFeedback();
    }

    private void BuildPursuer()
    {
        pursuer = new GameObject("Iron Giant Pursuit").transform;
        pursuer.SetParent(transform, false);
        pursuer.gameObject.SetActive(false);

        GameObject model = Instantiate(giantPrefab, pursuer);
        model.name = "Iron Giant Base Visual";
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
            behaviour.enabled = false;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        pursuerAnimator = model.GetComponentInChildren<Animator>(true);
        pursuerAnimator.applyRootMotion = false;
        pursuerAnimator.runtimeAnimatorController = null;
        pursuerAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        pursuerModel = model.transform;
        var meshes = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Bounds bounds = meshes[0].bounds;
        foreach (var mesh in meshes)
        {
            bounds.Encapsulate(mesh.bounds);
            if (!giantCartoon) continue;
            Material[] slots = mesh.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = giantCartoon;
            mesh.sharedMaterials = slots;
        }

        giantHeight=GiantAppearance.Shared.height;
        GiantAppearance.Shared.Finish(model.transform,true);
        var reference=GiantAppearance.Geometry(model.transform);
        bounds=new Bounds(model.transform.TransformPoint(reference.center),Vector3.Scale(reference.size,model.transform.lossyScale));
        float scale = giantHeight / Mathf.Max(.1f, bounds.size.y);
        Vector3 center = pursuer.InverseTransformPoint(bounds.center);
        float bottom = pursuer.InverseTransformPoint(bounds.min).y;
        model.transform.localScale *= scale;
        model.transform.localPosition = new Vector3(-center.x, -bottom, -center.z) * scale;
        pursuer.localRotation = Quaternion.Euler(0, -90, 0);
        restModelY = model.transform.localPosition.y;
        revealEyes = pursuer.gameObject.AddComponent<EncounterEyes>();
        revealEyes.Bind(model.transform);
        if(!Replay && UpgradeManager.Instance && UpgradeManager.Instance.Wearing(UpgradeManager.Outfit.Cape))
            model.GetComponent<CharacterOutfits>()?.Select(1);
    }

    void BeginRecovery()
    {
        SetPhase(Phase.Recovering);
        arc.enabled=false;
        cables.Release();
        recoveryTime=0;
        animator.SetFloat(SpeedId,0);
        contacts=new[]{
            pursuerAnimator.GetBoneTransform(HumanBodyBones.Hips),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.Chest),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.Head),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.LeftHand),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.RightHand),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
            pursuerAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg)
        };
        PlayPursuerClip(getUp);
        pursuitGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        pursuitGraph.GetRootPlayable(0).SetSpeed(0);
        vapor=new Material(Resources.Load<Material>("CourseSmoke"));
        vapor.SetColor("_BaseCoior",new Color(.19f,.21f,.24f,1));
        smoke=new Transform[4];
        for(int i=0;i<smoke.Length;i++)
        {
            var puff=GameObject.CreatePrimitive(PrimitiveType.Quad);
            puff.name="Cooling vapor";
            Destroy(puff.GetComponent<Collider>());
            var plume=puff.GetComponent<Renderer>();
            plume.sharedMaterial=vapor;
            plume.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            puff.transform.SetParent(transform,false);
            puff.SetActive(false);
            smoke[i]=puff.transform;
        }
        SampleRecovery();
    }

    void SampleRecovery()
    {
        float t=recoveryTime;
        // The fall and stand share one grounded pose, with a pause while the eyes are dark.
        float sample=t<Fall ? .72f*(1-Mathf.Pow(t/Fall,1.52f)) :
            .92f*Mathf.Clamp01((t-Wake)/Rise);
        var motion=pursuitGraph.GetRootPlayable(0);
        motion.SetTime(sample*getUp.length);
        pursuitGraph.Evaluate(0);
        revealEyes.Submerged=t<Wake;
        if(t<Wake+Rise)return;
        foreach(var puff in smoke)Destroy(puff.gameObject);
        Destroy(vapor);
        if(Replay){StoryArchive.Complete("pines");SetPhase(Phase.Escaped);return;}
        StoryArchive.Complete("pines");
        SetPhase(Phase.Chasing);
    }

    void Vent()
    {
        var source=contacts[1]?contacts[1]:contacts[0];
        for(int i=0;i<smoke.Length;i++)
        {
            var puff=smoke[i];
            float age=recoveryTime-1.08f-i*.52f;
            float amount=Mathf.SmoothStep(0,1,age/.75f)*Mathf.SmoothStep(0,1,(Wake-recoveryTime-i*.36f)/3);
            puff.gameObject.SetActive(amount>.005f);
            if(!puff.gameObject.activeSelf)continue;
            var view=forestCamera.transform;
            float width=(3.8f+i*.41f)*amount;
            float height=width*(1.55f+.12f*Mathf.Sin(age*2+i));
            puff.position=source.position+view.right*((i-1.5f)*1.12f+.45f*Mathf.Sin(age+i))
                +Vector3.up*(.6f+height*.45f)-view.forward*.45f;
            puff.rotation=view.rotation;
            puff.localScale=new Vector3(width,height,1);
        }
    }

    private void BeginWalk()
    {
        if(!giantWalk)return;
        PlayPursuerClip(giantWalk);
        // Estimate the distance between successive plants from the retargeted toes.
        var motion=pursuitGraph.GetRootPlayable(0);
        float span=0;
        if(leftFoot && rightFoot)
        {
            for(int i=0;i<16;i++)
            {
                motion.SetTime(i*giantWalk.length/16f);
                pursuitGraph.Evaluate(0);
                span=Mathf.Max(span,Mathf.Abs(Vector3.Dot(leftFoot.position-rightFoot.position,pursuer.forward)));
            }
        }
        motion.SetTime(0);
        motion.SetSpeed(Mathf.Clamp(giantWalk.length*PursuitSpeed/Mathf.Max(1f,span*2),.32f,1.1f));
        pursuitGraph.Evaluate(0);
        support=0;
        lastImpact=-10;
        Footfalls=0;
    }

    private void FootstepFeedback()
    {
        if(!leftFoot || !rightFoot || !giantWalk)return;
        float difference=leftFoot.position.y-rightFoot.position.y;
        int lower=difference<-.065f ? -1 : difference>.065f ? 1 : support;
        if(lower!=support && Time.time-lastImpact>.35f)
        {
            if(support!=0){lastImpact=Time.time;Footfalls++; GroundTracks.Plant(lower<0?leftFoot:rightFoot,pursuer.forward,true); trees.Impact((lower<0?leftFoot:rightFoot).position);}
            support=lower;
        }
        float t=Time.time-lastImpact;
        if(t>=.21f)return;
        float gap=giantDistance-distance;
        float weight=footfallShake*Mathf.Lerp(1,.32f,Mathf.InverseLerp(6,23,gap));
        float envelope=weight*Mathf.Pow(1-t/.21f,2);
        // FrameCamera restores the base pose first. Neither physics nor the trail move.
        forestCamera.transform.position+=new Vector3(0,-Mathf.Cos(t*44)*envelope,0);
    }

    private void PlayPursuerClip(AnimationClip clip)
    {
        if (pursuitGraph.IsValid()) pursuitGraph.Destroy();
        pursuerModel.localPosition = new Vector3(pursuerModel.localPosition.x, restModelY, pursuerModel.localPosition.z);
        pursuitGraph = PlayableGraph.Create("Forest Giant Ground Locomotion");
        var playable = AnimationClipPlayable.Create(pursuitGraph, clip);
        playable.SetApplyFootIK(true);
        var output = AnimationPlayableOutput.Create(pursuitGraph, "Giant", pursuerAnimator);
        output.SetSourcePlayable(playable);
        pursuitGraph.Play();
        if (!leftFoot && pursuerAnimator.isHuman)
        {
            leftFoot = pursuerAnimator.GetBoneTransform(HumanBodyBones.LeftToes) ??
                pursuerAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = pursuerAnimator.GetBoneTransform(HumanBodyBones.RightToes) ??
                pursuerAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
        pursuitGraph.Evaluate(0f);
        GroundPursuerFeet();
    }

    private void GroundPursuerFeet()
    {
        if (!pursuer.gameObject.activeSelf || !leftFoot || !rightFoot) return;
        float footY = Mathf.Min(leftFoot.position.y, rightFoot.position.y) - pursuer.position.y;
        Vector3 position = pursuerModel.localPosition;
        float toeClearance = giantHeight*.016f;
        float adjustment=toeClearance-footY;
        if(State==Phase.Recovering && contacts!=null)
        {
            for(int i=0;i<contacts.Length;i++)
            {
                if(!contacts[i])continue;
                float clearance=i<3?1.38f:.45f;
                adjustment=Mathf.Max(adjustment,clearance+pursuer.position.y-contacts[i].position.y);
            }
        }
        position.y += adjustment;
        pursuerModel.localPosition = position;
    }


    private void BuildPlayer()
    {
        var actor=new GameObject("Hogarth road");
        player=actor.transform;
        player.SetParent(transform,false);
        actor.AddComponent<ComicThought>().BindForest(this,null);
        var model = Instantiate(hogarthPrefab, player);
        model.name = "Hogarth Visual";
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
            behaviour.enabled = false;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        animator = model.GetComponentInChildren<Animator>();
        animator.enabled = true;
        animator.applyRootMotion = false;
        var pivot = new GameObject("Presentation Pivot").transform;
        pivot.SetParent(player, false);
        playerVisual = pivot;
        model.transform.SetParent(pivot, false);
        var meshes = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        Bounds bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        float scale = PlayerHeight / Mathf.Max(.1f, bounds.size.y);
        Vector3 center = bounds.center - player.position;
        float bottom = bounds.min.y - player.position.y;
        model.transform.localScale *= scale;
        model.transform.localPosition = new Vector3(-center.x * scale,
            -PlayerHeight * .5f - bottom * scale, -center.z * scale);
        pivot.localRotation = Quaternion.Euler(0, 90, 0);
        explorer=model.GetComponent<CharacterOutfits>();
        explorer.Select(Replay || GameSlots.ForestExplorer ? 1 : 0);
        if(explorer.Lamp) explorer.Lamp.enabled=true;
        if(animator.isHuman)
        {
            soleA=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            soleB=animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
    }

    private void BuildHud()
    {
        var hud = new GameObject("Forest HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        hud.GetComponent<Canvas>().sortingOrder=21;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        var band = new GameObject("Ink Banner", typeof(RectTransform), typeof(Image));
        messageBand = band;
        band.transform.SetParent(hud.transform, false);
        var rect = band.GetComponent<RectTransform>();
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,0);
        rect.sizeDelta=new Vector2(640,106);
        rect.anchoredPosition=new Vector2(0,32);
        keyPrompt=ControlTile.Make(rect,ControlTile.Key.E,new Vector2(-255,0),86);
        band.GetComponent<Image>().color = Ink;
        var font=ComicType.Shared.letters;
        objective = Caption(rect, font, 25, Orange, 7);
        help = Caption(rect, font, 16, Cream, 42);

    }

    private static Text Caption(RectTransform parent, Font font, int size, Color color, float top)
    {
        var caption = new GameObject("Lettering", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        caption.transform.SetParent(parent, false);
        var rect = caption.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(-118, 38);
        rect.anchoredPosition = new Vector2(40, -top);
        caption.font = font;
        caption.fontSize = size;
        caption.color = color;
        caption.alignment = TextAnchor.MiddleCenter;
        caption.raycastTarget = false;
        return caption;
    }


    private void OnDestroy()
    {
        Active=false;
        if(vapor)Destroy(vapor);
        if(pursuitGraph.IsValid()) pursuitGraph.Destroy();
        if(Paused) Time.timeScale=previousTimeScale;
        if(actions){ actions.Disable(); Destroy(actions); }
    }
}
