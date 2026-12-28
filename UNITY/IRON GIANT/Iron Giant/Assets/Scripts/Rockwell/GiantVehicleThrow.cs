using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(460)]
public sealed class GiantVehicleThrow : MonoBehaviour
{
    enum Pose { Free, Reach, Lift, Carry, Eat, Throw, Finish }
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

    Transform head;
    SkinnedMeshRenderer face;
    int jawIndex=-1;
    float twist;
    Vector3 facing,right;
    readonly System.Collections.Generic.List<Transform> maples=new();

    internal void OpenMouth(float amount)
    {
        if (!face)
        {
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(skin.name!="Cylinder_008" && skin.name!="Head")continue;
                var mesh=Resources.Load<Mesh>(skin.name=="Head"?"ArmorBite":"GiantBite");
                if(!mesh || !skin.sharedMesh || mesh.vertexCount!=skin.sharedMesh.vertexCount)continue;
                jawIndex=mesh.GetBlendShapeIndex("MechanicalBite");
                if(jawIndex<0)continue;
                face=skin;
                face.sharedMesh=mesh;
                break;
            }
        }
        if(face)face.SetBlendShapeWeight(jawIndex,amount*100);
    }
    AudioClip crunch;
    bool bitten;
    Vector3 mouth;

    void StartBite()
    {
        if(pose!=Pose.Carry || !held)return;
        bitten=false;
        Change(Pose.Eat);
    }

    void Chew(Vector3 carry)
    {
        float reach=Ease(elapsed/.46f);
        float back=Ease((elapsed-.64f)/.38f);
        float bite=reach*(1-back);
        float open=Ease((elapsed-.04f)/.24f)*(1-Ease((elapsed-.43f)/.12f));
        head.rotation=Quaternion.AngleAxis(12*bite,right)*head.rotation;
        OpenMouth(open);
        mouth=head.position+facing*1.35f-Vector3.up*.42f;
        Vector3 grip=mouth+facing*1.05f+right*.46f;
        PointArm(Vector3.Lerp(carry,grip-Vector3.up*.5f,bite));
        if(!bitten && elapsed>=.51f)
        {
            bitten=true;
            RockwellComicEffects.Scrap(mouth);
            if(!crunch)
            {
                const int hz=22050;
                var samples=new float[hz/3];
                var noise=new System.Random(227);
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/(float)hz;
                    float strike=t<.079f?t:t-.079f;
                    samples[i]=Mathf.Exp(-strike*23f)*(.33f*((float)noise.NextDouble()*2-1)+.14f*Mathf.Sin(774*t)+.18f*Mathf.Sin(2351*t));
                }
                crunch=AudioClip.Create("Metal crunch",samples.Length,1,hz,false);
                crunch.SetData(samples,0);
            }
            AudioSource.PlayClipAtPoint(crunch,mouth,.95f);
            if(held.Bite())held=null;
        }
        if(held)
        {
            var rot=Quaternion.Slerp(Quaternion.LookRotation(right),Quaternion.LookRotation(-facing,Vector3.up),bite);
            held.Follow(Vector3.Lerp(hand.position+Vector3.up*.55f,grip,bite),rot);
        }
        if(elapsed>=1.02f)Change(held?Pose.Carry:Pose.Free);
    }

    void OnGUI()
    {
        if(!held || (pose!=Pose.Carry && pose!=Pose.Eat) || Time.timeScale<=0)return;
        GUI.Box(new Rect(Screen.width*.5f-146,Screen.height*.79f,292,30),
            $"G   THROW        B   EAT     {held.BitesLeft} bites left");
    }

    void OnDestroy(){if(crunch)Destroy(crunch);}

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
        head=animator.GetBoneTransform(HumanBodyBones.Head);
        foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t.name.StartsWith("Charcoal pine ") && t.Find("Trunk"))maples.Add(t);
        enabled=spine && upper && lower && hand;
    }

    void Change(Pose next)
    {
        if(pose==Pose.Eat && face)OpenMouth(0);
        pose=next;
        elapsed=0;
        if(driver)driver.FeetPlanted=Busy;
        if(!Busy)twist=0;
    }

    public static bool InReach(Transform actor,Vector3 shoulder,Vector3 center,Transform target,ref float range)
    {
        Vector3 delta=center-actor.position;
        if(delta.sqrMagnitude>=range*range || Vector3.Dot(actor.forward,delta.normalized)<-.32f)return false;
        if(Physics.Linecast(shoulder,center,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && !(target && hit.transform.IsChildOf(target)) && !hit.transform.IsChildOf(actor))return false;
        range=delta.magnitude;
        return true;
    }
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
        if(Keyboard.current?.bKey.wasPressedThisFrame==true && head){StartBite();return;}
        if(Keyboard.current?.gKey.wasPressedThisFrame!=true)return;
        if(pose==Pose.Carry){Change(Pose.Throw);return;}
        if(pose==Pose.Reach || pose==Pose.Lift){queued=true;return;}
        if(Busy)return;
        if(!driver.CanGrab)return;
        float best=12f;
        foreach(var car in FindObjectsByType<ThrowableVehicle>(FindObjectsSortMode.None))
            if(car.Available && InReach(transform,upper.position,car.Center,car.transform,ref best))held=car;
        // Keep the existing vehicle priority at junctions.
        if(!held)
        {
            RockwellForest stand=null;
            int index=-1;
            foreach(var grove in FindObjectsByType<RockwellForest>(FindObjectsSortMode.None))
                grove.ClosestTree(transform,upper.position,ref best,ref stand,ref index);
            Transform maple=null;
            Bounds crown=default;
            foreach(var tree in maples)
            {
                if(!tree || !tree.gameObject.activeInHierarchy || tree.GetComponentInParent<ThrowableVehicle>())continue;
                var bounds=tree.Find("Trunk").GetComponent<Renderer>().bounds;
                foreach(var r in tree.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
                if(!InReach(transform,upper.position,bounds.center,tree,ref best))continue;
                maple=tree;
                crown=bounds;
            }
            if(maple)held=ThrowableVehicle.LiftTree(maple,crown);
            else if(stand)held=stand.Uproot(index);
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
        if(pose!=Pose.Finish && !(pose==Pose.Eat && bitten) && (!held || !held.gameObject.activeInHierarchy)){Cancel();return;}
        elapsed+=Time.deltaTime;
        var cam=Camera.main;
        var forward=cam?cam.transform.forward:transform.forward;
        aim=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
        if(aim.sqrMagnitude<.01f)aim=transform.forward;
        float target=Mathf.Clamp(Vector3.SignedAngle(transform.forward,aim,Vector3.up),-85,85);
        if(pose==Pose.Reach || pose==Pose.Finish)target=0;
        twist=Mathf.MoveTowards(twist,target,Time.deltaTime*235);
        var turn=Quaternion.AngleAxis(twist,Vector3.up);
        spine.rotation=turn*spine.rotation;
        facing=turn*transform.forward;
        right=turn*transform.right;
        aim=facing;
        float arm=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
        float bend=pose==Pose.Reach?Ease(elapsed/.4f):pose==Pose.Lift?1-Ease(elapsed/.55f):0;
        var toward=Vector3.ProjectOnPlane(pickup-transform.position,Vector3.up).normalized;
        spine.rotation=Quaternion.AngleAxis(68*bend,Vector3.Cross(Vector3.up,toward))*spine.rotation;
        Vector3 carry=upper.position+(facing*.55f+right*.29f-Vector3.up*.39f)*arm;
        if(pose==Pose.Eat){Chew(carry);return;}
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
            var rotation=Quaternion.LookRotation(right,Vector3.up);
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

    void PointArm(Vector3 target) => PointArm(transform,upper,lower,hand,target);

    public static void PointArm(Transform transform, Transform upper, Transform lower, Transform hand, Vector3 target)
    {
        SolveLimb(upper,lower,hand,target,transform.right-Vector3.up*.7f-transform.forward*.3f);
    }

    public static void SolveLimb(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 poleDirection)
    {
        Vector3 axis=target-upper.position;
        float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,hand.position);
        if(axis.sqrMagnitude<.001f || a*b<.001f)return;
        float d=Mathf.Clamp(axis.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        axis.Normalize();
        float x=(a*a-b*b+d*d)/(2*d);
        var pole=Vector3.ProjectOnPlane(poleDirection,axis).normalized;
        var elbow=axis*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
    }
}
