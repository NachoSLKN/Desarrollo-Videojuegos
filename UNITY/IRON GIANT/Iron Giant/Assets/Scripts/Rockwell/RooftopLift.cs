using UnityEngine;

// A placed screw supplies a destination, never a hard-coded building or camera path.
[DefaultExecutionOrder(950)]
public sealed class RooftopLift : MonoBehaviour
{
    static RooftopLift active;
    public static bool Playing => active;
    RockwellPlayerRig rig;
    HogarthMovement boy;
    Transform giant, spine, shoulder, elbow, palm, lens;
    Vector3 start, landing, cameraStart, side, high;
    Quaternion initial, cameraRotation;
    float elapsed, feet, radius, height;
    Collider roof;

    static RooftopLift waiting;
    public static bool Waiting => waiting;
    bool descending;
    Animator childRig;
    Vector3 groundPoint;

    public static bool Request(IronGiantMovement driver,HogarthMovement child)
    {
        var anim=driver.GetComponent<Animator>();
        return anim && anim.isHuman && TryBegin(driver,child,anim.GetBoneTransform(HumanBodyBones.RightHand));
    }

    public bool Collect()
    {
        if(waiting!=this || !rig || !boy || !rig.IsHogarth || !rig.BeginCinematic())return false;
        waiting=null;
        active=this;
        descending=true;
        elapsed=6.35f;
        landing=boy.transform.position;
        cameraStart=lens.position;
        cameraRotation=lens.rotation;
        foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
        boy.GetComponent<CharacterController>().enabled=false;
        return true;
    }

