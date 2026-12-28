using UnityEngine;

public partial class IronGiantMovement
{
    [Header("Takeoff and high steps")]
    [SerializeField, Range(.4f,1.4f)] float launchDuration=.84f;
    [SerializeField, Range(.2f,.74f)] float crouchDepth=.62f;
    [SerializeField, Range(.25f,.82f)] float maximumStepFraction=.76f;
    float windup, thrust, stepTime;
    const float LiftTime=1.12f;
    const float BlendTime=.46f;
    float lift;
    void Rise(){
        float remaining=Mathf.Max(0,lift-Time.deltaTime);
        // Integral of a decaying launch velocity, in world metres.
        float Height(float t)=>7*t+6*t*t/LiftTime;
        var flags=characterController.Move(Vector3.up*(Height(lift)-Height(remaining)));
        lift=remaining;
        if((flags&CollisionFlags.Above)!=0)lift=0;
        if(lift>0)return;
        isFlying=true;
        thrust=(flags&CollisionFlags.Above)==0?BlendTime:0;
        if(animator){
            animator.SetBool(IsGroundedHash,false);
            animator.SetBool(IsFlyingHash,true);
            int state=Animator.StringToHash("Base Layer.Flying");
            if(animator.HasState(0,state))animator.CrossFadeInFixedTime(state,BlendTime,0,0);
        }
    }
    Vector3 stepStart, stepEnd, plant;
    Collider support;
    bool leftStep;

    bool GroundAction => windup>0 || stepTime>0 || lift>0;

    bool AdvanceAction()
    {
        if(lift>0){Rise();return true;}
        if(windup>0)
        {
            windup-=Time.deltaTime;
            if(windup<=0)
            {
                windup=0;
                lift=LiftTime;
                isGrounded=false;
                verticalVelocity=0;
                PlayFlightEffects();
                RockwellComicEffects.Flight(transform.position+Vector3.up*1.8f);
                Rise();
            }
            return true;
        }
        if(stepTime<=0)return false;
        if(!support || !support.enabled || !support.gameObject.activeInHierarchy)
        {
            stepTime=0;
            return false;
        }
        stepTime=Mathf.Min(1,stepTime+Time.deltaTime/1.12f);
        float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.72f,stepTime));
        float across=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.71f,1,stepTime));
        var target=Vector3.Lerp(stepStart,stepEnd,across);
        target.y=Mathf.Lerp(stepStart.y,stepEnd.y+.2f,rise)-.2f*across;
        var flags=characterController.Move(target-transform.position);
        if(stepTime>=1 || (flags & CollisionFlags.Above)!=0)
        {
            stepTime=0;
            verticalVelocity=groundedForce;
        }
        return true;
    }

    bool TryHighStep(Vector3 forward)
    {
        var bounds=characterController.bounds;
        float radius=bounds.extents.x;
        float height=bounds.size.y;
        Vector3 bottom=bounds.center-Vector3.up*bounds.extents.y;
        if(!Physics.Raycast(bottom+Vector3.up*height*.22f,forward,out var wall,radius+1.6f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
        if(wall.collider is TerrainCollider || wall.transform.IsChildOf(transform) ||
            (wall.rigidbody && !wall.rigidbody.isKinematic) || Vector3.Dot(wall.normal,forward)>-.78f)return false;
        float span=height*maximumStepFraction;
        var seek=bottom+forward*(wall.distance+radius+.38f)+Vector3.up*(span+.1f);
        if(!Physics.Raycast(seek,Vector3.down,out var roof,span,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || roof.normal.y<.96f || roof.collider is TerrainCollider || (roof.rigidbody && !roof.rigidbody.isKinematic))return false;
        float climb=roof.point.y-bottom.y;
        if(climb<height*.22f || climb>span || roof.collider.bounds.size.x<radius*1.9f || roof.collider.bounds.size.z<radius*1.9f)return false;
        Vector3 axis=Vector3.up*(height-radius*2);
        var lower=bottom+Vector3.up*radius;
        var lift=Vector3.up*(climb+.23f);
        if(Physics.CapsuleCast(lower,lower+axis,radius*.96f,Vector3.up,climb+.23f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || Physics.CheckCapsule(lower+lift,lower+axis+lift,radius*.96f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || Physics.CapsuleCast(lower+lift,lower+axis+lift,radius*.96f,forward,wall.distance+radius+.38f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
        leftStep=!leftStep;
        var lateral=Vector3.Cross(Vector3.up,forward)*(leftStep?-1:1);
        var foot=roof.point-forward*(radius*.48f)+lateral*radius*.55f;
        if(!Physics.Raycast(foot+Vector3.up,Vector3.down,out var pad,1.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || pad.normal.y<.95f || Mathf.Abs(pad.point.y-roof.point.y)>.15f)return false;
        support=roof.collider;
        stepStart=transform.position;
        stepEnd=stepStart+roof.point-bottom+Vector3.up*.03f;
        plant=pad.point;
        stepTime=.001f;
        return true;
    }

    void PoseAction()
    {
        if(!animator || !animator.isHuman || !animator.isInitialized || Time.timeScale<=0)return;
        Transform Bone(HumanBodyBones id)=>animator.GetBoneTransform(id);
        var hips=Bone(HumanBodyBones.Hips);
        var spine=Bone(HumanBodyBones.Spine);
        var lf=Bone(HumanBodyBones.LeftFoot);
        var rf=Bone(HumanBodyBones.RightFoot);
        if(!hips || !spine || !lf || !rf)return;
        Vector3 l=lf.position,r=rf.position;
        var t=1-windup/launchDuration;
        float bend=windup>0?Mathf.SmoothStep(0,1,t/.68f)*(1-Mathf.SmoothStep(0,1,(t-.78f)/.22f)):0;
        var legLength=Vector3.Distance(hips.position,lf.position);
        hips.position-=(Vector3.up*crouchDepth+transform.forward*.22f)*legLength*bend;
        spine.rotation=Quaternion.AngleAxis(38*bend,transform.right)*spine.rotation;
        void PoseLeg(bool left,Vector3 goal,Transform foot)
        {
            if(stepTime>0)
            {
                if(left!=leftStep)return;
                float weight=Mathf.SmoothStep(0,1,stepTime/.36f)*(1-Mathf.SmoothStep(0,1,(stepTime-.8f)/.2f));
                goal=Vector3.Lerp(goal,plant+Vector3.up*(legLength*.13f),weight);
                goal+=Vector3.up*(Mathf.Sin(Mathf.Clamp01(stepTime/.36f)*Mathf.PI)*legLength*.35f);
            }
            var thigh=Bone(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            var knee=Bone(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            var rotation=foot.rotation;
            GiantVehicleThrow.SolveLimb(thigh,knee,foot,goal,transform.forward+transform.right*(left?-.13f:.13f));
            foot.rotation=rotation;
        }
        PoseLeg(true,l,lf);
        PoseLeg(false,r,rf);
    }
}