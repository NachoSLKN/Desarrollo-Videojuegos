using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DefaultExecutionOrder(150)]
public sealed partial class SeaPrologue : MonoBehaviour
{
    public const string Scene = "Chapter02_Rockwell_3D";
    public AnimationClip idle;
    static bool requested;
    public static bool Active {get; private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){requested=false;Active=false;Paused=false;}
    public static bool Begin()
    {
        if(!SceneTransition.CanLoad(Scene))return false;
        requested=true;
        if(SceneTransition.TryLoad(Scene))return true;
        requested=false;
        return false;
    }
    public static void Attach(RockwellCoastalScenery coast)
    {
        if(!requested)return;
        requested=false;
        var prefab=Resources.Load<SeaPrologue>("CoastalEncounter");
        if(!prefab){Debug.LogError("Missing CoastalEncounter");return;}
        var encounter=Instantiate(prefab);
        encounter.coast=coast;
        Active=true;
    }
    RockwellCoastalScenery coast;
    PlayableGraph pose;
    Vector3 site,origin;
    readonly Quaternion toBeach=Quaternion.Euler(0,-90,0);
    Vector3 World(float x,float y,float z)=>origin+toBeach*new Vector3(x,y,z);
    public GameObject giant;
    public Shader water, lit, ink;
    public float speed=7, acceleration=4, steering=65, hold=2;
    public enum Beat { Sailing, Arrival, Search, Recognition, Black }
    public Beat State { get; private set; }
    float age, velocity, yaw;
    public static bool Paused {get; private set;}
    bool paused;
    Camera cam;
    Transform boat, visitor, flare, hull;
    Light flash;
    readonly Transform[] spray=new Transform[44];
    void Splash(float t)
    {
        for(int i=0;i<spray.Length;i++){
            float a=i*2.39996f;
            var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            float height=3+6*Mathf.Abs(Mathf.Sin(i*13.4f));
            float distance=4+(i%7)*1.3f;
            var drop=spray[i];
            drop.localPosition=outward*(2+t*distance)+Vector3.up*(4*height*t*(1-t)-.3f);
            drop.up=outward*distance+Vector3.up*(4*height*(1-2*t));
            float radius=(1-t)*(.46f+i%4*.21f);
            drop.localScale=new Vector3(radius,(1-t)*(1+height*.46f),radius);
        }
    }
    EncounterEyes eyes;

