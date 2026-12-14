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
    public void Bind(Transform rig)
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
        glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        for (int i=0;i<eyes.Length;i++)
        {
            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(lens.GetComponent<Collider>());
            lens.layer=eyes[i].gameObject.layer;
            lens.name = "Amber reflection";
            lens.GetComponent<Renderer>().sharedMaterial = glow;
            lenses[i] = lens.transform;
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
        if(eyes.Length==2&&eyes[0].name.EndsWith("BeamOrigin"))
        {
            BindSockets(rig);
            PlaceSockets();
        }
    }
    Transform[] anchors;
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
        float open = mood switch { Mood.Blink=>0, Mood.Angry=>.26f, Mood.Concerned=>.48f,
            Mood.Surprised=>1.2f, Mood.Curious=>.8f, _=>1 };
        aperture = Mathf.MoveTowards(aperture,open,Time.deltaTime*10);
        brightness = Mathf.MoveTowards(brightness,Mathf.Max(.55f,power),Time.deltaTime*2);
    }
    public bool Submerged;
    public float HeadTurn;
    Transform target;
    public void Illuminate(Transform deck)
    {
        target=deck;
        foreach(var lamp in lamps)
        {
            lamp.type=LightType.Spot;
            lamp.range=45;
            lamp.spotAngle=24;
            lamp.innerSpotAngle=16;
        }
    }
    void LateUpdate()
    {
        if(Head && HeadTurn!=0)Head.rotation=Quaternion.AngleAxis(HeadTurn,Vector3.up)*Head.rotation;
        if (!glow || anchors.Length!=2) return;
        glow.color=new Color(1f,.71f,.28f,1f)*brightness*2.35f;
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
            lens.gameObject.SetActive(!Submerged && brightness>.01f);
            if(Submerged)continue;
            // Keep each luminous disc fixed to its socket as the deck moves.
            lens.SetPositionAndRotation(anchors[i].position+front*size*(socketNeck?.08f:.32f),Quaternion.LookRotation(front,transform.up));
            lens.localScale=new Vector3(1,aperture,.5f)*(size/transform.lossyScale.x);
            float strength=intensity;
            if(target)
            {
                Vector3 aim=target.TransformPoint(0,1,.45f)-lens.position;
                lamps[i].transform.rotation=Quaternion.LookRotation(aim);
                strength=Mathf.Min(130,3+aim.sqrMagnitude*.18f);
            }
            lamps[i].intensity=brightness*aperture*strength;
        }
    }
    void OnDestroy(){ if(glow) Destroy(glow); }
}
