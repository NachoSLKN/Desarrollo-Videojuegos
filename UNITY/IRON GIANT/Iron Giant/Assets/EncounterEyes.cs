using UnityEngine;
using System.Linq;

[DefaultExecutionOrder(155)]
public sealed class EncounterEyes : MonoBehaviour
{
    public enum Mood { Neutral, Curious, Surprised, Concerned, Angry, Blink }
    public float intensity = 8;
    public Transform Head { get; private set; }
    Light[] lamps;
    Transform[] lenses;
    Material glow;
    float brightness, aperture = 1;
    float expressionUntil, tilt;
    bool authoredEyes;
    public bool SiegeClosed;
    public void Bind(Transform rig, bool storyModel = false)
    {
        brightness=1;
        var bones = rig.GetComponentsInChildren<Transform>(true);
        Head = bones.FirstOrDefault(b => b.name == "CC_Base_Head");
        foreach (var light in rig.GetComponentsInChildren<Light>(true)) light.enabled = false;
        var eyes = bones.Where(b => b.name == "CC_Base_L_Eye" || b.name == "CC_Base_R_Eye").ToArray();
        if(eyes.Length!=2)
            eyes=bones.Where(b=>b.name=="LeftEyeBeamOrigin" || b.name=="RightEyeBeamOrigin").ToArray();
        lamps = new Light[eyes.Length];
        lenses = new Transform[eyes.Length];
        // The player and workshop rigs already contain luminous discs. The story
        // FBXs lack them, so only those rigs need generated lenses.
        var existing = rig.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.transform.parent && (r.transform.parent.name=="LeftEyeFX" ||
                                               r.transform.parent.name=="RightEyeFX"))
            .OrderBy(r=>r.transform.parent.name).ToArray();
        authoredEyes = existing.Length == 2 && eyes.Length == 2;
        if (!authoredEyes && !storyModel) return;
        if (!authoredEyes) glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        for (int i=0;i<eyes.Length;i++)
        {
            GameObject lens;
            if (authoredEyes)
            {
                lens = existing[i].gameObject;
                existing[i].enabled = true;
            }
            else
            {
                lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(lens.GetComponent<Collider>());
                lens.layer=eyes[i].gameObject.layer;
                lens.name = "Amber reflection";
                lens.GetComponent<Renderer>().sharedMaterial = glow;
            }
            lenses[i] = lens.transform;
            if (authoredEyes)
            {
                if (eyes[i].name.EndsWith("BeamOrigin"))
                    lens.transform.SetParent(transform,false);
                continue;
            }
            var lamp=new GameObject("Eye illumination");
            lamp.transform.SetParent(lens.transform,false);
            lamps[i] = lamp.AddComponent<Light>();
            lamps[i].color = new Color(1,.74f,.35f);
            lamps[i].range = 9;
            lamps[i].intensity = 0;
            lens.transform.SetParent(transform,false);
            lens.SetActive(false);
        }
        anchors = eyes;
        if (authoredEyes && !eyes[0].name.EndsWith("BeamOrigin"))
        {
            rest = lenses.Select(t=>t.localRotation).ToArray();
            scales = lenses.Select(t=>t.localScale).ToArray();
        }
        if(eyes.Length==2&&eyes[0].name.EndsWith("BeamOrigin"))
        {
            BindSockets(rig);
            PlaceSockets();
        }
    }
    Transform[] anchors;
    Quaternion[] rest;
    Vector3[] scales;
    Transform socketNeck;
    Vector3[] headSpace,neckSpace;

    // The armoured FBX has no eye bones. Its two sockets are separate islands
    // of the Head skin, blended between Head and Neck. Cache the bind-space
    // samples so both lamps follow that skin without baking it every frame.
    void BindSockets(Transform rig)
    {
        var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(r=>r.name=="Head" && r.sharedMesh && r.sharedMesh.vertexCount==16126);
        if(!skin)return;
        var bones=skin.bones;
        int head=System.Array.FindIndex(bones,b=>b && b.name=="mixamorig:Head");
        int neck=System.Array.FindIndex(bones,b=>b && b.name=="mixamorig:Neck");
        if(head<0||neck<0)return;
        Head=bones[head];socketNeck=bones[neck];
        var bind=skin.sharedMesh.bindposes;
        headSpace=new Vector3[2];neckSpace=new Vector3[2];
        for(int i=0;i<2;i++)
        {
            float side=anchors[i].name.StartsWith("Left")?-1:1;
            var center=new Vector3(side*.000512f,-.00059f,.027889f);
            headSpace[i]=bind[head].MultiplyPoint3x4(center);
            neckSpace[i]=bind[neck].MultiplyPoint3x4(center);
        }
    }

    void PlaceSockets()
    {
        if(!socketNeck)return;
        for(int i=0;i<2;i++)
            anchors[i].position=Vector3.Lerp(Head.TransformPoint(headSpace[i]),socketNeck.TransformPoint(neckSpace[i]),.318f);
    }
    public void Express(Mood mood, float power)
    {
        expressionUntil = Time.time + .25f;
        float open = mood switch { Mood.Blink=>0, Mood.Angry=>.26f, Mood.Concerned=>.48f,
            Mood.Surprised=>1.2f, Mood.Curious=>.8f, _=>1 };
        aperture = Mathf.MoveTowards(aperture,open,Time.deltaTime*10);
        brightness = Mathf.MoveTowards(brightness,Mathf.Max(.55f,power),Time.deltaTime*2);
    }
    public bool Submerged;
    public float HeadTurn;
    Transform target;
    Quaternion gazeRest;
    bool looking;
    float gaze;
    public Vector3 Center => lenses!=null && lenses.Length==2 ? (lenses[0].position+lenses[1].position)*.5f : transform.position-Vector3.up;
    Vector3 focusOffset;
    Material shafts;
    LineRenderer[] rays;
    public void Illuminate(Transform deck)=>Illuminate(deck,new Vector3(0,1,.45f));
    public void Illuminate(Transform deck,Vector3 offset)
    {
        target=deck;
        focusOffset=offset;
        if(rays!=null)return;
        shafts=new Material(Resources.Load<Shader>("RockwellBeacon"));
        rays=new LineRenderer[lamps.Length];
        for(int i=0;i<lamps.Length;i++){
            if(!lamps[i]){
                var socket=new GameObject("Storm spotlight").transform;
                socket.SetParent(lenses[i],false);
                lamps[i]=socket.gameObject.AddComponent<Light>();
                lamps[i].color=new Color(1,.79f,.43f);
            }
            var line=rays[i]=lamps[i].gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=true;line.sharedMaterial=shafts;line.positionCount=2;
            line.startWidth=.32f;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach(var lamp in lamps)
        {
            if (!lamp) continue;
            lamp.type=LightType.Spot;
            lamp.range=66;
            lamp.spotAngle=24;
            lamp.innerSpotAngle=16;
        }
    }
    void LateUpdate()
    {
        if(target && Head && !Submerged){
            if(!looking){gazeRest=Quaternion.Inverse(transform.rotation)*Head.rotation;looking=true;}
            gaze=Mathf.MoveTowards(gaze,1,Time.deltaTime*1.6f);
            var toward=target.TransformPoint(focusOffset)-Head.position;
            var tilt=Quaternion.FromToRotation(transform.forward,toward.normalized);
            Head.rotation=Quaternion.RotateTowards(Quaternion.identity,tilt,52*gaze)*transform.rotation*gazeRest;
        }else{looking=false;gaze=0;}
        if(Head && HeadTurn!=0)Head.rotation=Quaternion.AngleAxis(HeadTurn,Vector3.up)*Head.rotation;
        if (anchors == null || anchors.Length != 2) return;
        // A blink, a curious look, then a short squint. Story cues take priority.
        if (Time.time > expressionUntil)
        {
            float t = Time.time % 12f;
            float Pulse(float center, float width) =>
                1f-Mathf.SmoothStep(0,1,Mathf.Abs(t-center)/width);
            float blink = Mathf.Max(Pulse(2,.14f),Pulse(8.3f,.16f));
            float curious = Pulse(4.6f,1.8f);
            float focus = Pulse(10.3f,1.3f);
            aperture = (1+.13f*curious-.38f*focus)*(1-.96f*blink);
            tilt = 12f*curious-15f*focus;
        }
        else tilt = 0;
        if (glow) glow.color=new Color(1f,.71f,.28f,1f)*brightness*2.35f;
        if(!socketNeck && anchors[0].name.EndsWith("BeamOrigin") && headSpace==null)
        {
            headSpace=System.Array.Empty<Vector3>();
            BindSockets(transform);
        }
        PlaceSockets();
        Vector3 span=anchors[1].position-anchors[0].position;
        float size=span.magnitude*(socketNeck?.37f:.53f);
        var front=socketNeck?Head.forward:Vector3.Cross(span.normalized,transform.up);
        if(Vector3.Dot(front,transform.forward)<0)front=-front;
        if(front.sqrMagnitude<.01f)front=transform.forward;
        front.Normalize();
        for(int i=0;i<2;i++)
        {
            var lens=lenses[i];
            lens.gameObject.SetActive(!SiegeClosed && !Submerged && brightness>.01f);
            if(Submerged)continue;
            if (rest is {Length:2} && scales is {Length:2})
            {
                var scale=scales[i];
                scale.y*=aperture;
                lens.localScale=scale;
                lens.localRotation=rest[i]*Quaternion.AngleAxis(i==0?tilt:-tilt,Vector3.forward);
                if(target)Project(i,lens);
                continue;
            }
            // Keep each luminous disc fixed to its socket as the deck moves.
            var up = Vector3.Cross(front,span.normalized);
            if (Vector3.Dot(up,transform.up)<0) up = -up;
            if (up.sqrMagnitude < .01f) up = transform.up;
            float side = Vector3.Dot(anchors[i].position-anchors[1-i].position,Vector3.Cross(up,front));
            lens.SetPositionAndRotation(anchors[i].position+front*size*(socketNeck?.08f:.32f),
                Quaternion.LookRotation(front,up)*Quaternion.AngleAxis(Mathf.Sign(side)*tilt,Vector3.forward));
            lens.localScale=new Vector3(1,aperture,.5f)*(size/transform.lossyScale.x);
            if (!lamps[i]) continue;
            float strength=intensity;
            if(target){Project(i,lens);continue;}
            lamps[i].intensity=brightness*aperture*strength;
        }
    }
    void Project(int i,Transform lens)
    {
        var aim=target.TransformPoint(focusOffset)-lens.position;
        if(aim.sqrMagnitude<.001f)return;
        lamps[i].transform.rotation=Quaternion.LookRotation(aim);
        lamps[i].intensity=brightness*aperture*Mathf.Clamp(aim.sqrMagnitude*.2f,4,340);
        var ray=rays[i];
        ray.SetPosition(0,lens.position);
        ray.SetPosition(1,lens.position+aim*1.15f);
        ray.endWidth=Mathf.Clamp(aim.magnitude*.19f,.8f,9);
        ray.startColor=ray.endColor=new Color(1,.78f,.42f,.42f*brightness*aperture);
    }
    void OnDestroy(){ if(shafts)Destroy(shafts); if(glow) Destroy(glow); }
}
