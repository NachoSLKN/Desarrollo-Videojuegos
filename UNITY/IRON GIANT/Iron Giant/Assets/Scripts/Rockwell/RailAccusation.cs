using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class TownResponse
{
    // 0/1 pickups, 2 queued, 3 completed. Currency rewards are not pickups.
    const string RailProgress="railScrews";
    int railStage;
    RailwayRepair rail;
    RockwellDayNight cycle;
    float readyAt, shotTime;
    Transform witness,upper,lower,face;
    Quaternion armRest,elbowRest,faceRest;
    RailPose mechanic;
    bool pointing;
    GUIStyle subtitle;

    void Start()
    {
        if(GameSlots.HasStorySlot && StoryArchive.Replay==null)
            railStage=PlayerPrefs.GetInt(GameSlots.Wallet+RailProgress);
        if(StoryArchive.Replay=="accusation")railStage=2;
        rail=FindFirstObjectByType<RailwayRepair>();
        cycle=FindFirstObjectByType<RockwellDayNight>();
    }

    void RecordStage(int value)
    {
        railStage=value;
        if(!GameSlots.HasStorySlot || StoryArchive.Replay!=null)return;
        PlayerPrefs.SetInt(GameSlots.Wallet+RailProgress,value);
        PlayerPrefs.Save();
    }

    public void ScrewCollected()
    {
        if(railStage>=2 || StoryArchive.Replay!=null)return;
        RecordStage(railStage+1);
        readyAt=Time.time+.8f;
    }

    bool StartRailStory()
    {
        if(railStage!=2 || (StoryArchive.Replay!=null && StoryArchive.Replay!="accusation"))return false;
        if(deployed || Time.time<readyAt || !rail || !rail.CanStageRepair || rig.IsCinematic || recovery.BlocksWorldReset ||
            !rig.Giant || !rig.Giant.activeInHierarchy || RooftopLift.Waiting || AnnieDiner.Busy ||
            SceneTransition.IsLoading || (cycle && cycle.IsTransitioning) ||
            rig.Hogarth.GetComponent<HogarthMovement>().IsAttached ||
            rig.Giant.GetComponent<IronGiantMovement>().Airborne ||
            (rig.Giant.TryGetComponent<GiantVehicleThrow>(out var grab) && grab.Busy))return true;
        var cam=Camera.main;
        if(cam && rig.BeginCinematic())StartCoroutine(Accusation(cam));
        return true;
    }

    Vector3 Ground(Vector3 p)
    {
        if(Physics.Raycast(p+Vector3.up*25,Vector3.down,out var hit,65,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            return hit.point;
        return Road(p.x-origin.x,p.z-origin.z);
    }

    IEnumerator Accusation(Camera cam)
    {
        Arriving=true;
        var cameraPosition=cam.transform.position;
        var cameraRotation=cam.transform.rotation;
        var fov=cam.fieldOfView;
        var ui=GetComponentInParent<ChapterPresentation>();
        bool overlay=ui && ui.Overlay.enabled;
        if(ui)ui.Overlay.enabled=false;
        var giant=rig.Giant.transform;
        var body=giant.GetComponent<CharacterController>();
        var position=giant.position;
        var rotation=giant.rotation;
        float sole=giant.TransformPoint(body.center).y-position.y-body.height*.5f*Mathf.Abs(giant.lossyScale.y);
        body.enabled=false;
        var center=rail.transform.position;
        var along=Vector3.ProjectOnPlane(rail.transform.forward,Vector3.up).normalized;
        var front=rail.transform.right;
        var bystander=new GameObject("Rockwell witness");
        try
        {
            var foot=Ground(center-front*4.9f);
            giant.SetPositionAndRotation(foot-Vector3.up*sole,Quaternion.LookRotation(front));
            mechanic=RailPose.Begin(giant,rail);
            bystander.transform.position=Ground(center-front*12-along*4);
            bystander.transform.rotation=Quaternion.LookRotation((front+along*.48f).normalized);
            var source=Resources.Load<GameObject>("RockwellCast/Mechanic");
            if(source){
                witness=Instantiate(source,bystander.transform,false).transform;
                PaintedEyes.Bind(witness,"Mechanic");
                var stance=bystander.AddComponent<StreetMotor>();
                stance.enabled=false;
                stance.FitCast(witness);
                var bones=witness.GetComponentsInChildren<Transform>();
                upper=System.Array.Find(bones,b=>b.name=="RightArm");
                lower=System.Array.Find(bones,b=>b.name=="RightForeArm");
                face=System.Array.Find(bones,b=>b.name=="Head");
                armRest=upper.localRotation;
                elbowRest=lower.localRotation;
                faceRest=face.localRotation;
            }
            var speaker=bystander.transform.position;
            var subject=foot+Vector3.up*11;
            bool captured=false;
            for(shotTime=0;shotTime<7.2f;shotTime+=Time.deltaTime)
            {
                rail.StageRepair(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,6.85f,shotTime)));
                if(!captured && shotTime>3.7f){captured=true;StoryArchive.Photograph(cam,"accusation");}
                pointing=shotTime>=2.1f && shotTime<6.65f;
                Vector3 eye,focus;
                if(shotTime<2.1f)
                {
                    eye=center-front*17+along*(17-shotTime*1.3f)+Vector3.up*2;
                    focus=Vector3.Lerp(center,subject,.63f);
                    cam.fieldOfView=53;
                }
                else if(shotTime<5.85f)
                {
                    eye=speaker-front*3.4f+along*(3.25f-.09f*(shotTime-2.1f))+Vector3.up*.89f;
                    focus=Vector3.Lerp(speaker+Vector3.up*1.52f,subject,.23f);
                    cam.fieldOfView=68;
                }
                else
                {
                    eye=center-front*6-along*10+Vector3.up*3;
                    focus=center+Vector3.up*1.3f;
                    cam.fieldOfView=48;
                }
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                if(shotTime>.5f && Keyboard.current?.spaceKey.wasPressedThisFrame==true)break;
                yield return null;
            }
        }
        finally
        {
            pointing=false;
            if(mechanic)mechanic.End();
            mechanic=null;
            witness=null;
            Destroy(bystander);
            if(rail)rail.FinishRepair();
            if(giant)giant.SetPositionAndRotation(position,rotation);
            if(body)body.enabled=true;
            if(cam)
            {
                cam.fieldOfView=fov;
                cam.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
            }
            if(ui)ui.Overlay.enabled=overlay;
        }
        // Keep the same cinematic lock through the cut to the existing convoy.
        yield return Arrival(cam);
        RecordStage(3);
        if(StoryArchive.Replay=="accusation")StoryArchive.ExitReplay();
    }

    void LateUpdate()
    {
        if(!mechanic || !mechanic.Spine || !rail)return;
        var spine=mechanic.Spine;
        if(!witness || !upper || !lower || !face || shotTime<1.8f)return;
        upper.localRotation=armRest;
        lower.localRotation=elbowRest;
        face.localRotation=faceRest;
        float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,2.46f,shotTime));
        var target=spine.position+Vector3.up;
        var line=(target-upper.position).normalized;
        var aim=Quaternion.FromToRotation(lower.position-upper.position,line);
        upper.rotation=Quaternion.Slerp(Quaternion.identity,aim,reach)*upper.rotation;
        var gaze=Quaternion.FromToRotation(witness.forward,(target-face.position).normalized);
        face.rotation=Quaternion.RotateTowards(Quaternion.identity,gaze,40*reach)*face.rotation;
    }

    void OnGUI()
    {
        if(!pointing)return;
        subtitle??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=ComicType.Shared.letters};
        subtitle.fontSize=Mathf.RoundToInt(Mathf.Min(Screen.width*.032f,Screen.height*.048f));
        subtitle.normal.textColor=new Color(1,.9f,.65f);
        var rect=new Rect(Screen.width*.09f,Screen.height*.79f,Screen.width*.82f,Screen.height*.113f);
        var saved=GUI.color;
        GUI.color=new Color(.07f,.05f,.09f,.95f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(rect,"HE'S THE ONE WHO BROKE THE TRACKS!",subtitle);
        GUI.color=saved;
    }
}