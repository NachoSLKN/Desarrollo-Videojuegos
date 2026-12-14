using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public sealed class TownResponse : MonoBehaviour
{
    readonly List<GameObject> patrols=new();
    readonly List<ThrowableVehicle> convoy=new();
    readonly List<Material> paint=new();
    RockwellPlayerRig rig;
    RockwellReassembly recovery;
    RockwellCoastalScenery coast;
    Vector3 origin;
    int chaos;
    float lastEvent=-10;
    bool deployed;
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
        foreach(var material in paint)Destroy(material);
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
            deployed=false;
            chaos=0;
        }
        if(deployed || chaos<4 || rig.IsCinematic || recovery.BlocksWorldReset || !rig.Giant ||
            rig.Giant.TryGetComponent<GiantVehicleThrow>(out var grab) && grab.Busy)return;
        var cam=Camera.main;
        if(cam && rig.BeginCinematic())StartCoroutine(Arrival(cam));
    }

    Vector3 Road(float x,float z)=>origin+new Vector3(x,coast.FloorHeight(x,z)+.08f,z);

    IEnumerator Arrival(Camera cam)
    {
        deployed=Arriving=true;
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
        for(float t=0;t<5.6f;t+=Time.deltaTime)
        {
            float u=Mathf.SmoothStep(0,1,t/5.6f);
            float z=Mathf.Lerp(stop+19,stop,u);
            convoy[0].transform.position=Road(-1.5f,z);
            convoy[1].transform.position=Road(1.5f,z+7);
            var focus=convoy[0].transform.position+Vector3.up*1.35f;
            Vector3 eye;
            if(t<2.6f)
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

    Material Paint(int index)
    {
        if(paint.Count==0)
            foreach(var color in new[]{new Color(.23f,.31f,.26f),new Color(.075f,.09f,.1f),new Color(.93f,.71f,.39f)})
            {
                var m=new Material(GiantAppearance.Shared.metal.shader){color=color};
                RockwellRoadside.Style(m);paint.Add(m);
            }
        return paint[index];
    }
    ThrowableVehicle Tank(int index)
    {
        var root=new GameObject("Rockwell tank "+(index+1));
        root.transform.SetParent(transform,false);
        root.transform.rotation=Quaternion.Euler(0,180,0);
        void Shape(string title,Vector3 position,Vector3 size,int color,bool wheel=false)
        {
            var part=GameObject.CreatePrimitive(wheel?PrimitiveType.Cylinder:PrimitiveType.Cube);
            part.name=title;
            part.transform.SetParent(root.transform,false);
            part.transform.localPosition=position;
            part.transform.localScale=size;
            if(wheel)part.transform.localRotation=Quaternion.Euler(0,0,90);
            var c=part.GetComponent<Collider>();c.enabled=false;Destroy(c);
            part.GetComponent<Renderer>().sharedMaterial=Paint(color);
        }
        Shape("Hull",new Vector3(0,.94f,0),new Vector3(2.6f,.87f,4.35f),0);
        Shape("Upper hull",new Vector3(0,1.38f,-.2f),new Vector3(2.3f,.32f,3.55f),0);
        Shape("Turret",new Vector3(0,1.84f,0),new Vector3(1.68f,.78f,1.84f),0);
        Shape("Silhouette",new Vector3(0,1.87f,1.6f),new Vector3(.26f,.26f,2),1);
        for(int side=-1;side<=1;side+=2)
        {
            Shape("Track",new Vector3(side*1.14f,.5f,0),new Vector3(.64f,.96f,4.55f),1);
            Shape("Stripe",new Vector3(side*.85f,1.85f,0),new Vector3(.03f,.14f,1.75f),2);
            for(int j=-2;j<=2;j++)Shape("Roller",new Vector3(side*1.46f,.49f,j*.87f),new Vector3(.73f,.055f,.73f),0,true);
        }
        var body=root.AddComponent<Rigidbody>();
        body.isKinematic=true;body.mass=5500;
        var box=root.AddComponent<BoxCollider>();
        box.size=new Vector3(2.94f,2.24f,4.58f);box.center=Vector3.up*1.12f;box.enabled=false;
        var item=root.AddComponent<ThrowableVehicle>();
        item.Bind(body,box);
        root.AddComponent<FractureBurn>().vehicle=true;
        return item;
    }
}
