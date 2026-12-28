using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

// Coordinates in the war FBX's bind pose, in metres above its soles.
[DefaultExecutionOrder(180)]
public sealed class SiegeArmor : MonoBehaviour
{
    readonly Dictionary<string,Mesh> meshes=new();
    readonly List<Material> owned=new();
    readonly List<Transform> plates=new();
    readonly List<Transform> vents=new();
    readonly List<Transform> stalks=new();
    readonly List<Transform> eyes=new();
    readonly List<Transform> lamps=new();
    readonly List<CombatSearchlight> sensors=new();
    Material pupils;
    const float TransformTime=2.22f;
    readonly List<Transform> fins=new();
    Transform frame,helmet,hood,iris,barrel,core;
    Transform spine;
    Matrix4x4 bind;
    SkinnedMeshRenderer body,head;
    Material steel,mint,blue,red,glass;
    MaterialPropertyBlock block;
    bool deployed,preview,ready,charging;
    float phase,power,kick,cooldown;
    public float Visor=>ready && eyes.Count==2 && frame && frame.gameObject.activeInHierarchy?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1,phase)):0;
    public Vector3 EyeCenter=>(eyes[0].position+eyes[1].position)*.5f;
    ReactorArc arcs;
    Light chargeLight;
    IronGiantMovement movement;
    IronGiantCannon cannon;
    static float Ramp(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static Vector3 Radial(float degrees)=>Quaternion.Euler(0,0,degrees)*Vector3.up;
    public static void Set(Transform root,bool full,bool open)
    {
        var kit=root.GetComponent<SiegeArmor>();
        if(!kit && !full)return;
        if(!kit)kit=root.gameObject.AddComponent<SiegeArmor>();
        if(!kit.ready && full)kit.Assemble();
        kit.deployed=full && open;
        if(!full && kit.ready){kit.phase=0;kit.Restore();}
    }
    Material LightMaterial(Color c)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=c,enableInstancing=true};
        owned.Add(m);
        return m;
    }
    Transform Group(string label,Transform parent,Vector3 pos){
        var t=new GameObject(label).transform;
        t.gameObject.layer=body.gameObject.layer;
        t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    Transform Part(string name,Transform parent,Material mat,Vector3 pos,float radius,float depth,float width=1){
        if(!meshes.TryGetValue(name,out var mesh)){
            mesh=Resources.Load<GameObject>("Siege/"+name).GetComponentInChildren<MeshFilter>(true).sharedMesh;
            meshes.Add(name,mesh);
        }
        var t=Group(name,parent,pos);
        t.localScale=new Vector3(radius*width,radius,depth);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        if(mat==steel){block.Clear();block.SetFloat("_StrokeWidth",0);r.SetPropertyBlock(block);}
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    void Assemble(){
        var skins=GetComponentsInChildren<SkinnedMeshRenderer>(true);
        body=skins.FirstOrDefault(x=>x.name=="Body");
        head=skins.FirstOrDefault(x=>x.name=="Head");
        if(!body || !head)return;
        int idx=System.Array.FindIndex(body.bones,t=>t && t.name=="mixamorig:Spine2");
        if(idx<0)return;
        spine=body.bones[idx];bind=body.sharedMesh.bindposes[idx];
        movement=GetComponent<IronGiantMovement>();
        cannon=GetComponent<IronGiantCannon>();
        preview=!movement;
        block=new MaterialPropertyBlock();
        frame=Group("Combat chassis",transform,Vector3.zero);
        steel=GiantAppearance.Shared.metal;
        mint=LightMaterial(new Color(.22f,1.52f,.69f));
        red=LightMaterial(new Color(4,.016f,.038f));
        blue=LightMaterial(new Color(.13f,.57f,1.3f));
        glass=LightMaterial(new Color(.16f,.21f,.29f,.49f));
        glass.SetFloat("_Surface",1);glass.SetFloat("_ZWrite",0);
        glass.SetInt("_SrcBlend",5);glass.SetInt("_DstBlend",10);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
        pupils=LightMaterial(new Color(3,.01f,.015f));
        var sockets=LightMaterial(new Color(.014f,.019f,.027f));
        var search=new Material(Resources.Load<Shader>("SensorLight"));owned.Add(search);
        var violet=LightMaterial(new Color(1.2f,.15f,3.8f));
        var z=Vector3.forward;
        iris=Group("Reactor well",frame,Vector3.zero);
        Part("Plug",iris,steel,z*.109f,.283f,.06f);
        Part("Tube",iris,steel,z*.195f,.28f,.176f);
        Part("Bearing",iris,mint,z*.275f,.246f,.012f);
        Part("Plug",iris,steel,z*.278f,.234f,.018f);
        Part("Bearing",iris,steel,z*.291f,.192f,.035f);
        Part("Bearing",iris,steel,z*.308f,.175f,.021f);
        for(int i=0;i<24;i++){
            var bulb=Part("Plug",iris,mint,Radial(180+i*15)*.15f+z*.332f,.008f,.009f);
            lamps.Add(bulb);
            PlasmaCharge.Glow(bulb).localScale=Vector3.one*4;
        }
        for(int i=0;i<8;i++){
            float a=22.5f+45*i;
            var t=Group("Vent",iris,z*.287f);vents.Add(t);
            t.localRotation=Quaternion.Euler(0,0,a);
            Part("Armor",t,steel,Vector3.zero,.296f,.054f);
            Part("Plug",t,steel,Vector3.up*.235f+z*.028f,.024f,.012f,2);
            Part("Lens",t,i%4==1?red:i%2==0?violet:mint,Vector3.up*.235f+z*.042f,.016f,.01f,1.65f);
        }
        for(int i=0;i<6;i++)plates.Add(Part("Shutter",iris,steel,z*.34f,.204f,.062f));
        barrel=Group("Nuclear cannon",iris,Vector3.zero);
        Part("Tube",barrel,steel,Vector3.zero,.117f,.178f);
        Part("Bearing",barrel,steel,z*.088f,.112f,.035f);
        Part("Bearing",barrel,mint,z*.101f,.081f,.012f);
        core=Part("Lens",barrel,blue,z*.102f,.063f,.056f);
        var discharge=Group("Core discharge",barrel,z*.155f);
        arcs=discharge.gameObject.AddComponent<ReactorArc>();
        arcs.Build(.14f,false);
        chargeLight=discharge.gameObject.AddComponent<Light>();
        chargeLight.color=new Color(.21f,1,.62f);chargeLight.range=6;
        chargeLight.shadows=LightShadows.None;
        for(int j=0;j<4;j++)Part("Plug",barrel,violet,Radial(45+j*90)*.098f+z*.107f,.013f,.02f);
        helmet=Group("Repaired head",frame,Vector3.zero);
        Part("Skull",helmet,steel,Vector3.zero,.145f,.36f).localRotation=Quaternion.Euler(-90,0,0);
        Part("Plug",helmet,steel,new Vector3(0,.01f,.122f),.046f,.04f,2.4f);
        Part("Plug",helmet,steel,new Vector3(0,-.071f,.106f),.044f,.06f,1.96f);
        foreach(int s in new[]{-1,1}){
            Part("Bearing",helmet,steel,new Vector3(s*.056f,.015f,.144f),.043f,.018f);
            Part("Plug",helmet,sockets,new Vector3(s*.056f,.015f,.151f),.034f,.009f);
            eyes.Add(Part("Lens",helmet,pupils,new Vector3(s*.056f,.015f,.158f),.032f,.012f));
            Part("Bearing",helmet,steel,new Vector3(s*.14f,0,0),.059f,.042f).localRotation=Quaternion.Euler(0,90,0);
            var shoulder=Group("Shoulder guard",frame,new Vector3(s*.467f,.124f,-.02f));
            shoulder.localRotation=Quaternion.Euler(0,s*90,0);
            Part("Collar",shoulder,steel,Vector3.zero,.182f,.114f);
            Part("Bearing",shoulder,steel,z*.067f,.153f,.052f);
            Part("Plug",shoulder,steel,z*.097f,.096f,.035f);
        }
        hood=Group("Crystal canopy",frame,new Vector3(0,.285f,.018f));
        hood.localRotation=Quaternion.Euler(-90,0,0);
        Part("Bearing",hood,steel,Vector3.zero,.182f,.046f);
        Part("Glass",hood,glass,Vector3.zero,.172f,.19f);
        for(int i=0;i<3;i++){
            var arm=Group("Dorsal arm",frame,new Vector3((i-1)*.243f,.162f,-.17f));
            stalks.Add(arm);
            for(int j=0;j<13;j++)Part("Vertebra",arm,steel,Vector3.zero,.026f,.055f);
            var tip=Group("Sensor",arm,Vector3.zero);
            Part("Tube",tip,steel,Vector3.zero,.044f,.13f);
            Part("Lens",tip,mint,z*.067f,.02f,.016f);
            for(int j=0;j<4;j++)Part("Bearing",tip,steel,z*(-.07f+j*.018f),.089f-j*.009f,.012f);
            var light=Group("Searchlight",tip,z*.106f).gameObject.AddComponent<CombatSearchlight>();
            light.Build(transform,search);
            sensors.Add(light);
            for(int j=0;j<3;j++)Part("Lens",tip,mint,Radial(j*120)*.031f+z*.118f,.009f,.01f);
            for(int j=0;j<3;j++)Part("Claw",tip,steel,Radial(j*120)*.031f+z*.078f,.017f,.078f);
        }
        foreach(string side in new[]{"Left","Right"}){
            var leg=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="mixamorig:"+side+"Leg");
            var foot=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="mixamorig:"+side+"Foot");
            if(!leg||!foot)continue;
            var fin=Group("Shin fairings",transform,Vector3.zero);
            fins.Add(fin);
            foreach(int s in new[]{-1,1}){
                var blade=Part("Claw",fin,steel,Vector3.right*s*.154f,.064f,.46f, .72f);
                blade.localRotation=Quaternion.Euler(-90,0,-s*6);
            }
            for(int j=0;j<5;j++)Part("Bearing",fin,steel,new Vector3(0,.072f*j-.14f,.119f),.029f,.032f);
            legs.Add((leg,foot));
        }
        ready=true;
        frame.gameObject.SetActive(false);
    }
    readonly List<(Transform knee,Transform foot)> legs=new();
    void Restore(){
        if(!ready)return;
        frame.gameObject.SetActive(false);
        foreach(var f in fins)f.gameObject.SetActive(false);
        head.enabled=true;
        var sockets=GetComponent<EncounterEyes>();
        if(sockets)sockets.SiegeClosed=false;
        block??=new MaterialPropertyBlock();
        body.GetPropertyBlock(block);block.SetVector("_SiegePort",Vector4.zero);body.SetPropertyBlock(block);
        charging=false;power=0;kick=0;
    }
    void OnDisable(){Restore();}
    void OnDestroy(){foreach(var m in owned)Destroy(m);}
    void LateUpdate(){
        if(!ready||!spine||eyes.Count!=2)return;
        if(!preview && (SceneTransition.IsLoading || !movement.HasControl))return;
        float dt=preview?Time.unscaledDeltaTime:Time.deltaTime;
        phase=Mathf.MoveTowards(phase,deployed?1:0,dt/TransformTime);
        Draw(dt);
    }
    internal void FollowRepair(){if(ready && phase>0 && spine && eyes.Count==2)Draw(0);}
    internal void Sample(float value){
        if(!ready)return;
        phase=Mathf.Clamp01(value);
        Draw(0);
    }
    void Draw(float dt){
        if(phase<=0){if(frame.gameObject.activeSelf)Restore();return;}
        // 37 frames. The chest opens before the head sinks and the sensors rise.
        float armor=Ramp(0,.21f,phase),retract=Ramp(.29f,.48f,phase);
        float open=Ramp(.03f,.31f,phase),rise=Ramp(.19f,.44f,phase);
        var m=spine.localToWorldMatrix*bind;
        var up=m.MultiplyVector(Vector3.forward).normalized;
        var front=m.MultiplyVector(Vector3.down).normalized;
        frame.SetPositionAndRotation(m.MultiplyPoint3x4(new Vector3(0,0,.0229f)),Quaternion.LookRotation(front,up));
        frame.gameObject.SetActive(true);
        var sockets=GetComponent<EncounterEyes>();
        head.enabled=false;
        if(sockets)sockets.SiegeClosed=true;
        helmet.localPosition=Vector3.Lerp(new Vector3(0,.485f,-.017f),new Vector3(0,.319f,.018f),retract);
        helmet.localScale=Vector3.one*Mathf.Lerp(1,.79f,retract);
        float focus=Ramp(0,.09f,phase);
        pupils.color=Color.Lerp(new Color(1,.17f,.12f),new Color(4,.003f,.006f),focus);
        foreach(var eye in eyes)eye.localScale=new Vector3(.021f-.013f*focus,.021f-.014f*focus,.009f);
        hood.localScale=new Vector3(1,1,Ramp(.31f,.49f,phase));
        hood.gameObject.SetActive(phase>.31f);
        for(int i=0;i<lamps.Count;i++){
            float start=.20f+.26f*Mathf.Min(i,24-i)/12;
            lamps[i].localScale=new Vector3(.008f,.008f,.009f)*Mathf.Max(.001f,Ramp(start,start+.035f,phase));
        }
        foreach(Transform t in frame)if(t.name=="Shoulder guard")t.localScale=Vector3.one*armor;
        iris.localPosition=Vector3.down*.035f;
        iris.localScale=new Vector3(.82f,.82f,1)*Mathf.Max(.001f,armor);
        body.GetPropertyBlock(block);
        var center=frame.TransformPoint(0,-.035f,.258f);
        block.SetVector("_SiegePort",new Vector4(center.x,center.y,center.z,.198f*open*frame.lossyScale.x));
        body.SetPropertyBlock(block);
        for(int i=0;i<6;i++){
            float a=i*60;
            plates[i].localRotation=Quaternion.Euler(0,0,a+open*23);
            plates[i].localPosition=Radial(a)*(.18f*open)+Vector3.forward*(.347f-.114f*open);
        }
        for(int i=0;i<8;i++)vents[i].localPosition=Radial(22.5f+i*45)*(.022f*open)+Vector3.forward*.291f;
        for(int i=0;i<fins.Count;i++){
            var f=fins[i];var pair=legs[i];
            var axis=(pair.knee.position-pair.foot.position).normalized;
            f.SetPositionAndRotation(Vector3.Lerp(pair.foot.position,pair.knee.position,.41f),Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,axis),axis));
            f.localScale=Vector3.one*armor;f.gameObject.SetActive(armor>.02f);
        }
        for(int i=0;i<3;i++){
            var arm=stalks[i];float s=i-1;
            bool middle=i==1;
            float unfold=Ramp(middle?.425f:.45f,middle?.59f:.65f,phase);
            float sweep=Ramp(.55f,.78f,phase);
            arm.gameObject.SetActive(unfold>.01f);
            if(!arm.gameObject.activeSelf)continue;
            Vector3 p=Vector3.zero;
            for(int j=0;j<13;j++){
                float u=(j+.5f)/13;
                float arch=Ramp(.48f,1,u)*sweep;
                var dir=new Vector3(s*(.11f+.44f*sweep)+.045f*sweep*Mathf.Sin(Time.time*1.6f+i),1-arch*.97f,.08f+arch*1.45f).normalized;
                var joint=arm.GetChild(j);
                float length=(middle?.051f:.041f)*unfold;
                joint.localPosition=p+dir*(length*.5f);
                joint.localRotation=Quaternion.LookRotation(dir);
                joint.localScale=new Vector3(.027f,.027f,length*1.24f);
                p+=dir*length;
            }
            var tip=arm.GetChild(13);
            tip.localPosition=p;
            tip.localScale=Vector3.one*Ramp(.03f,.55f,unfold);
            float scan=Ramp(.79f,1,phase);
            float angle=13+scan*6*Mathf.Sin(Time.time*1.28f+i);
            tip.localRotation=Quaternion.Euler(Mathf.Lerp(-90,angle,sweep),s*(12+scan*10)+scan*7*Mathf.Sin(Time.time*.93f+i),0);
            float lit=Ramp(middle?.61f:.70f,middle?.68f:.78f,phase);
            float flash=Ramp(.76f,.83f,phase)*(1-Ramp(.83f,.96f,phase));
            sensors[i].Illuminate(lit*(.76f+flash*1.5f),preview);
        }
        bool can=deployed && phase>=.99f && movement && movement.HasControl && cannon && cannon.enabled && dt>0;
        if(can && Time.time>=cooldown && Keyboard.current?.yKey.wasPressedThisFrame==true)charging=true;
        if(!can && dt>0)charging=false;
        power=Mathf.MoveTowards(power,charging?1:0,dt*(charging?1.12f:2.4f));
        kick=Mathf.MoveTowards(kick,0,dt*3);
        barrel.localPosition=Vector3.forward*(.148f+.143f*rise-.064f*kick);
        float energy=power+(preview?.27f:0)+.7f*Ramp(.83f,.96f,phase)*(1-Ramp(.96f,1,phase));
        arcs.Pulse(rise*(.42f+.58f*energy));
        chargeLight.intensity=rise*(2+energy*16+Mathf.Sin(Time.time*11)*.4f);
        mint.color=new Color(.19f,1.7f,.45f)*(1+energy);
        blue.color=Color.Lerp(new Color(.28f,1.6f,2.1f),new Color(.83f,3.8f,6),energy);
        core.localScale=new Vector3(.057f,.057f,.045f)*(1+energy*.55f);
        if(charging && power>=1){
            var cam=Camera.main;
            var direction=cam?cam.transform.forward:frame.forward;
            if(Vector3.Dot(direction,frame.forward)<.15f)direction=frame.forward;
            StreetSignals.Emit(cannon,StreetSignals.Kind.Shot,transform.position);
            if(cam){
                var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
                float range=200;
                foreach(var hit in Physics.RaycastAll(ray,range,~0,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(transform) && hit.distance<range)range=hit.distance;
                var aim=(ray.GetPoint(range)-core.position).normalized;
                if(Vector3.Dot(aim,frame.forward)>.1f)direction=aim;
            }
            GiantProjectile.Spawn(transform,core.position+direction*(.17f*frame.lossyScale.x),direction,true,true);
            charging=false;kick=1;cooldown=Time.time+3;
        }
    }
}
