using UnityEngine;
using System.Collections.Generic;

public sealed partial class ForestChapter
{
    // One-dimensional collision along the same measured trail used by the camera.
    sealed class Crossing
    {
        public float first,last,height;
        public bool returning;
        public Transform art;
    }

    readonly List<Crossing> crossings=new();
    readonly List<GameObject> cues=new();
    Mesh treadMesh;
    Material forestInk;
    float jumpGrace,jumpQueue;
    bool ran,jumped,blocked;

    Transform Shape(Transform root,string label,PrimitiveType type,Vector3 position,Vector3 size,Color tint)
    {
        var g=GameObject.CreatePrimitive(type);
        g.name=label;
        g.transform.SetParent(root,false);
        g.transform.localPosition=position;
        g.transform.localScale=size;
        g.GetComponent<Collider>().enabled=false;
        var renderer=g.GetComponent<Renderer>();
        renderer.sharedMaterial=forestInk;
        var props=new MaterialPropertyBlock();
        props.SetColor("_BaseColor",tint);
        renderer.SetPropertyBlock(props);
        return g.transform;
    }

    void BuildCrossings()
    {
        if(Replay)return;
        forestInk=new Material(giantCartoon);
        RockwellRoadside.Style(forestInk);
        forestInk.SetFloat("_MinimumShade",.56f);
        treadMesh=GroundTracks.Sole(true);
        var street=FindFirstObjectByType<RockwellRoadside>();
        float length=End-9;
        for(int i=0;i<13;i++)
        {
            float at=Mathf.Lerp(21,length-24,i/12f);
            Add(at,i%4==2?1.06f:.56f+.13f*(i%3),i%4==2,false);
            if(i%3==1)Add(at+6.6f,.93f,false,false);
            if(i!=12)Add(at+14,i%3==0?1.08f:.85f,i%3==0,true);
            for(int j=0;j<2;j++)
            {
                float d=at-10+j*5;
                Vector3 side=Vector3.Cross(Vector3.up,Along(d));
                var p=Point(d)+side*(j==0?.53f:-.53f);
                p.y=ground.SampleHeight(p)+ground.transform.position.y+.045f;
                var normal=ground.terrainData.GetInterpolatedNormal(
                    (p.x-ground.transform.position.x)/ground.terrainData.size.x,
                    (p.z-ground.transform.position.z)/ground.terrainData.size.z);
                var tread=new GameObject("Giant tread",typeof(MeshFilter),typeof(MeshRenderer));
                tread.transform.SetParent(transform,false);
                tread.transform.SetPositionAndRotation(p,Quaternion.LookRotation(Vector3.ProjectOnPlane(Along(d),normal),normal));
                tread.transform.localScale=new Vector3(2.5f,1,4.2f);
                tread.GetComponent<MeshFilter>().sharedMesh=treadMesh;
                var r=tread.GetComponent<MeshRenderer>();
                r.sharedMaterial=forestInk;
                var block=new MaterialPropertyBlock();
                block.SetColor("_BaseColor",new Color(.14f,.095f,.07f));
                r.SetPropertyBlock(block);
            }
        }

        void Add(float at,float height,bool car,bool returning)
        {
            var root=new GameObject(car?"Bitten sedan":"Snapped pine").transform;
            root.SetParent(transform,false);
            root.SetPositionAndRotation(Point(at),Quaternion.LookRotation(Along(at)));
            var wreck=car && street?street.DisplayCar(root,true):null;
            float width=height;
            if(wreck)
            {
                wreck.localRotation=Quaternion.identity;
                var bounds=new Bounds();
                bool first=true;
                foreach(var r in wreck.GetComponentsInChildren<MeshRenderer>())
                {
                    if(r.forceRenderingOff)continue;
                    var m=root.worldToLocalMatrix*r.localToWorldMatrix;
                    var b=r.localBounds;
                    for(int k=0;k<8;k++)
                    {
                        var v=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(
                            (k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1)));
                        if(first){bounds=new Bounds(v,Vector3.zero);first=false;}
                        bounds.Encapsulate(v);
                    }
                }
                width=2.65f;
                var fit=new Vector3(1,height/Mathf.Max(.1f,bounds.size.y),width/Mathf.Max(.1f,bounds.size.z));
                wreck.localScale=Vector3.Scale(wreck.localScale,fit);
                wreck.localPosition=-Vector3.Scale(bounds.center-Vector3.up*bounds.extents.y,fit);
            }
            else
            {
                var bark=new Color(.43f,.21f,.1f);
                var wood=new Color(.96f,.66f,.32f);
                var center=Vector3.up*height*.5f;
                Shape(root,"Log",PrimitiveType.Cylinder,center,new Vector3(height,1.52f,height),bark).localRotation=Quaternion.Euler(0,0,90);
                Shape(root,"Sapwood",PrimitiveType.Cylinder,center+Vector3.right*1.52f,new Vector3(height*.82f,.02f,height*.82f),wood).localRotation=Quaternion.Euler(0,0,90);
                Shape(root,"Stump",PrimitiveType.Cylinder,new Vector3(-1.68f,.57f,0),new Vector3(.74f,.57f,.76f),bark);
                for(int n=-1;n<=1;n++)
                    Shape(root,"Split",PrimitiveType.Cube,new Vector3(-1.68f,1.17f,n*.17f),new Vector3(.24f,.45f,.13f),wood).localRotation=Quaternion.Euler(18*n,0,12*n);
            }
            crossings.Add(new Crossing{first=at-width*.5f-.16f,last=at+width*.5f+.16f,height=height,art=root,returning=returning});
            if(returning)root.gameObject.SetActive(false);
        }
    }

    void AdvanceTrail(float dt,bool request)
    {
        if(request)jumpQueue=.13f;
        bool chase=State==Phase.Chasing || State==Phase.Recovering;
        blocked=false;
        // Limit the step so a low frame rate cannot tunnel through the narrow logs.
        while(dt>0)
        {
            float step=Mathf.Min(dt,1f/90);
            dt-=step;
            if(Grounded)jumpGrace=.09f;
            if(jumpQueue>0 && jumpGrace>0)
            {
                vertical=7.7f;
                jumpQueue=jumpGrace=0;
                Grounded=false;
                jumped=true;
                HogarthMovement.TakeOff(animator);
            }
            jumpGrace-=step;
            jumpQueue-=step;
            float next=Mathf.Clamp(distance+speed*step,0,End-9);
            float floor=0;
            foreach(var c in crossings)
            {
                if((c.returning&&!chase) || next<c.first || next>c.last)continue;
                if(lift+.001f<c.height && (distance<c.first || distance>c.last))
                {
                    next=distance<c.first?c.first-.0001f:c.last+.0001f;
                    blocked=true;
                    speed=0;
                }
                else floor=c.height;
            }
            distance=next;
            vertical-=23*step;
            lift+=vertical*step;
            bool landed=lift<=floor && vertical<=0;
            if(landed)
            {
                if(!Grounded && vertical< -2)HogarthMovement.LandSoftly(animator);
                lift=floor;
                vertical=0;
            }
            Grounded=landed;
        }
    }

    void TrailCue()
    {
        int cue=-1;
        if(!Paused && !Replay && State==Phase.Exploring)
        {
            if(distance<1)cue=0;
            else if(!ran && distance<15)cue=1;
            if(Mathf.Abs(speed)>5.6f)ran=true;
            if((!jumped && distance>14 && distance<21) || blocked)cue=2;
        }
        else if(!Paused && State==Phase.Chasing && Time.time-turnedAt<1.6f)cue=3;
        for(int i=0;i<cues.Count;i++)
            if(cues[i].activeSelf!=(i==cue))cues[i].SetActive(i==cue);
    }

    float caughtAt;
    Vector3 grabStart;
    void CatchPose()
    {
        if(!animator.isHuman || !pursuerAnimator.isHuman || !soleB)return;
        float age=Time.time-caughtAt;
        float reach=Mathf.SmoothStep(0,1,age/.8f);
        float raise=Mathf.SmoothStep(0,1,(age-.82f)/1.42f);
        float lean=reach*(1-.82f*raise);
        var up=Vector3.up;
        var front=pursuer.forward;
        var side=pursuer.right;
        Transform Bone(HumanBodyBones id)=>pursuerAnimator.GetBoneTransform(id);
        var hips=Bone(HumanBodyBones.Hips);
        var spine=Bone(HumanBodyBones.Spine);
        var head=Bone(HumanBodyBones.Head);
        var upper=Bone(HumanBodyBones.RightUpperArm);
        var elbow=Bone(HumanBodyBones.RightLowerArm);
        var wrist=Bone(HumanBodyBones.RightHand);
        var left=Bone(HumanBodyBones.LeftFoot);
        var right=Bone(HumanBodyBones.RightFoot);
        Vector3 l=left.position,r=right.position;
        hips.position-=(up*.31f+front*.055f)*giantHeight*lean;
        spine.rotation=Quaternion.AngleAxis(47*lean,side)*spine.rotation;
        head.rotation=Quaternion.AngleAxis(19*raise,side)*head.rotation;
        Vector3 high=pursuer.position+(up*.69f+front*.255f+side*.13f)*giantHeight;
        var target=Vector3.Lerp(grabStart,high,raise)+up*(Mathf.Sin(age*2)*.13f*raise);
        var grip=Bone(HumanBodyBones.RightIndexProximal);
        var thumb=Bone(HumanBodyBones.RightThumbProximal);
        Vector3 Pin()=>grip && thumb?(grip.position+thumb.position)*.5f:wrist.position;
        // Position the pinch first. Bend the knees to close any remaining reach gap.
        var offset=Pin()-wrist.position;
        var rotation=wrist.rotation;
        if(offset.sqrMagnitude>.0001f)
        {
            var down=Vector3.Lerp(-up,front,raise).normalized;
            rotation=Quaternion.Slerp(rotation,Quaternion.FromToRotation(offset,down)*rotation,reach);
            offset=rotation*Quaternion.Inverse(wrist.rotation)*offset;
        }
        var goal=target-offset;
        float span=Vector3.Distance(upper.position,elbow.position)+Vector3.Distance(elbow.position,wrist.position);
        var delta=goal-upper.position;
        hips.position+=delta.normalized*Mathf.Max(0,delta.magnitude-span+.04f)*reach;
        GiantVehicleThrow.SolveLimb(Bone(HumanBodyBones.LeftUpperLeg),Bone(HumanBodyBones.LeftLowerLeg),left,l,front-side*.46f);
        GiantVehicleThrow.SolveLimb(Bone(HumanBodyBones.RightUpperLeg),Bone(HumanBodyBones.RightLowerLeg),right,r,front+side*.46f);
        GiantVehicleThrow.SolveLimb(upper,elbow,wrist,Vector3.Lerp(wrist.position,goal,reach),side-front*.3f);
        wrist.rotation=rotation;
        float hold=Mathf.SmoothStep(0,1,(age-.76f)/.06f);
        if(grip && thumb)
        {
            var centre=Pin();
            for(int i=0;i<2;i++)
            {
                var digit=i==0?grip:thumb;
                if(digit.childCount==0)continue;
                var axis=digit.GetChild(0).position-digit.position;
                var curl=Quaternion.FromToRotation(axis,centre-digit.position);
                digit.rotation=Quaternion.Slerp(Quaternion.identity,curl,.53f*hold)*digit.rotation;
            }
        }
        if(hold>0)
        {
            float flip=Mathf.SmoothStep(0,1,(age-.91f)/.84f);
            float swing=Mathf.Sin(age*4.4f)*12+Mathf.Sin(age*7)*4;
            playerVisual.rotation=Quaternion.AngleAxis((178+swing)*flip,side)*Quaternion.LookRotation(Along(distance)*facing);
            void Kick(HumanBodyBones id,float scale,float phase)
            {
                var joint=animator.GetBoneTransform(id);
                if(joint)joint.rotation=Quaternion.AngleAxis(scale*flip*Mathf.Sin(age*8+phase),side)*joint.rotation;
            }
            Kick(HumanBodyBones.LeftUpperLeg,41,0);
            Kick(HumanBodyBones.LeftLowerLeg,32,1);
            Kick(HumanBodyBones.LeftUpperArm,64,1.3f);
            Kick(HumanBodyBones.RightUpperArm,73,4.2f);
            Kick(HumanBodyBones.Spine,12,.4f);
            playerVisual.position+=(Pin()-soleB.position)*hold;
        }
        var focus=Vector3.Lerp(grabStart+up*2,Pin()-up*.65f,raise);
        var view=forestCamera.transform;
        var look=Quaternion.LookRotation(side+front*.2f+Vector3.down*.13f);
        forestCamera.orthographicSize=Mathf.Lerp(forestCamera.orthographicSize,Mathf.Lerp(5.2f,2.95f,raise),reach);
        view.SetPositionAndRotation(Vector3.Lerp(view.position,focus-look*Vector3.forward*36,reach),Quaternion.Slerp(view.rotation,look,reach));
        forestCamera.nearClipPlane=24;
    }
}
