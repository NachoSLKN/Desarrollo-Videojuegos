using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DefaultExecutionOrder(150)]
public sealed class SeaPrologue : MonoBehaviour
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
        origin=coast.LighthouseLandmark.position+new Vector3(58,-4.95f,-4);
        site=World(0,0,36);
        var white=Paint(ink,new Color(1,.88f,.58f)*2);
        var dark=Paint(lit,new Color(.13f,.16f,.24f));
        var cream=Paint(lit,new Color(.82f,.75f,.63f));
        var red=Paint(lit,orange);
        storm=gameObject.AddComponent<AtlanticStorm>();
        storm.Build(cam,origin);
        ShowControls();
        boat=new GameObject("Fishing boat").transform;
        boat.SetPositionAndRotation(origin,toBeach);
        hull=new GameObject("Waterline").transform;
        hull.SetParent(boat,false);
        Shape("Keel",PrimitiveType.Sphere,Vector3.zero,new Vector3(2.6f,1.45f,5.6f),red,hull);
        Shape("Deck",PrimitiveType.Cube,Vector3.up*.51f,new Vector3(2,.25f,3.9f),dark,hull);
        Shape("Cabin",PrimitiveType.Cube,new Vector3(0,1,.4f),new Vector3(1.48f,1,1.6f),cream,hull);
        Shape("Window",PrimitiveType.Cube,new Vector3(0,1.17f,-.42f),new Vector3(1.2f,.37f,.04f),white,hull);
        Shape("Roof",PrimitiveType.Cube,new Vector3(0,1.54f,.4f),new Vector3(1.85f,.15f,1.95f),red,hull);
        Shape("Stack",PrimitiveType.Cylinder,new Vector3(.43f,1.94f,.7f),new Vector3(.36f,.44f,.36f),dark,hull);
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
        eyes=visitor.gameObject.AddComponent<EncounterEyes>();eyes.Bind(model.transform);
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
        cam.transform.SetPositionAndRotation(focus-view*Vector3.forward*9,view);
    }

    void Enter(Beat next){age=0;State=next;}
    void Shot(Vector3 from,Vector3 to){cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));}
    void Update()
    {
        var k=Keyboard.current;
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
                coast.FollowSplash(visitor,site);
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
            Shot(site-approach*15+side*7+Vector3.up*(3+Mathf.Sin(age*48)*.35f*(1-impact)),site+Vector3.up*3);
            if(!photographed && age>.18f){photographed=true;StoryArchive.Photograph(cam,"atlantic");}
            if(age>1.3f){
                Enter(Beat.Black);
                if(StoryArchive.Replay==null)
                {
                    GameSlots.Checkpoint(GameSlots.Chapter.Forest);
                    timeCard=ComicTimeCard.Show("ROCKWELL FOREST","SEVERAL DAYS LATER...");
                }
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
        if(State!=Beat.Recognition || age<.8f)return;
        GUI.color=new Color(0,0,0,State==Beat.Black?1:Mathf.Clamp01((age-.8f)/.5f));
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void OnDestroy(){if(paused)Time.timeScale=pauseScale;Paused=false;Active=false;if(pose.IsValid())pose.Destroy();foreach(var m in materials)Destroy(m);}
}