    readonly List<Material> materials = new();
    readonly Color orange = new Color(1,.44f,.14f);
    Material Paint(Shader shader, Color color)
    {
        var m = new Material(shader==lit?GiantAppearance.Shared.metal.shader:shader);
        if(shader==lit)RockwellRoadside.Style(m);
        materials.Add(m);
        if(m.HasProperty("_BaseColor")) m.color=color;
        return m;
    }
    Transform Shape(string label, PrimitiveType type, Vector3 pos, Vector3 size, Material paint, Transform parent=null)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=label;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=size;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial=paint;
        return go.transform;
    }
    void Start()
    {
        if(!coast){enabled=false;return;}
        var rig=FindFirstObjectByType<RockwellPlayerRig>();
        cam=Camera.main;
        if(!rig || !cam || !rig.BeginCinematic()){
            Active=false; enabled=false;
            if(StoryArchive.Replay!=null)StoryArchive.ExitReplay();
            else ForestChapter.Begin();
            return;
        }
        rig.Giant.SetActive(false);
        rig.Hogarth.SetActive(false);
        var ui=FindFirstObjectByType<ChapterPresentation>();
        if(ui)ui.Overlay.enabled=false;
        FindFirstObjectByType<RockwellDayNight>().BeginPreview(true);
        SetPaused(false);
        cam.fieldOfView=49;
        origin=coast.OpenWater;
        site=World(0,0,36);
        storm=gameObject.AddComponent<AtlanticStorm>();
        storm.Build(cam,origin);
        ShowControls();
        boat=new GameObject("Fishing boat").transform;
        boat.SetPositionAndRotation(origin,toBeach);
        hull=new GameObject("Waterline").transform;
        hull.SetParent(boat,false);
        var vessel=Instantiate(Resources.Load<GameObject>("PeriodCast/Fisher_Boat"),hull,false);
        // The imported bow points down local X. Center the keel over the wave sampler.
        vessel.transform.SetLocalPositionAndRotation(new Vector3(0,-.08f,-.29f),Quaternion.Euler(0,90,0));
        foreach(var c in vessel.GetComponentsInChildren<Collider>(true))c.enabled=false;
        SeatCaptain();
        flare=new GameObject("Atlantic spray").transform;
        var foam=Paint(ink,new Color(.72f,.81f,.94f));
        var shadow=Paint(ink,new Color(.31f,.42f,.60f));
        for(int i=0;i<spray.Length;i++)
            spray[i]=Shape("Foam",PrimitiveType.Sphere,Vector3.zero,Vector3.one,i%3==0?shadow:foam,flare);
        flash=flare.gameObject.AddComponent<Light>();flash.range=16;flash.color=orange;
        flare.gameObject.SetActive(false);
        visitor=new GameObject("Rockwell • False beacon").transform;
        visitor.gameObject.SetActive(false);
        var model=Instantiate(giant,visitor);
        model.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var b in model.GetComponentsInChildren<Behaviour>(true)) b.enabled=false;
        var animator=model.GetComponentInChildren<Animator>(true);
        animator.enabled=true;
        animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
        var bounds=GiantAppearance.Geometry(model.transform);
        GiantAppearance.Shared.Finish(model.transform,true);
        float scale=GiantAppearance.Shared.height/Mathf.Max(.1f,bounds.size.y);
        model.transform.localPosition=-new Vector3(bounds.center.x,bounds.max.y,bounds.center.z)*scale;
        model.transform.localScale*=scale;
        eyes=visitor.gameObject.AddComponent<EncounterEyes>();eyes.Bind(model.transform,true);
        eyes.Submerged=true;
        // Hide every renderer, including rigid panels. Keep the rig sampling underwater.
        hiddenHull=model.GetComponentsInChildren<Renderer>(true);
        previousVisibility=System.Array.ConvertAll(hiddenHull,r=>r.forceRenderingOff);
        foreach(var r in hiddenHull)r.forceRenderingOff=true;
        var night=Paint(Shader.Find("Universal Render Pipeline/Unlit"),new Color(.013f,.019f,.029f));
        incoming=Shape("Unidentified mass",PrimitiveType.Sphere,Vector3.zero,new Vector3(12,5.6f,7),night,transform);
        incoming.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        incoming.position=site+toBeach*new Vector3(-15,14,0);
        eyes.intensity=8;
        eyes.Illuminate(hull);
        visitor.SetPositionAndRotation(site-Vector3.up*35,Quaternion.Euler(0,132,0));
        visitor.gameObject.SetActive(true);
        animator.runtimeAnimatorController=null;
        pose=PlayableGraph.Create("Rockwell water idle");
        var clip=AnimationClipPlayable.Create(pose,idle);
        clip.SetSpeed(.28);
        AnimationPlayableOutput.Create(pose,"Idle",animator).SetSourcePlayable(clip);
        pose.Play();
        pose.Evaluate(0);
        eyes.Express(EncounterEyes.Mood.Neutral,0);
        if(StoryArchive.Replay=="window")
        {
            Enter(Beat.Black);
            StartCoroutine(WindowEncounter());
        }
    }
    AtlanticStorm storm;
    Transform incoming;
    Renderer[] hiddenHull;
    bool[] previousVisibility;
    GameObject prompts;
    float orbitYaw, orbitPitch=10f;

    void SurfaceVisitor()
    {
        for(int i=0;i<hiddenHull.Length;i++)
            if(hiddenHull[i])hiddenHull[i].forceRenderingOff=previousVisibility[i];
        eyes.Submerged=false;
    }

    void ShowControls()
    {
        prompts=new GameObject("Boat controls",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        prompts.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=prompts.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.matchWidthOrHeight=.5f;
        var root=new GameObject("Helm",typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(prompts.transform,false);
        root.anchorMin=root.anchorMax=Vector2.zero;
        root.anchoredPosition=new Vector2(205,72);
        ControlTile.Make(root,ControlTile.Key.Move,new Vector2(-115,0),84);
        ControlTile.Make(root,ControlTile.Key.Arrows,new Vector2(30,0),84);
        ControlTile.Make(root,ControlTile.Key.Escape,new Vector2(146,-14),53);
        Portrait();
        prompts.SetActive(StoryArchive.Replay==null);
    }

    readonly ComicPause panel=new();
    float pauseScale=1;
    void SetPaused(bool value)
    {
        if(value!=paused)
        {
            if(value)pauseScale=Time.timeScale;
            Time.timeScale=value?0:pauseScale;
        }
        Paused=paused=value;
        Cursor.lockState=value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible=value;
    }

    void OrbitBoat()
    {
        var mouse=Mouse.current;
        if(mouse!=null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState!=CursorLockMode.Locked)
            SetPaused(false);
        if(mouse!=null && StoryArchive.Replay==null && Cursor.lockState==CursorLockMode.Locked)
        {
            Vector2 delta=mouse.delta.ReadValue();
            orbitYaw=Mathf.Repeat(orbitYaw+delta.x*.14f+180,360)-180;
            orbitPitch=Mathf.Clamp(orbitPitch-delta.y*.12f,1,68);
            if(mouse.middleButton.wasPressedThisFrame){orbitYaw=0;orbitPitch=15;}
        }
        Vector3 focus=boat.position+Vector3.up*1.65f;
        Quaternion view=boat.rotation*Quaternion.Euler(orbitPitch,orbitYaw,0);
        cam.transform.SetPositionAndRotation(focus-view*Vector3.forward*6.6f,view);
    }

    void Enter(Beat next){age=0;State=next;}
    void Shot(Vector3 from,Vector3 to){cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));}
    void Update()
    {
        var k=Keyboard.current;
        if(bedroomShot)return;
        if(State!=Beat.Black && GameControls.PausePressed){
            if(StoryArchive.Replay!=null){StoryArchive.ExitReplay();return;}
            if(!paused || !panel.Back())SetPaused(!paused);
        }
        if(pose.IsValid()){if(paused && pose.IsPlaying())pose.Stop();else if(!paused && !pose.IsPlaying())pose.Play();}
        if(paused || State==Beat.Black && SceneTransition.IsLoading)return;
        float dt=Time.deltaTime;
        age+=dt;
        if(State!=Beat.Recognition)eyes.Express(EncounterEyes.Mood.Neutral,State==Beat.Search || (State==Beat.Arrival && !eyes.Submerged) ? 1:0);
        hull.localPosition=Vector3.up*storm.Wave(boat.position);
        hull.localRotation=Quaternion.Euler(5*Mathf.Sin(Time.time*1.9f),0,6*Mathf.Cos(Time.time*1.6f));
        if(State==Beat.Sailing||State==Beat.Arrival||State==Beat.Search)
        {
            float throttle=k==null?0:(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
            float turn=k==null?0:(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
            if(StoryArchive.Replay!=null){turn=0;throttle=State==Beat.Search?1:0;}
            velocity=Mathf.MoveTowards(velocity,speed*throttle,dt*acceleration);
            yaw+=turn*dt*steering;
            boat.rotation=toBeach*Quaternion.Euler(0,yaw,0);
            var target=boat.position+boat.forward*velocity*dt;
            var local=Quaternion.Inverse(toBeach)*(target-origin);
            if(Mathf.Abs(local.x)>26||local.z < -12||local.z>46)velocity=0;
            else boat.position=target;
            Pilot(turn);
            OrbitBoat();
            if(State==Beat.Sailing) Enter(Beat.Arrival);
            // Test the waterline against the hull capsule, including side and stern impacts.
            var offset=boat.InverseTransformPoint(site);
            offset.z-=Mathf.Clamp(offset.z,-1.5f,1.5f);
            if(State==Beat.Search && offset.sqrMagnitude<=3.35f*3.35f)
            {
                prompts.SetActive(false);
                approach=(site-boat.position).normalized;
                Enter(Beat.Recognition);
                velocity=0;
                flare.gameObject.SetActive(true);
                flare.position=boat.position+approach*1.6f;
            }
        }
        if(State==Beat.Arrival)
        {
            const float impact=1.5f;
            float u=Mathf.Clamp01(age/impact);
            float hit=age-impact;
            if(hit<0)
            {
                incoming.rotation=toBeach*Quaternion.Euler(0,0,-12-29*u);
                incoming.position=site+toBeach*new Vector3(-15*(1-u),11*(1-u*u)+3,0);
            }
            else
            {

                if(hit<.38f)incoming.position=site+Vector3.up*(3-10*hit/.38f);
                else if(incoming) {Destroy(incoming.gameObject);incoming=null;}
                float rise=Mathf.SmoothStep(0,1,(hit-.65f)/2f);
                visitor.rotation=Quaternion.LookRotation(boat.position-site);
                visitor.position=site+Vector3.up*Mathf.Lerp(-13,7,rise);
                if(eyes.Submerged && visitor.position.y>=site.y+storm.Wave(site))SurfaceVisitor();
                float crest=Mathf.Clamp01(hit/1.35f);
                flare.gameObject.SetActive(crest<1);
                flare.position=site;
                if(crest<1)Splash(crest);
                flash.intensity=400*(1-crest);
                if(hit>2.65f)
                {
                    visitor.position=site+Vector3.up*7;
                    Enter(Beat.Search);
                }
            }
        }
        else if(State==Beat.Search)
        {
            visitor.rotation=Quaternion.RotateTowards(visitor.rotation,Quaternion.LookRotation(boat.position-site),60*dt);
            visitor.position=site+Vector3.up*(7+storm.Wave(site)*.32f);
            return;
        }
        else if(State==Beat.Recognition)
        {
            float impact=Mathf.Clamp01(age/.85f);
            Splash(impact);
            flare.gameObject.SetActive(impact<1);
            hull.localRotation=Quaternion.Euler(-14*(1-impact),0,11*Mathf.Sin(impact*Mathf.PI));
            eyes.Express(EncounterEyes.Mood.Surprised,1);
            var side=Vector3.Cross(Vector3.up,approach);
            if(skipper)CaptainShot(side);
            else Shot(site-approach*15+side*7+Vector3.up*(3+Mathf.Sin(age*48)*.35f*(1-impact)),site+Vector3.up*3);
            if(!photographed && age>.18f){photographed=true;StoryArchive.Photograph(cam,"atlantic");}
            if(age>RecognitionDuration){
                Enter(Beat.Black);
                if(StoryArchive.Replay==null)StartCoroutine(WindowEncounter());
            }
        }
        else if(age>Mathf.Max(hold,2.65f)){
            bool preview=StoryArchive.Replay!=null;
            StoryArchive.Complete("atlantic");
            if(preview)return;
            // Do not reload the open world through the free-roam entrance.
            storm.enabled=false;
            FindFirstObjectByType<RockwellRoadside>().BeginForestHere();
            Destroy(boat.gameObject);
            Destroy(visitor.gameObject);
            Destroy(flare.gameObject);
            Destroy(prompts);
            Destroy(timeCard,.1f);
            Destroy(gameObject);
        }
    }
    // The kitchen and staircase live in the same additive interior as the window shot.
    System.Collections.IEnumerator Supper(Transform set, Animator boy)
    {
        var source=Resources.Load<GameObject>("MeshyCast/Annie");
        if(!source || !boy.isHuman)yield break;
        var mother=Instantiate(source,set,false).GetComponent<Animator>();
        if(mother.TryGetComponent<Rigidbody>(out var displayBody))displayBody.detectCollisions=false;
        if(mother.TryGetComponent<CapsuleCollider>(out var displayShape))displayShape.enabled=false;
        if(!mother || !mother.isHuman)yield break;
        var window=boy.transform.position;
        var floorOffset=Vector3.up*(window.y-set.position.y-3.24f);
        var oldCull=boy.cullingMode;
        boy.cullingMode=mother.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var place=set.position;
        var food=Paint(Shader.Find("Universal Render Pipeline/Lit"),new Color(.83f,.32f,.09f));
        var silver=Paint(Shader.Find("Universal Render Pipeline/Lit"),new Color(.8f,.84f,.9f));
        Transform Bone(Animator a,HumanBodyBones b)=>a.GetBoneTransform(b);
        void Aim(Animator a,HumanBodyBones from,HumanBodyBones to,Vector3 dir){
            var joint=Bone(a,from);
            joint.rotation=Quaternion.FromToRotation(Bone(a,to).position-joint.position,dir)*joint.rotation;
        }
        void Seat(Animator a,float x){
            a.transform.SetPositionAndRotation(place+new Vector3(x,0,1.88f),Quaternion.identity);
            a.Update(0);
            a.enabled=false;
            a.transform.position+=place+new Vector3(x,.64f,1.89f)-Bone(a,HumanBodyBones.Hips).position;
            foreach(bool l in new[]{true,false}){
                var hip=l?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg;
                var knee=l?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg;
                var foot=l?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot;
                var rest=Bone(a,foot).rotation;
                Aim(a,hip,knee,new Vector3(l?-.1f:.1f,-.1f,1));
                Aim(a,knee,foot,Vector3.down);
                Bone(a,foot).rotation=rest;
            }
            Aim(a,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,new Vector3(-.25f,-.8f,.8f));
            Aim(a,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,new Vector3(.3f,.21f,1));
            Shape("Supper",PrimitiveType.Sphere,new Vector3(x,.925f,2.77f),new Vector3(.32f,.09f,.29f),food,set);
        }
        Seat(mother,-2.9f);
        Seat(boy,-1.42f);
        var spoons=new Transform[2];
        for(int i=0;i<2;i++){
            spoons[i]=Shape("Spoon",PrimitiveType.Capsule,Vector3.zero,new Vector3(.014f,.085f,.014f),silver,set);
            Shape("Bowl",PrimitiveType.Sphere,Vector3.up*1.03f,new Vector3(3,.45f,1.2f),silver,spoons[i]);
        }
        var looks=new[]{Bone(mother,HumanBodyBones.Head).rotation,Bone(boy,HumanBodyBones.Head).rotation};
        bool Skip()=>Keyboard.current?.spaceKey.wasPressedThisFrame==true || (StoryArchive.Replay=="window" && GameControls.PausePressed);
        cam.fieldOfView=43;
        for(float t=0;t<4.4f;t+=Time.deltaTime){
            if(Skip())break;
            for(int i=0;i<2;i++){
                var a=i==0?mother:boy;
                float bite=Mathf.Pow(Mathf.Max(0,Mathf.Sin((t-i*1.45f)*1.8f)),2);
                float glance=Mathf.SmoothStep(0,1,(t-2.85f)*1.7f);
                Bone(a,HumanBodyBones.Head).rotation=Quaternion.Euler(12-11*glance+4*bite,(i==0?38:-38)*glance,0)*looks[i];
                Aim(a,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,new Vector3(.18f,-.67f,.8f));
                Aim(a,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,Vector3.Lerp(new Vector3(-.36f,.15f,1),new Vector3(-.47f,1,-.25f),bite));
                var dir=Vector3.Lerp(new Vector3(-.35f,-.32f,1),new Vector3(-.45f,.37f,-.55f),bite).normalized;
                spoons[i].SetPositionAndRotation(Bone(a,HumanBodyBones.RightHand).position+dir*.083f,Quaternion.FromToRotation(Vector3.up,dir));
            }
            Shot(place+new Vector3(-2.44f+.1f*t,1.64f,4.46f-.06f*t),place+new Vector3(-2.16f,1.115f,1.97f));
            yield return null;
        }
        foreach(var spoon in spoons)spoon.gameObject.SetActive(false);
        var stand=place+floorOffset+new Vector3(-.86f,0,1.84f);
        var seated=boy.transform.position;
        for(float t=0;t<.52f;t+=Time.deltaTime){
            float u=Mathf.SmoothStep(0,1,t/.52f);
            boy.transform.position=Vector3.Lerp(seated,stand,u);
            boy.transform.rotation=Quaternion.Euler(0,90*u,0);
            Aim(boy,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,Vector3.Slerp(boy.transform.forward,Vector3.down,u));
            Aim(boy,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,Vector3.Slerp(boy.transform.forward,Vector3.down,u));
            yield return null;
        }
        boy.enabled=true;
        boy.Rebind();
        boy.SetBool("IsGrounded",true);
        boy.SetFloat("Speed",.52f);
        var points=new[]{new Vector3(-.86f,0,1.84f),new Vector3(.61f,0,1.6f),
            new Vector3(3.51f,0,-3.04f),new Vector3(3.51f,3.24f,2.72f),
            new Vector3(3.44f,3.24f,3.44f),new Vector3(-.72f,3.24f,3.63f),new Vector3(-.72f,3.24f,4.92f)};
        for(int i=0;i<points.Length-1;i++){
            var delta=points[i+1]-points[i];
            var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up));
            float duration=delta.magnitude/(i==2?2.1f:2.55f);
            for(float t=0;t<duration;t+=Time.deltaTime){
                if(Skip()){i=points.Length;break;}
                var p=place+points[i]+delta*(t/duration);
                boy.transform.SetPositionAndRotation(p+floorOffset,Quaternion.RotateTowards(boy.transform.rotation,facing,520*Time.deltaTime));
                cam.fieldOfView=53;
                if(i==0)Shot(place+new Vector3(.95f,1.36f,3.32f),p+Vector3.up*.83f);
                else if(i==2)Shot(p+new Vector3(.51f,1.54f,-Mathf.Min(1.82f,1.7f+t)),p+Vector3.up*.79f);
                else Shot(place+new Vector3(.62f,4.89f,1.15f),p+Vector3.up*.81f);
                yield return null;
            }
            // Cut across the intervening hall to the foot of the stairs.
            if(i==0)i++;
        }
        boy.SetFloat("Speed",0);
        boy.transform.SetPositionAndRotation(window,Quaternion.identity);
        boy.cullingMode=oldCull;
    }

    bool bedroomShot;

    System.Collections.IEnumerator WindowEncounter()
    {
        bedroomShot=true;
        cam.fieldOfView=49;
        bool replayWindow=StoryArchive.Replay=="window";
        while(SceneTransition.IsLoading) yield return null;
        storm.enabled=false;
        var rig=FindFirstObjectByType<RockwellPlayerRig>();
        if(rig && Application.CanStreamedLevelBeLoaded(AnnieDiner.House))
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(AnnieDiner.House,UnityEngine.SceneManagement.LoadSceneMode.Additive);
            var room=UnityEngine.SceneManagement.SceneManager.GetSceneByName(AnnieDiner.House);
            if(room.isLoaded)
            {
                var set=room.GetRootGameObjects()[0].transform;
                set.position=new Vector3(-258,350,85);
                var boy=rig.Hogarth;
                var body=boy.GetComponent<CharacterController>();
                var oldPosition=boy.transform.position;
                var oldRotation=boy.transform.rotation;
                bool collision=body.enabled;
                body.enabled=false;
                boy.transform.SetPositionAndRotation(set.position+new Vector3(-.72f,4.09f,4.92f),Quaternion.identity);
                boy.SetActive(true);
                boy.GetComponent<HogarthMovement>().enabled=false;
                var actor=boy.GetComponent<Animator>();
                actor.SetFloat("Speed",0);
                actor.SetBool("IsGrounded",true);
                var head=actor.isHuman?actor.GetBoneTransform(HumanBodyBones.Head):null;
                var oldNear=cam.nearClipPlane;
                var oldFov=cam.fieldOfView;
                cam.nearClipPlane=.045f;
                yield return Supper(set,actor);
                var shader=Shader.Find("Universal Render Pipeline/Unlit");
                var core=Paint(shader,new Color(3,1.8f,.55f));
                var rock=Shape("Falling star",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.18f,core,set);
                var streak=rock.gameObject.AddComponent<LineRenderer>();
                streak.sharedMaterial=Paint(shader,new Color(1,.32f,.074f));
                streak.positionCount=2;
                streak.startWidth=.152f;
                streak.endWidth=.003f;
                var glow=rock.gameObject.AddComponent<Light>();
                glow.type=LightType.Point;
                glow.range=7;
                glow.color=orange;
                var flashPoint=new GameObject("Passing glow").AddComponent<Light>();
                flashPoint.transform.SetParent(set,false);
                flashPoint.type=LightType.Point;
                flashPoint.range=4.5f;
                flashPoint.color=new Color(1,.49f,.12f);
                yield return null;
                bool captured=false;
                for(float t=0;t<6.45f;t+=Time.deltaTime)
                {
                    if(!captured && t>2.6f){ captured=true; StoryArchive.Photograph(cam,"window"); }
                    if(replayWindow && GameControls.PausePressed)break;
                    if(t>1 && Keyboard.current?.spaceKey.wasPressedThisFrame==true)break;
                    float fall=Mathf.SmoothStep(0,1,(t-.86f)/3.7f);
                    var path=new Vector3(5.8f,7.23f,8.85f);
                    var end=new Vector3(-1.63f,4.28f,8.85f);
                    rock.localPosition=Vector3.Lerp(path,end,fall);
                    streak.SetPosition(0,rock.position);
                    streak.SetPosition(1,rock.position+(path-end).normalized*Mathf.Min(2.6f,fall*9));
                    rock.gameObject.SetActive(fall>0 && fall<1);
                    float pulse=Mathf.Sin(fall*Mathf.PI);
                    glow.intensity=pulse*7;
                    flashPoint.transform.localPosition=new Vector3(1.7f-fall*3,5.25f,5.61f);
                    flashPoint.intensity=2.1f*pulse+Mathf.Max(0,1-Mathf.Abs(t-4.45f)*4)*4;
                    float turn=Mathf.SmoothStep(0,1,(t-5.3f)/1.07f);
                    boy.transform.rotation=Quaternion.Euler(0,Mathf.Lerp(14,-18,fall)+turn*173,0);
                    var face=head?head.position:boy.transform.position+Vector3.up*.57f;
                    if(t<4.52f)
                    {
                        cam.fieldOfView=51;
                        var eye=set.position+new Vector3(-.46f+.12f*t,4.93f,2.25f+.2f*t);
                        Shot(eye,set.position+new Vector3(.33f-fall*.55f,5.17f,6));
                    }
                    else
                    {
                        cam.fieldOfView=45;
                        Shot(face+new Vector3(.72f,.09f,.77f),face+Vector3.up*.055f);
                    }
                    yield return null;
                }
                boy.SetActive(false);
                boy.transform.SetPositionAndRotation(oldPosition,oldRotation);
                body.enabled=collision;
                cam.nearClipPlane=oldNear;
                cam.fieldOfView=oldFov;
                yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(room);
            }
        }
        if(replayWindow){StoryArchive.ExitReplay();yield break;}
        GameSlots.Checkpoint(GameSlots.Chapter.Forest);
        timeCard=ComicTimeCard.Show("ROCKWELL FOREST","LATER THAT NIGHT...");
        Enter(Beat.Black);
        bedroomShot=false;
    }

    GameObject timeCard;
    bool photographed;
    Vector3 approach;
    void OnGUI()
    {
        GUI.skin.font=ComicType.Shared.letters;
        if(paused){panel.Draw(SetPaused);return;}
        if(State==Beat.Search || State==Beat.Arrival)
        {
            float bearing=Vector3.SignedAngle(boat.forward,site-boat.position,Vector3.up);
            string direction=Mathf.Abs(bearing)<6?"AHEAD":bearing<0?"LEFT":"RIGHT";
            var label=new GUIStyle(GUI.skin.box){font=ComicType.Shared.letters,fontSize=16,alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(Screen.width*.5f-230,22,460,38),$"FOLLOW THE LIGHT    {direction}    {Vector3.Distance(boat.position,site):0} M",label);
            GUI.Box(new Rect(22,Screen.height-30,340,26),"STEER    /    MOUSE TO LOOK    /    PAUSE");
            return;
        }
        if(State!=Beat.Recognition || age<RecognitionDuration-.65f)return;
        GUI.color=new Color(0,0,0,State==Beat.Black?1:Mathf.Clamp01((age-RecognitionDuration+.65f)/.65f));
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void OnDestroy(){if(paused)Time.timeScale=pauseScale;Paused=false;Active=false;if(pose.IsValid())pose.Destroy();foreach(var m in materials)Destroy(m);}
}
