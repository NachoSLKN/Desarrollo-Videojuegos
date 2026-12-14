using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Experimental.Animations;

// The controllers still own steering and the single collision-resolved Move.
[DefaultExecutionOrder(65)]
public sealed class SwimMotion : MonoBehaviour
{
    Animator rig;
    CharacterController body;
    bool giant, afloat;
    float level,height,stroke,blend,motion,entryTime;
    int tick;
    PlayableGraph entry;
    AnimationPlayableOutput output;
    Material white,ink;
    LineRenderer[] rings;
    Vector3[] centers;
    float[] times;
    int next;
    float lastWake;
    Vector3 lastPoint;
    public bool Swimming=>afloat;
    public Vector3 SurfaceFocus=>rig&&rig.isHuman?Bone(HumanBodyBones.Head).position:transform.position;

    public static void Apply(CharacterController controller,Animator animator,bool large,ref Vector3 planar,ref float vertical)
    {
        if(!RockwellCoastalScenery.WaterAt(controller.transform.position,out float y))return;
        var bounds=controller.bounds;
        float depth=y-bounds.min.y;
        if(depth<-.03f)return;
        if(!controller.TryGetComponent<SwimMotion>(out var swim))
            swim=controller.gameObject.AddComponent<SwimMotion>();
        swim.body=controller;swim.rig=animator;swim.giant=large;
        swim.tick=Time.frameCount;swim.level=y;swim.height=bounds.size.y;
        float draft=swim.height*(large?.17f:.55f);
        bool deep=depth>draft*(swim.afloat?.78f:.95f);
        if(deep)
        {
            if(!swim.afloat&&planar.sqrMagnitude>.36f)swim.BeginDive();
            planar*=.67f;
            float bob=Mathf.Sin(Time.time*2.7f)*draft*.035f;
            vertical=Mathf.Clamp((depth-draft+bob)*6,-2,swim.height*1.6f);
        }
        swim.afloat=deep;
    }

    void BeginDive()
    {
        if(!rig||!rig.isHuman||entry.IsValid())return;
        var source=Resources.Load<SwimEntry>("SwimEntry");
        if(!source||!source.dive)return;
        entry=PlayableGraph.Create("Water entry");
        var clip=AnimationClipPlayable.Create(entry,source.dive);
        clip.SetTime(source.dive.length*.29f);
        clip.SetApplyFootIK(false);
        output=AnimationPlayableOutput.Create(entry,"Dive",rig);
        output.SetSourcePlayable(clip);
        output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
        output.SetWeight(0);
        entryTime=0;
        entry.Play();
    }

    void LateUpdate()
    {
        if(Time.timeScale<=0)return;
        float dt=Time.deltaTime;
        bool wet=tick==Time.frameCount;
        if(!wet)afloat=false;
        if(entry.IsValid())
        {
            entryTime+=dt;
            if(!afloat||entryTime>=.78f)entry.Destroy();
            else output.SetWeight(.73f*Mathf.Sin(Mathf.PI*entryTime/.78f));
        }
        if(wet)
        {
            var vel=Vector3.ProjectOnPlane(body.velocity,Vector3.up);
            motion=Mathf.MoveTowards(motion,Mathf.Clamp01(vel.magnitude/(giant?3:1.55f)),dt*5);
            Vector3 p=body.bounds.center;p.y=level+.105f;
            float interval=motion>.12f?.22f:1.25f;
            if(rings==null||Time.time-lastWake>interval||(lastPoint-p).sqrMagnitude>height*height*.25f)
                Ripple(p);
        }
        if(rings!=null)DrawWakes();
        blend=Mathf.MoveTowards(blend,afloat?1:0,dt*3);
        if(blend<=0||!rig||!rig.isHuman||!rig.isInitialized)return;
        stroke+=dt*(giant?2.35f:3.6f)*(.66f+.48f*motion);
        Pose();
    }

