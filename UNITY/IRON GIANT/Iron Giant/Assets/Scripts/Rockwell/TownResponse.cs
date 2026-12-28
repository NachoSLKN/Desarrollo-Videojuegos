using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public sealed partial class TownResponse : MonoBehaviour
{
    readonly List<GameObject> patrols=new();
    readonly List<ThrowableVehicle> convoy=new();
    RockwellPlayerRig rig;
    RockwellReassembly recovery;
    RockwellCoastalScenery coast;
    Vector3 origin;
    int chaos;
    float lastEvent=-10;
    bool deployed;
    OffshorePatrol fleet;
    Transform general,radio;
    Transform Officer(string role){
        var model=Resources.Load<GameObject>("MeshyCast/"+role);
        if(!model)return null;
        return Instantiate(model,transform,false).transform;
    }
    void MoveStaff(float stop,float progress){
        void Move(Transform person,float lane,float offset){
            if(!person)return;
            person.position=Road(lane,stop+offset+3.6f*(1-progress));
            person.rotation=Quaternion.Euler(0,180+12*progress,0);
            person.GetComponent<Animator>().SetFloat("Speed",.5f*(1-Mathf.SmoothStep(0,1,(progress-.8f)*5)));
        }
        Move(general,3.8f,-2);
        Move(radio,4.85f,-1.62f);
    }
    public bool Arriving {get;private set;}

    public void Bind(RockwellPlayerRig player,RockwellReassembly health,RockwellCoastalScenery terrain,Vector3 city)
    {
        rig=player;recovery=health;coast=terrain;origin=city;
        StreetSignals.Raised+=Incident;
    }

    public void Register(GameObject actor)
    {
        patrols.Add(actor);
        actor.SetActive(false);
    }
    void OnDestroy()
    {
        StreetSignals.Raised-=Incident;
    }

    void Incident(Component source,StreetSignals.Kind kind,Vector3 point)
    {
        if(!source || source.gameObject.scene!=gameObject.scene || !rig || rig.IsCinematic ||
           ForestChapter.Active || SeaPrologue.Active || recovery.BlocksWorldReset || source is RockwellReassembly ||
           source is MilitaryPatrol || kind is not (StreetSignals.Kind.Collapse or StreetSignals.Kind.Blast or StreetSignals.Kind.Shot))return;
        Vector3 p=point-origin;
        if(p.x < -165 || p.x>65 || p.z < -58 || p.z>86)return;
        if(Time.time-lastEvent<.36f)return;
        if(Time.time-lastEvent>20)chaos=0;
        lastEvent=Time.time;
        chaos+=kind==StreetSignals.Kind.Shot?1:2;
    }

    void Update()
    {
        if(!rig || !recovery || Time.timeScale<=0 || Arriving || ForestChapter.Active || SeaPrologue.Active)return;
        if(deployed && (recovery.BlocksWorldReset || Time.time-lastEvent>55))
        {
            foreach(var actor in patrols)actor.SetActive(false);
            foreach(var tank in convoy)if(tank && tank.Available)Destroy(tank.gameObject);
            convoy.Clear();
            if(fleet)Destroy(fleet.gameObject);
            if(general)Destroy(general.gameObject);
            if(radio)Destroy(radio.gameObject);
            deployed=false;
            chaos=0;
        }
        if(!deployed && StartRailStory())return;
        if(GameSlots.HasStorySlot && railStage<3)return;
        if(deployed || chaos<4 || rig.IsCinematic || recovery.BlocksWorldReset || !rig.Giant ||
            rig.Giant.TryGetComponent<GiantVehicleThrow>(out var grab) && grab.Busy)return;
        var cam=Camera.main;
        if(cam && rig.BeginCinematic())StartCoroutine(Arrival(cam));
    }

    Vector3 Road(float x,float z)=>origin+new Vector3(x,coast.FloorHeight(x,z)+.08f,z);

    IEnumerator Arrival(Camera cam)
    {
        deployed=Arriving=true;
        fleet=new GameObject("Rockwell naval patrol").AddComponent<OffshorePatrol>();
        fleet.transform.SetParent(transform,false);
        fleet.Deploy(origin);
        var previous=cam.transform.position;
        var rotation=cam.transform.rotation;
        var fov=cam.fieldOfView;
        var ui=GetComponentInParent<ChapterPresentation>();
        bool overlay=ui && ui.Overlay.enabled;
        if(ui)ui.Overlay.enabled=false;
        for(int i=0;i<2;i++)convoy.Add(Tank(i));
        foreach(var actor in patrols)actor.SetActive(true);
        var playerPosition=rig.Giant.transform.position-origin;
        float stop=Mathf.Clamp(playerPosition.z+8,-17,27);
        general=Officer("Rogard");
        radio=Officer("RadioOperator");
        for(float t=0;t<5.6f;t+=Time.deltaTime)
        {
            float u=Mathf.SmoothStep(0,1,t/5.6f);
            float z=Mathf.Lerp(stop+19,stop,u);
            convoy[0].transform.position=Road(-1.5f,z);
            convoy[1].transform.position=Road(1.5f,z+7);
            var focus=convoy[0].transform.position+Vector3.up*1.35f;
            Vector3 eye;
            MoveStaff(stop,Mathf.Clamp01(t/2.6f));
            if(t<1.95f && general && radio){
                focus=(general.position+radio.position)*.5f+Vector3.up*1.29f;
                eye=focus+new Vector3(-.92f,.08f,-3.3f+t*.25f);
                cam.fieldOfView=39;
            }
            else if(t<2.6f)
            {
                eye=focus+new Vector3(4.5f,1.1f+t*.67f,-9+t*.72f);
                cam.fieldOfView=50;
            }
            else
            {
                var target=rig.Giant.transform.position+Vector3.up*2;
                var dir=Vector3.ProjectOnPlane(target-focus,Vector3.up).normalized;
                eye=focus-dir*10+Vector3.up*(7+3*u)+Vector3.right*2;
                focus=Vector3.Lerp(focus,target,.38f);
                cam.fieldOfView=62;
            }
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            if(t>.4f && (GameControls.PausePressed || Keyboard.current?.spaceKey.wasPressedThisFrame==true))break;
            yield return null;
        }
        MoveStaff(stop,1);
        for(int i=0;i<convoy.Count;i++)
        {
            var tank=convoy[i];
            tank.transform.position=Road(i==0?-1.5f:1.5f,stop+7*i);
            tank.GetComponent<BoxCollider>().enabled=true;
        }
        cam.fieldOfView=fov;
        cam.transform.SetPositionAndRotation(previous,rotation);
        if(ui)ui.Overlay.enabled=overlay;
        rig.EndCinematic();
        Arriving=false;
        lastEvent=Time.time;
        StreetSignals.Emit(this,StreetSignals.Kind.Hit,rig.Giant.transform.position);
    }

    ThrowableVehicle Tank(int index)
    {
        var root=new GameObject("Rockwell tank "+(index+1));
        root.transform.SetParent(transform,false);
        root.transform.rotation=Quaternion.Euler(0,180,0);
        // Centre the hull between the tracks. Leave the projecting muzzle outside the pickup box.
        const float scale=.76f;
        var model=Instantiate(Resources.Load<GameObject>("RockwellLeopard2"),root.transform,false);
        model.transform.localScale*=scale;
        model.transform.localPosition=new Vector3(0,-.05f,.99f)*scale;
        var body=root.AddComponent<Rigidbody>();
        body.isKinematic=true;body.mass=5500;
        var box=root.AddComponent<BoxCollider>();
        box.size=new Vector3(3.76f,3.39f,7.74f)*scale;box.center=Vector3.up*(box.size.y*.5f);box.enabled=false;
        var item=root.AddComponent<ThrowableVehicle>();
        item.Bind(body,box,true);
        root.AddComponent<FractureBurn>().vehicle=true;
        return item;
    }
}