    void PointUp()
    {
        if(!childRig || !childRig.isHuman)return;
        float weight=Blend(-1.35f,-.89f)*(1-Blend(-.28f,.22f));
        Vector3 direction=(transform.position-boy.transform.position).normalized;
        Transform Bone(HumanBodyBones id)=>childRig.GetBoneTransform(id);
        void Aim(Transform a,Transform b)
        {
            if(a && b)a.rotation=Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(b.position-a.position,direction),weight)*a.rotation;
        }
        var wrist=Bone(HumanBodyBones.RightHand);
        var elbowBone=Bone(HumanBodyBones.RightLowerArm);
        Aim(Bone(HumanBodyBones.RightUpperArm),elbowBone);
        Aim(elbowBone,wrist);
        Aim(wrist,Bone(HumanBodyBones.RightIndexProximal));
        Aim(Bone(HumanBodyBones.RightIndexProximal),Bone(HumanBodyBones.RightIndexIntermediate));
        Aim(Bone(HumanBodyBones.RightIndexIntermediate),Bone(HumanBodyBones.RightIndexDistal));
        foreach(var joint in new[]{HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightRingProximal,HumanBodyBones.RightLittleProximal})
        {
            var finger=Bone(joint);
            if(finger)finger.localRotation*=Quaternion.Euler(0,0,-58*weight);
        }
    }

    public static bool TryBegin(IronGiantMovement driver,HogarthMovement child, Transform hand)
    {
        if (Playing || Waiting || !hand || (!driver.CanGrab && StoryArchive.Replay!="rooftop") || child.IsAttached || !Camera.main ||
            (driver.TryGetComponent<GiantVehicleThrow>(out var grab) && grab.Busy)) return false;
        var player = FindFirstObjectByType<RockwellPlayerRig>();
        var anim = driver.GetComponent<Animator>();
        if (!player || player.Giant != driver.gameObject || !anim || !anim.isHuman) return false;
        var candidates = FindObjectsByType<RooftopLift>(FindObjectsSortMode.None);
        System.Array.Sort(candidates,(a,b)=>a.Distance(hand).CompareTo(b.Distance(hand)));
        foreach (var target in candidates)
        {
            if (target.Distance(hand)>625 || !target.Plan(driver,child,anim,hand)) continue;
            if (!player.BeginCinematic()) return false;
            active=target;
            target.rig=player;
            target.lens=Camera.main.transform;
            target.cameraStart=target.lens.position;
            target.cameraRotation=target.lens.rotation;
            target.elapsed=-1.35f;
            target.childRig=child.GetComponent<Animator>();
            target.groundPoint=target.start+Vector3.up*target.feet;
            child.GetComponent<CharacterController>().enabled=false;
            return true;
        }
        return false;
    }

    float Distance(Transform hand) => (transform.position-hand.position).sqrMagnitude;

    bool Plan(IronGiantMovement driver,HogarthMovement child,Animator anim,Transform hand)
    {
        giant=driver.transform;
        boy=child;
        start=child.transform.position;
        initial=child.transform.rotation;
        palm=hand;
        spine=anim.GetBoneTransform(HumanBodyBones.Spine);
        shoulder=anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        elbow=anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        if (!spine || !shoulder || !elbow) return false;
        var cc=child.GetComponent<CharacterController>();
        radius=cc.radius*cc.transform.lossyScale.x;
        height=cc.height*cc.transform.lossyScale.y;
        feet=cc.transform.TransformVector(cc.center-Vector3.up*cc.height*.5f).y;
        var toward=Vector3.ProjectOnPlane(transform.position-giant.position,Vector3.up).normalized;
        if (Vector3.Dot(toward,giant.forward)<-.15f) return false;
        side=Vector3.Cross(Vector3.up,toward);
        float reach=Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,palm.position);
        foreach (float angle in new[]{0f,35,-35,70,-70,110,-110,180})
        {
            var p=transform.position-Quaternion.Euler(0,angle,0)*toward*Mathf.Max(1.6f,radius+1.1f);
            if (!Floor(p,out var hit) || hit.point.y<start.y+2 || Mathf.Abs(hit.point.y-transform.position.y)>1.65f ||
                Vector3.Distance(hit.point,shoulder.position)>reach+1f || !Safe(hit.point)) continue;
            roof=hit.collider;
            landing=hit.point+Vector3.up*(.05f-feet);
            high=new Vector3(start.x,landing.y+1.3f,start.z);
            if (Blocked(start,high) || Blocked(high,landing+Vector3.up*1.3f)) continue;
            return true;
        }
        return false;
    }

    bool Floor(Vector3 p,out RaycastHit hit) =>
        Physics.Raycast(p+Vector3.up*1.8f,Vector3.down,out hit,3.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
        && hit.normal.y>.94f && (!hit.rigidbody || hit.rigidbody.isKinematic);

    bool Safe(Vector3 p)
    {
        foreach(var axis in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
            if(!Floor(p+axis*(radius+.32f),out var edge) || Mathf.Abs(edge.point.y-p.y)>.16f)return false;
        return !Physics.CheckCapsule(p+Vector3.up*(radius+.09f),p+Vector3.up*(height-radius+.1f),
            radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    bool Blocked(Vector3 a,Vector3 b)
    {
        var offset=Vector3.up*(feet+.09f);
        foreach(var hit in Physics.CapsuleCastAll(a+offset+Vector3.up*radius,a+offset+Vector3.up*(height-radius),
                    radius,(b-a).normalized,(b-a).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(giant) && !hit.transform.IsChildOf(boy.transform))return true;
        return false;
    }

    float Blend(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,elapsed));

    void LateUpdate()
    {
        if(waiting==this && (!boy || !roof || !roof.enabled || boy.transform.position.y < landing.y-2 || Vector3.Distance(boy.transform.position,landing)>12))
            waiting=null;
        if(active!=this || Time.timeScale<=0)return;
        if(!roof || !roof.enabled || !palm || !lens || !boy || !rig || !rig.IsCinematic){Finish(false);return;}
        elapsed+=Time.deltaTime*(descending?-1:1);
        if(!descending && elapsed<.22f)PointUp();
        if(!descending && elapsed>2.7f && !photographed)
        {
            photographed=true;
            StoryArchive.Photograph(Camera.main,"rooftop");
        }
        float reach=Blend(0,1.15f), rise=Blend(1.15f,3.15f), across=Blend(3.15f,4.65f), down=Blend(4.65f,5.4f);
        float release=Blend(5.4f,6.35f);
        var path=Vector3.Lerp(start,high,rise)+(landing+Vector3.up*1.3f-high)*across-Vector3.up*(1.3f*down);
        var forward=Vector3.ProjectOnPlane(path-giant.position,Vector3.up).normalized;
        spine.rotation=Quaternion.AngleAxis((69*(1-rise)+22*across)*reach*(1-release),Vector3.Cross(Vector3.up,forward))*spine.rotation;
        var rest=palm.position;
        var contact=path+Vector3.up*(feet-.14f);
        GiantVehicleThrow.PointArm(giant,shoulder,elbow,palm,Vector3.Lerp(rest,contact,reach*(1-release)));
        var held=palm.position+Vector3.up*(.14f-feet);
        var point=Vector3.Lerp(path,held,Blend(1.15f,1.7f)*(1-Blend(4.2f,5.4f)));
        boy.transform.SetPositionAndRotation(point,Quaternion.Slerp(initial,Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position-landing,Vector3.up)),rise));
        var focus=point+Vector3.up*.83f;
        float shot=descending?1-Blend(5.4f,6.35f):Blend(-1.35f,-.47f);
        var offset=side*Mathf.Lerp(3.2f,5.7f,reach)+Vector3.up*2.35f-forward*2;
        if(Physics.SphereCast(focus,.22f,offset.normalized,out var wall,offset.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(.45f,wall.distance-.15f);
        lens.position=Vector3.Lerp(cameraStart,focus+offset,shot);
        lens.rotation=Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(focus-lens.position),shot);
        if(descending)
        {
            if(elapsed<=0)Finish(Floor(groundPoint,out var floor) && Safe(floor.point));
            return;
        }
        if(elapsed>=6.35f)Finish(Safe(landing+Vector3.up*(feet-.05f)) && Floor(landing,out var check) && check.collider==roof);
    }

    public System.Collections.IEnumerator Replay(RockwellPlayerRig player)
    {
        yield return null;
        if(!player || !player.Giant){StoryArchive.ExitReplay();yield break;}
        var body=player.Giant.GetComponent<CharacterController>();
        var child=player.Hogarth.GetComponent<HogarthMovement>();
        player.SetCharacter(true);
        var stage=transform.position+new Vector3(-3,0,-9.6f);
        if(!Physics.Raycast(stage,Vector3.down,out var hit,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        { StoryArchive.ExitReplay();yield break; }
        float bottom=body.bounds.min.y-body.transform.position.y;
        body.enabled=false;
        body.transform.SetPositionAndRotation(hit.point+Vector3.up*(.03f-bottom),Quaternion.identity);
        body.enabled=true;
        child.PlaceAtDoor(hit.point+new Vector3(2.85f,.88f,2.4f),Quaternion.identity);
        Physics.SyncTransforms();
        yield return new WaitForSeconds(.3f);
        if(!Request(body.GetComponent<IronGiantMovement>(),child)){StoryArchive.ExitReplay();yield break;}
        while(active==this)yield return null;
        if(waiting==this)
        {
            float timeout=Time.time+2;
            while(Time.time<timeout && Vector3.Distance(child.transform.position,transform.position)>.64f)
            {
                var delta=Vector3.ProjectOnPlane(transform.position-child.transform.position,Vector3.up);
                if(delta.magnitude<.38f)break;
                child.GetComponent<CharacterController>().Move(delta.normalized*Time.deltaTime*2.7f);
                yield return null;
            }
            child.PlayPickup();
            yield return new WaitForSeconds(.36f);
            Collect();
        }
        while(active==this)yield return null;
        StoryArchive.ExitReplay();
    }

    bool photographed;
    Texture2D arrow;
    bool ready;
    float nextProbe;

    void Update()
    {
        if(!rig || !boy || !rig.Giant || Playing || Waiting || !rig.IsHogarth || Time.time<nextProbe)return;
        nextProbe=Time.time+.15f;
        ready=false;
        if(!rig.Giant.TryGetComponent<CharacterController>(out var cc) || !cc.enabled ||
            cc.bounds.SqrDistance(boy.transform.position)>2.70f || boy.IsAttached ||
            Vector3.Distance(boy.transform.position,transform.position)>22)return;
        var driver=rig.Giant.GetComponent<IronGiantMovement>();
        var anim=driver.GetComponent<Animator>();
        if(!driver.CanGrab || !anim || !anim.isHuman)return;
        var hand=anim.GetBoneTransform(HumanBodyBones.RightHand);
        ready=hand && Plan(driver,boy,anim,hand);
    }

    void OnGUI()
    {
        if(!arrow || Playing || Waiting || !boy || !rig || !rig.IsHogarth || Time.timeScale<=0 ||
            rig.IsCinematic || AnnieDiner.Busy || ForestChapter.Active || SeaPrologue.Active)return;
        var cam=Camera.main;
        if(!cam || Vector3.Distance(boy.transform.position,transform.position)>48)return;
        var p=cam.WorldToScreenPoint(transform.position+Vector3.up*1.35f);
        float w=Mathf.Clamp(Screen.height*.105f,62,132);
        if(p.z>0 && p.x>=0 && p.x<=Screen.width)
        {
            float y=Mathf.Clamp(Screen.height-p.y-w*.3f,Screen.height*.11f,Screen.height*.78f);
            GUI.DrawTexture(new Rect(p.x-w*.5f,y-4*Mathf.Sin(Time.time*3),w,w*.66f),arrow,ScaleMode.ScaleToFit);
        }
        if(!ready)return;
        GUI.DrawTexture(new Rect(Screen.width*.5f-31,Screen.height*.72f-45,62,41),arrow,ScaleMode.ScaleToFit);
        GUI.Box(new Rect(Screen.width*.5f-135,Screen.height*.72f,270,31),"[E]  POINT TO THE ROOFTOP");
    }

    void Start()
    {
        arrow=Resources.Load<Texture2D>("RooftopArrow");
        rig=FindFirstObjectByType<RockwellPlayerRig>();
        if(rig && rig.Hogarth)boy=rig.Hogarth.GetComponent<HogarthMovement>();
    }

    void OnDisable()
    {
        if(waiting==this)waiting=null;
        if(active==this)Finish(false);
    }

    void Finish(bool success)
    {
        active=null;
        bool onRoof=descending?!success:success;
        if(boy)boy.PlaceAtDoor(onRoof?landing:start,onRoof?boy.transform.rotation:initial);
        if(success && !descending)
        {
            waiting=this;
            if(StoryArchive.Replay==null)StoryArchive.Complete("rooftop");
        }
        if(descending && StoryArchive.Replay==null)Destroy(gameObject);
        if(!rig || !rig.IsCinematic)return;
        rig.EndCinematic();
        if(success || descending)rig.SetCharacter(true);
    }
}
