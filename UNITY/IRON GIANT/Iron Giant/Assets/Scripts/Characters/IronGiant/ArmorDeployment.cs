using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Armor = UpgradeManager.GiantVariant;

// Each slider has a mechanical stop. Reversing Q retraces the same path.
[DefaultExecutionOrder(175)]
public sealed class ArmorDeployment : MonoBehaviour
{
    sealed class Limb {
        public Transform elbow,wrist,knee,ankle,cuff,palm,shin;
        public Transform[] doors=new Transform[4], blades=new Transform[2], fingers=new Transform[5];
        public readonly List<Renderer> barrels=new(),calves=new();
        public Renderer original;
    }
    readonly Limb[] sides={new(),new()};
    readonly Dictionary<string,Mesh> meshes=new();
    MaterialPropertyBlock block;
    Material steel,sleeve;
    Vector3 muzzle;
    Transform rig;
    GameObject source;
    IronGiantMovement movement;
    Armor target,visible=(Armor)(-1);
    bool initialized;
    // Components are plasma arm, missile arm and legs. Each reverses from its current pose.
    Vector3 travel,goal;
    static Vector3 Channels(Armor mask)=>new Vector3(
        (mask&Armor.LeftArmWar)!=0?1:0,(mask&Armor.RightArm)!=0?1:0,(mask&Armor.Legs)!=0?1:0);
    public bool Locked=>initialized && !travel.Equals(goal);
    public bool Ready(Armor mask)=>(target&mask)==mask &&
        ((mask&Armor.LeftArmWar)==0 || travel.x>=.83f) &&
        ((mask&Armor.RightArm)==0 || travel.y>=.90f) &&
        ((mask&Armor.Legs)==0 || travel.z>=.52f);
    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public void Configure(Transform visual,GameObject model,Armor selection,bool open){
        if(initialized && !sides[0].wrist)initialized=false;
        if(!initialized){
            block=new MaterialPropertyBlock();
            rig=visual;source=model;movement=GetComponent<IronGiantMovement>();
            IronGiantCannon.ApplyParts(transform,source,selection,true);
            var all=visual.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>all.FirstOrDefault(b=>b.name=="mixamorig:"+name);
            for(int i=0;i<2;i++){
                string side=i==0?"Left":"Right";
                var l=sides[i];
                l.elbow=Bone(side+"ForeArm");l.wrist=Bone(side+"Hand");
                l.knee=Bone(side+"Leg");l.ankle=Bone(side+"Foot");
                if(!l.elbow||!l.wrist||!l.knee||!l.ankle){
                    IronGiantCannon.ApplyParts(transform,source,selection,open);
                    return;
                }
            }
            steel=GiantAppearance.Shared.metal;
            for(int i=0;i<2;i++)Build(sides[i],i);
            initialized=true;
        }
        target=open?selection:Armor.Normal;
        goal=Channels(target);
        Pose();
    }
    Transform Node(string name,Transform parent){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.gameObject.layer=rig.gameObject.layer;return t;
    }
    Transform Piece(Transform parent,string name,float radius,float length,Vector3 position){
        if(!meshes.TryGetValue(name,out var mesh)){
            mesh=Resources.Load<GameObject>("Siege/"+name).GetComponentInChildren<MeshFilter>(true).sharedMesh;
            meshes.Add(name,mesh);
        }
        var t=Node(name,parent);t.localPosition=position;
        t.localScale=new Vector3(radius,radius,length);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=steel;
        block.Clear();block.SetFloat("_StrokeWidth",0);renderer.SetPropertyBlock(block);
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    void Build(Limb l,int i){
        var z=Vector3.forward;
        l.cuff=Node("Wrist carriage",transform);
        Piece(l.cuff,"Tube",.128f,.135f,-z*.05f);
        Piece(l.cuff,"Bearing",.131f,.027f,-z*.013f);
        for(int j=0;j<4;j++)l.doors[j]=Piece(l.cuff,"Armor",.148f,.084f,Vector3.zero);
        l.palm=Node("Retractable palm",l.cuff);
        var hand=Piece(l.palm,"Plug",.09f,.126f,z*.058f);
        hand.localScale=new Vector3(.087f,.052f,.126f);
        for(int j=0;j<5;j++){
            var digit=Node("Knuckle",l.palm);
            l.fingers[j]=digit;
            digit.localPosition=j==4?new Vector3(i==0?.08f:-.08f,0,.048f):new Vector3((j-1.5f)*.04f,0,.113f);
            Piece(digit,"Lens",.022f,.04f,Vector3.zero);
            Piece(digit,"Plug",.019f,.077f,z*.044f);
            var tip=Piece(digit,"Plug",.016f,.054f,new Vector3(0,-.01f,.103f));
            tip.localRotation=Quaternion.Euler(22,0,0);
        }
        l.shin=Node("Split shin",transform);
        for(int j=0;j<2;j++)l.blades[j]=Piece(l.shin,"Armor",.126f,.39f,Vector3.zero);
        l.original=rig.Find(i==0?"LeftForearm":"RightArm.001")?.GetComponent<Renderer>();
        if(i==0){
            var gun=rig.Find("PlasmaCanon");
            if(gun){
                l.barrels.AddRange(gun.GetComponentsInChildren<Renderer>(true));
                var ring=gun.Find("Cylinder.006");
                if(ring)muzzle=IronGiantCannon.Outlet(ring.GetComponent<SkinnedMeshRenderer>());
                var tube=gun.Find("Cylinder.001");
                if(tube && tube.TryGetComponent<SkinnedMeshRenderer>(out var shell)){
                    sleeve=new Material(Resources.Load<Shader>("PlasmaSleeve")){name="Plasma glass"};
                    shell.sharedMaterial=sleeve;
                    shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
    void OnDestroy(){if(sleeve)Destroy(sleeve);}
    void Slide(Renderer r,Vector3 offset){
        r.GetPropertyBlock(block);block.SetVector("_ArmorTravel",offset);r.SetPropertyBlock(block);
    }
    void LateUpdate(){
        if(!initialized || !sides[0].wrist)return;
        if(!movement || (!SceneTransition.IsLoading && movement.HasControl))
            Advance((movement?Time.deltaTime:Time.unscaledDeltaTime)/2.25f);
        Pose();
    }
    void Advance(float step){
        travel.x=Mathf.MoveTowards(travel.x,goal.x,step);
        travel.y=Mathf.MoveTowards(travel.y,goal.y,step);
        travel.z=Mathf.MoveTowards(travel.z,goal.z,step);
    }
    internal void Sample(float value,Armor previous=Armor.Normal){
        travel=Vector3.Lerp(Channels(previous),goal,Mathf.Clamp01(value));
        if(initialized)Pose();
    }
    void Pose(){
        float feet=Ease(0,.52f,travel.z);
        float left=Ease(.11f,.83f,travel.x),right=Ease(.18f,.90f,travel.y);
        var next=(feet>.41f?Armor.Legs:0)|(left>.45f?Armor.LeftArmWar:0)|(right>.45f?Armor.RightArm:0);
        if(next!=visible){
            IronGiantCannon.ApplyParts(transform,source,next,true);
            visible=next;
            var kit=rig.Find("Modular Armor");
            if(kit && sides[1].barrels.Count==0){
                foreach(var r in kit.GetComponentsInChildren<Renderer>(true)){
                    if(r.name.StartsWith("RightCanon"))sides[1].barrels.Add(r);
                    if(r.name.EndsWith("Calf"))sides[r.name.StartsWith("Left")?0:1].calves.Add(r);
                }
            }
        }
        for(int i=0;i<2;i++){
            var l=sides[i];
            var amount=i==0?left:right;
            Vector3 axis=(l.wrist.position-l.elbow.position).normalized;
            if(i==0 && amount>.24f && muzzle.sqrMagnitude>.00001f){
                var correction=Quaternion.FromToRotation(l.wrist.TransformVector(muzzle),axis);
                l.wrist.rotation=Quaternion.Slerp(Quaternion.identity,correction,Ease(.24f,.45f,amount))*l.wrist.rotation;
            }
            var across=Vector3.Cross(axis,transform.right);
            if(across.sqrMagnitude<.01f)across=transform.up;
            l.cuff.SetPositionAndRotation(l.wrist.position,Quaternion.LookRotation(axis,across));
            float curl=Ease(0,.24f,amount),pull=Ease(.12f,.46f,amount),extend=Ease(.45f,.99f,amount);
            float doors=Mathf.Sin(Mathf.PI*amount);
            l.palm.gameObject.SetActive(pull<.995f);
            l.palm.localPosition=Vector3.back*(.263f*pull);
            l.palm.localScale=Vector3.one*(1-.39f*pull);
            for(int j=0;j<5;j++){
                float fold=10+curl*(64+j*3);
                l.fingers[j].localRotation=Quaternion.Euler(fold,j==4?(i==0?37:-37):0,0);
                l.fingers[j].GetChild(2).localRotation=Quaternion.Euler(22+55*curl,0,0);
            }
            for(int j=0;j<4;j++){
                var turn=Quaternion.Euler(0,0,45+j*90);
                l.doors[j].localPosition=turn*Vector3.up*(doors*.055f)-Vector3.forward*.057f;
                l.doors[j].localRotation=turn*Quaternion.Euler(-doors*42,0,0);
            }
            if(l.original){
                l.original.GetPropertyBlock(block);
                var w=l.wrist.position;
                block.SetVector("_WristPlane",new Vector4(axis.x,axis.y,axis.z,-Vector3.Dot(w,axis)));
                block.SetVector("_WristCenter",new Vector4(w.x,w.y,w.z,.48f*transform.lossyScale.x));
                l.original.SetPropertyBlock(block);
            }
            foreach(var r in l.barrels)Slide(r,-axis*((1-extend)*.41f*transform.lossyScale.x));
            l.shin.gameObject.SetActive(feet>.001f);
            var up=(l.knee.position-l.ankle.position).normalized;
            l.shin.SetPositionAndRotation(Vector3.Lerp(l.ankle.position,l.knee.position,.44f),Quaternion.LookRotation(up,Vector3.ProjectOnPlane(transform.forward,up)));
            float flare=Mathf.Sin(Mathf.PI*feet);
            for(int j=0;j<2;j++){
                float sign=j==0?-1:1;
                var panel=l.blades[j];
                panel.localPosition=Vector3.right*(sign*(.055f*feet+.073f*flare));
                panel.localRotation=Quaternion.Euler(0,sign*flare*28,sign*78);
                panel.localScale=new Vector3(.126f,.126f,.396f)*Ease(0,.24f,feet);
            }
            foreach(var r in l.calves)Slide(r,l.shin.right*((r.name.EndsWith("LeftCalf")?-1:1)*.063f*flare*transform.lossyScale.x));
        }
    }

}