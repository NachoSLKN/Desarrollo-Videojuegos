using UnityEngine;

// After aiming, before eye sockets and modular armor follows the wrists.
[DefaultExecutionOrder(150)]
public sealed class RailPose : MonoBehaviour
{
    Animator mechanic;
    AnimatorCullingMode previous;
    RailwayRepair rail;
    SiegeArmor siege;
    float start;
    public Transform Spine {get;private set;}
    public static RailPose Begin(Transform actor,RailwayRepair track)
    {
        var skin=actor.GetComponent<BookGiantSkin>();
        var anim=skin && skin.Wearing ? skin.GetComponentInChildren<Animator>(false) : actor.GetComponent<Animator>();
        if(skin && skin.Wearing)
            foreach(var candidate in skin.GetComponentsInChildren<Animator>())
                if(candidate.transform!=actor && candidate.isHuman){anim=candidate;break;}
        if(!anim || !anim.isHuman)return null;
        var pose=actor.gameObject.AddComponent<RailPose>();
        pose.mechanic=anim;
        pose.previous=anim.cullingMode;
        anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        pose.rail=track;
        pose.siege=actor.GetComponent<SiegeArmor>();
        pose.start=Time.time;
        return pose;
    }
    void OnDisable(){if(mechanic)mechanic.cullingMode=previous;}
    public void End(){enabled=false;Destroy(this);}
    void LateUpdate()
    {
        if(!rail || !mechanic || !mechanic.isInitialized || !mechanic.enabled || Time.timeScale<=0)return;
        var spine=Spine=mechanic.GetBoneTransform(HumanBodyBones.Spine);
        if(!spine)return;
        var forward=transform.forward;
        float shotTime=Time.time-start;
        float reach=Mathf.SmoothStep(0,1,shotTime/.7f);
        var hips=mechanic.GetBoneTransform(HumanBodyBones.Hips);
        var left=mechanic.GetBoneTransform(HumanBodyBones.LeftFoot);
        var rightFoot=mechanic.GetBoneTransform(HumanBodyBones.RightFoot);
        if(hips && left && rightFoot){
            var l=left.position;var r=rightFoot.position;
            hips.position-=Vector3.up*(Mathf.Max(0,hips.position.y-(l.y+r.y)*.5f)*.49f*reach);
            void Plant(bool rightSide,Transform foot,Vector3 goal){
                var thigh=mechanic.GetBoneTransform(rightSide?HumanBodyBones.RightUpperLeg:HumanBodyBones.LeftUpperLeg);
                var knee=mechanic.GetBoneTransform(rightSide?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg);
                var rot=foot.rotation;
                GiantVehicleThrow.SolveLimb(thigh,knee,foot,goal,forward+transform.right*(rightSide?.25f:-.25f));
                foot.rotation=rot;
            }
            Plant(false,left,l);Plant(true,rightFoot,r);
        }
        spine.rotation=Quaternion.AngleAxis(44*reach,transform.right)*spine.rotation;
        var head=mechanic.GetBoneTransform(HumanBodyBones.Head);
        if(head)head.rotation=Quaternion.AngleAxis(15,transform.right)*head.rotation;
        for(int i=0;i<2;i++)
        {
            // The Giant faces across the track. His right hand closes the west hinge.
            bool right=i==0;
            var arm=mechanic.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
            var elbow=mechanic.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
            var hand=mechanic.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
            var grip=rail.Joint(i)+rail.transform.forward*(right?-1.35f:1.35f)+Vector3.up*.6f;
            var pole=transform.right*(right?1:-1)-forward*.5f-Vector3.up*.42f;
            GiantVehicleThrow.SolveLimb(arm,elbow,hand,Vector3.Lerp(hand.position,grip,reach),pole);
        }
        if(siege && mechanic.transform==transform)siege.FollowRepair();
    }
}