    Transform Bone(HumanBodyBones id)=>rig.GetBoneTransform(id);
    void Aim(Transform a,Transform b,Vector3 world)
    {
        if(!a||!b)return;
        var delta=Quaternion.FromToRotation(b.position-a.position,world);
        a.rotation=Quaternion.Slerp(Quaternion.identity,delta,blend)*a.rotation;
    }
    void Pose()
    {
        var hips=Bone(HumanBodyBones.Hips);
        var head=Bone(HumanBodyBones.Head);
        if(!hips||!head)return;
        Vector3 forward=transform.forward,right=transform.right,up=Vector3.up;
        float lean=giant?Mathf.Lerp(.58f,.72f,motion):Mathf.Lerp(.29f,.65f,motion);
        var torso=Vector3.Slerp(up,forward,lean);
        Aim(hips,head,torso);
        head.rotation=Quaternion.Slerp(head.rotation,Quaternion.LookRotation(forward,up),blend);
        Vector3 goal=body.bounds.center;
        goal.y=level-height*(giant?.049f:.109f)+Mathf.Sin(stroke)*height*.012f;
        goal-=forward*(height*lean*.18f);
        hips.position=Vector3.Lerp(hips.position,goal,blend);
        for(int i=0;i<2;i++)
        {
            bool left=i==0;
            Vector3 side=left?-right:right;
            float t=stroke+i*Mathf.PI;
            float reach=Mathf.Cos(t),lift=Mathf.Sin(t);
            var shoulder=Bone(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var elbow=Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=Bone(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            Aim(shoulder,elbow,side*(.35f+.42f*(1-motion))+forward*reach*motion+up*(lift*.65f*motion-.32f));
            Aim(elbow,hand,forward*(.65f+.48f*reach)+side*.23f-up*(.6f-.45f*lift));
            var thigh=Bone(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            var knee=Bone(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            var foot=Bone(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            float kick=Mathf.Sin(stroke*3+i*Mathf.PI);
            Aim(thigh,knee,-torso+side*.13f+up*(kick*.21f));
            Aim(knee,foot,-torso+up*(.32f+kick*.32f));
        }
    }

    void Ripple(Vector3 p)
    {
        if(rings==null)
        {
            white=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.86f,.96f,.96f),renderQueue=3021};
            white.SetFloat("_Cull",0);
            ink=new Material(white){color=new Color(.07f,.13f,.19f),renderQueue=3020};
            rings=new LineRenderer[16];centers=new Vector3[8];times=new float[8];
            for(int j=0;j<16;j++)
            {
                var line=rings[j]=new GameObject("Wake").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.useWorldSpace=true;line.loop=true;line.positionCount=36;
                line.alignment=LineAlignment.TransformZ;
                line.sharedMaterial=j%2==0?ink:white;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                line.enabled=false;times[j/2]=-100;
            }
        }
        lastPoint=centers[next]=p;lastWake=times[next]=Time.time;
        next=(next+1)%times.Length;
    }
    void DrawWakes()
    {
        for(int i=0;i<times.Length;i++)
        {
            float age=(Time.time-times[i])/1.65f;
            var edge=rings[2*i];var crest=rings[2*i+1];
            edge.enabled=crest.enabled=age<1;
            if(age>=1)continue;
            edge.transform.rotation=crest.transform.rotation=Quaternion.LookRotation(Vector3.up);
            float radius=(giant?2.15f:.27f)+age*(giant?4.7f:1.5f);
            edge.widthMultiplier=(giant?.31f:.082f)*(1-age*.86f);
            crest.widthMultiplier=edge.widthMultiplier*.66f;
            for(int j=0;j<36;j++)
            {
                float a=j*Mathf.PI/18;
                float r=radius*(1+.035f*Mathf.Sin(a*5+age*7));
                var p=centers[i]+new Vector3(Mathf.Cos(a)*r,.026f*Mathf.Sin(a*3+age*8),Mathf.Sin(a)*r);
                edge.SetPosition(j,p);crest.SetPosition(j,p+Vector3.up*.008f);
            }
        }
    }
    void OnDisable()
    {
        if(entry.IsValid())entry.Destroy();
        afloat=false;blend=0;
        if(rings!=null)foreach(var line in rings)if(line)line.enabled=false;
    }
    void OnDestroy(){Destroy(white);Destroy(ink);}
}
