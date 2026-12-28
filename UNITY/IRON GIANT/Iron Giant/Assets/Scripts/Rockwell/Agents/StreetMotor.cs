using UnityEngine;

// The lane is a one-dimensional route in the same frame as the generated shops.
public sealed class StreetMotor : MonoBehaviour
{
    Transform thighL,thighR,armL,armR;
    Quaternion l,r,a,b;
    public void Rig(Animator body)
    {
        thighL=body.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        thighR=body.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        armL=body.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        armR=body.GetBoneTransform(HumanBodyBones.RightUpperArm);
        l=thighL.localRotation;r=thighR.localRotation;
        void SetArm(Transform arm,HumanBodyBones joint,float side)
        {
            var elbow=body.GetBoneTransform(joint);
            var direction=transform.TransformDirection(new Vector3(side*.17f,-1,.12f));
            arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,direction)*arm.rotation;
        }
        SetArm(armL,HumanBodyBones.LeftLowerArm,-1);
        SetArm(armR,HumanBodyBones.RightLowerArm,1);
        a=armL.localRotation;b=armR.localRotation;
    }

    public bool FitCast(Transform root)
    {
        var bones=root.GetComponentsInChildren<Transform>(true);
        Transform Bone(string n)=>System.Array.Find(bones,t=>t.name==n);
        var left=Bone("LeftArm"); var right=Bone("RightArm");
        if(!left||!right||!Bone("LeftUpLeg")||!Bone("RightUpLeg")||!Bone("LeftForeArm")||!Bone("RightForeArm"))return false;
        thighL=Bone("LeftUpLeg"); thighR=Bone("RightUpLeg");
        armL=left; armR=right;
        foreach(var arm in new[]{left,right}){
            var elbow=Bone(arm==left?"LeftForeArm":"RightForeArm");
            Vector3 outward=(elbow.position-arm.position).normalized;
            arm.rotation=Quaternion.FromToRotation(outward,-transform.up+.28f*outward)*arm.rotation;
        }
        l=thighL.localRotation;r=thighR.localRotation;a=left.localRotation;b=right.localRotation;
        return true;
    }

    void Animate(Transform joint,Quaternion rest,float angle)
    {
        joint.localRotation=Quaternion.AngleAxis(angle,joint.parent.InverseTransformDirection(transform.right))*rest;
    }
    public Transform leftLeg,rightLeg;
    public bool Arrived => Mathf.Abs(Axis-goal)<.12f;
    public bool Blocked { get; private set; }
    bool across;
    float Axis=>across?transform.position.x:transform.position.z;
    float StartAxis=>across?origin.x:origin.z;
    public float LocalZ => Axis-StartAxis-routeCenter;
    [SerializeField] float goal;
    float speed, stride, nextCheck, lane;
    Vector3 origin;
    RockwellCoastalScenery coast;
    StreetSense sense;

    public void Bind(Vector3 anchor,float x,float z,RockwellCoastalScenery ground)
    {
        sense=GetComponent<StreetSense>();
        origin=anchor;
        coast=ground;
        lane=x;
        transform.position=Point(z);
        goal=Axis;
    }
    float routeCenter,routeRadius;
    public void SetRoute(float center,float radius,bool horizontal=false)
    {
        routeCenter=center;
        across=horizontal;
        routeRadius=radius;
    }
    Vector3 Point(float t){
        float x=across?routeCenter+t:lane,z=across?lane:routeCenter+t;
        return origin+new Vector3(x,coast.FloorHeight(x,z)+.1f,z);
    }
    public void ShiftRoute(Vector3 offset){
        lane+=across?offset.z:offset.x;
        routeCenter+=across?offset.x:offset.z;
        goal+=across?offset.x:offset.z;
    }
    public void Go(float z,float pace=1)
    {
        goal=StartAxis+routeCenter+(routeRadius>0?Mathf.Clamp(z,-routeRadius,routeRadius):Mathf.Clamp(z,-25.5f,19.5f));
        speed=pace*sense.profile.speed;
    }
    public void Face(Vector3 point)
    {
        speed=0;
        var dir=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
        if(dir.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(dir);
    }
    public void Evade(Vector3 hazard)
    {
        float best=LocalZ,score=-1;
        foreach(float z in sense.profile.shelters)
        {
            float separation=Mathf.Abs(StartAxis+routeCenter+z-(across?hazard.x:hazard.z));
            if((z-LocalZ)*((across?hazard.x:hazard.z)-Axis)>0) separation*=.1f;
            if(separation>score){score=separation;best=z;}
        }
        Go(best,1.8f);
    }

    void Update()
    {
        if(!sense || sense.Suspended || Time.timeScale<=0) return;
        bool walk=speed>0 && !Arrived;
        if(walk)
        {
            var direction=(across?Vector3.right:Vector3.forward)*Mathf.Sign(goal-Axis);
            transform.rotation=Quaternion.LookRotation(direction);
            if(Time.time>=nextCheck)
            {
                nextCheck=Time.time+.1f;
                Blocked=Physics.SphereCast(transform.position+Vector3.up*.83f,.21f,direction,out _,.56f,sense.profile.layers,QueryTriggerInteraction.Ignore);
            }
            if(!Blocked)
            {
                transform.position=Point(Mathf.MoveTowards(LocalZ,goal-StartAxis-routeCenter,speed*Time.deltaTime));
                SnowTracks.Walk(transform,.22f);
                stride+=Time.deltaTime*speed*6;
            }
        }
        else Blocked=false;
        float swing=walk&&!Blocked?Mathf.Sin(stride)*22:0;
        if(thighL)
        {
            Animate(thighL,l,swing);Animate(thighR,r,-swing);
            Animate(armL,a,-swing*.78f);Animate(armR,b,swing*.78f);
            return;
        }
        leftLeg.localRotation=Quaternion.Euler(swing,0,0);
        rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
    }
}
