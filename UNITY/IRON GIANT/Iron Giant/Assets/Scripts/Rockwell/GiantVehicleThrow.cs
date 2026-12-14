using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(460)]
public sealed class GiantVehicleThrow : MonoBehaviour
{
    enum Pose { Free, Reach, Lift, Carry, Throw, Finish }
    Pose pose;
    Transform spine,upper,lower,hand;
    IronGiantMovement driver;
    HogarthMovement boy;
    Animator animator;
    ThrowableVehicle held;
    float elapsed;
    bool queued;
    Vector3 pickup, aim;
    Quaternion initial;
    public bool Busy=>pose!=Pose.Free;

    void Start()
    {
        driver=GetComponent<IronGiantMovement>();
        boy=FindFirstObjectByType<HogarthMovement>();
        animator=GetComponentInChildren<Animator>();
        if(!animator || !animator.isHuman){enabled=false;return;}
        spine=animator.GetBoneTransform(HumanBodyBones.Spine);
        upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
        enabled=spine && upper && lower && hand;
    }

    void Change(Pose next){pose=next;elapsed=0;}
    void OnDisable()=>Cancel();
    void Cancel()
    {
        if(held)held.Release(Vector3.down,false);
        held=null;
        queued=false;
        Change(Pose.Free);
    }

    void Update()
    {
        if(Time.timeScale<=0)return;
        if(!driver || !driver.isActiveAndEnabled || !driver.HasControl || boy && boy.IsAttached)
        {
            if(Busy)Cancel();
            return;
        }
        if(Keyboard.current?.gKey.wasPressedThisFrame!=true)return;
        if(pose==Pose.Carry){Change(Pose.Throw);return;}
        if(pose==Pose.Reach || pose==Pose.Lift){queued=true;return;}
        if(Busy)return;
        float best=12f;
        foreach(var car in FindObjectsByType<ThrowableVehicle>(FindObjectsSortMode.None))
        {
            if(!car.Available)continue;
            var delta=car.Center-transform.position;
            if(Vector3.Dot(transform.forward,delta.normalized)<-.32f)continue;
            var range=delta.magnitude;
            if(range>=best || Physics.Linecast(upper.position,car.Center,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(car.transform) && !hit.transform.IsChildOf(transform))continue;
            best=range;
            held=car;
        }
        if(!held)return;
        pickup=held.Center;
        initial=held.transform.rotation;
        held.Grab(GetComponent<CharacterController>());
        Change(Pose.Reach);
    }

    void LateUpdate()
    {
        if(!Busy || Time.timeScale<=0)return;
        if(pose!=Pose.Finish && (!held || !held.gameObject.activeInHierarchy)){Cancel();return;}
        elapsed+=Time.deltaTime;
        var cam=Camera.main;
        var forward=cam?cam.transform.forward:transform.forward;
        aim=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
        if(aim.sqrMagnitude<.01f)aim=transform.forward;
        var right=transform.right;
        float arm=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
        float bend=pose==Pose.Reach?Ease(elapsed/.4f):pose==Pose.Lift?1-Ease(elapsed/.55f):0;
        var toward=Vector3.ProjectOnPlane(pickup-transform.position,Vector3.up).normalized;
        spine.rotation=Quaternion.AngleAxis(68*bend,Vector3.Cross(Vector3.up,toward))*spine.rotation;
        Vector3 carry=upper.position+(transform.forward*.55f+right*.29f-Vector3.up*.39f)*arm;
        Vector3 goal=Vector3.Lerp(carry,pickup,bend);
        if(pose==Pose.Reach)goal=Vector3.Lerp(hand.position,pickup,bend);
        var extended=upper.position+(aim*.87f+Vector3.up*.36f+right*.08f)*arm;
        if(pose==Pose.Throw)
        {
            var cocked=upper.position+(right*.46f+Vector3.up*.53f-aim*.55f)*arm;
            goal=elapsed<.32f?Vector3.Lerp(carry,cocked,Ease(elapsed/.32f)):
                Vector3.Lerp(cocked,extended,Ease((elapsed-.32f)/.24f));
        }
        if(pose==Pose.Finish)
        {
            goal=Vector3.Lerp(extended-Vector3.up*arm*.42f*Ease(elapsed/.19f),hand.position,Ease(elapsed/.42f));
            PointArm(goal);
            if(elapsed>=.42f)Change(Pose.Free);
            return;
        }
        PointArm(goal);
        if(pose!=Pose.Reach)
        {
            var rotation=Quaternion.LookRotation(transform.right,Vector3.up);
            var grip=hand.position+Vector3.up*.55f;
            float lift=pose==Pose.Lift?Ease(elapsed/.55f):1;
            held.Follow(Vector3.Lerp(pickup,grip,lift),Quaternion.Slerp(initial,rotation,lift));
        }
        if(pose==Pose.Reach && elapsed>=.4f)Change(Pose.Lift);
        else if(pose==Pose.Lift && elapsed>=.55f){Change(queued?Pose.Throw:Pose.Carry);queued=false;}
        else if(pose==Pose.Throw && elapsed>=.56f)
        {
            held.Release((aim+Vector3.up*.89f).normalized*46,true);
            held=null;
            Change(Pose.Finish);
        }
    }

    static float Ease(float t)=>Mathf.SmoothStep(0,1,t);

    void PointArm(Vector3 target)
    {
        Vector3 axis=target-upper.position;
        float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,hand.position);
        if(axis.sqrMagnitude<.001f || a*b<.001f)return;
        float d=Mathf.Clamp(axis.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        axis.Normalize();
        float x=(a*a-b*b+d*d)/(2*d);
        var pole=Vector3.ProjectOnPlane(transform.right-Vector3.up*.7f-transform.forward*.3f,axis).normalized;
        var elbow=axis*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
    }
}
