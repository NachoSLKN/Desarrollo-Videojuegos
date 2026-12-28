using UnityEngine;

public sealed partial class SeaPrologue
{
    Transform skipper, skipperHead, helm;
    readonly Transform[] upper = new Transform[2], lower = new Transform[2];
    Quaternion headRest;
    Vector3 cameraStart, launch, landing;
    Quaternion startLook;
    bool thrown;
    const float RecognitionDuration = 8.6f;

    void SeatCaptain()
    {
        var source=Resources.Load<GameObject>("RockwellCast/Suspenders");
        if(!source)return;
        skipper=Instantiate(source,hull,false).transform;
        PaintedEyes.Bind(skipper,"Suspenders");
        skipper.name="Captain / Worker 01";
        skipper.localPosition=new Vector3(0,.31f,-1.69f);
        var bones=skipper.GetComponentsInChildren<Transform>();
        Transform Bone(string n)=>System.Array.Find(bones,b=>b.name==n);
        skipperHead=Bone("Head");
        headRest=skipperHead.localRotation;
        for(int i=0;i<2;i++){
            string side=i==0?"Left":"Right";
            upper[i]=Bone(side+"Arm");
            lower[i]=Bone(side+"ForeArm");
        }
        var wood=Paint(lit,new Color(.42f,.19f,.065f));
        var brass=Paint(lit,new Color(.9f,.62f,.22f));
        Shape("Helm post",PrimitiveType.Cylinder,new Vector3(0,.82f,-1.24f),new Vector3(.11f,.56f,.11f),wood,hull);
        helm=new GameObject("Wheel").transform;
        helm.SetParent(hull,false);
        helm.localPosition=new Vector3(0,1.42f,-1.31f);
        for(int j=0;j<16;j++){
            Quaternion q=Quaternion.Euler(0,0,j*22.5f);
            Shape("Teak rim",PrimitiveType.Cube,q*Vector3.up*.29f,new Vector3(.12f,.043f,.042f),wood,helm).localRotation=q;
            if(j<4) Shape("Brass spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(.026f,.68f,.03f),brass,helm).localRotation=q*q;
        }
        var fill=new GameObject("Wheelhouse lamp").AddComponent<Light>();
        fill.transform.SetParent(hull,false);
        fill.transform.localPosition=new Vector3(.65f,2.38f,-1.05f);
        fill.type=LightType.Point; fill.range=3.4f; fill.intensity=2.1f; fill.color=new Color(1,.74f,.43f);
    }

    void Pilot(float turn)
    {
        if(!skipper)return;
        helm.localRotation=Quaternion.Slerp(helm.localRotation,Quaternion.Euler(0,0,-turn*52+4*Mathf.Sin(Time.time*1.6f)),Time.deltaTime*6);
        skipper.localRotation=Quaternion.Euler(3+2*Mathf.Sin(Time.time*2),0,-turn*5);
        skipperHead.localRotation=Quaternion.Euler(0,turn*18,0)*headRest;
        for(int i=0;i<2;i++){
            Vector3 grip=helm.TransformPoint((i==0?-.28f:.28f),.08f,0);
            Vector3 elbow=Vector3.Lerp(upper[i].position,grip,.45f)-hull.up*.18f;
            AimArm(i,elbow,grip);
        }
    }

    void AimArm(int i,Vector3 elbow,Vector3 hand)
    {
        var a=upper[i];var b=lower[i];
        a.rotation=Quaternion.FromToRotation(b.position-a.position,elbow-a.position)*a.rotation;
        b.rotation=Quaternion.FromToRotation(b.up,hand-b.position)*b.rotation;
    }

    void CaptainShot(Vector3 side)
    {
        float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,age));
        if(!skipper)return;
        if(!thrown){
            thrown=true;cameraStart=cam.transform.position;startLook=cam.transform.rotation;
            launch=skipper.position;
            landing=boat.position+side*3.35f+approach*.55f;
            if(Vector3.Dot(launch-boat.position,side)<0)landing-=side*6.7f;
            skipper.SetParent(transform,true);
        }
        Vector3 outward=(landing-boat.position).normalized;
        float leap=Ease(.14f,1.45f);
        var surface=landing+Vector3.up*storm.Wave(landing);
        skipper.position=Vector3.Lerp(launch,surface-Vector3.up*1.19f,leap)+Vector3.up*(4.8f*leap*(1-leap));
        Vector3 gaze=eyes.Center;
        var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(site-skipper.position,Vector3.up));
        skipper.rotation=Quaternion.Slerp(boat.rotation,facing,leap)*Quaternion.Euler(-14*leap,0,18*Mathf.Sin(leap*Mathf.PI));
        skipperHead.localRotation=Quaternion.AngleAxis(-35*leap,skipperHead.parent.InverseTransformDirection(skipper.right))*headRest;
        for(int i=0;i<2;i++){
            var arm=skipper.right*(i==0?-1:1);
            AimArm(i,upper[i].position+arm*.34f+Vector3.up*(.15f-.3f*leap),upper[i].position+arm*.59f+skipper.forward*.38f+Vector3.up*(.1f*Mathf.Sin(age*5)));
        }
        if(age>1.18f && age<2.1f){
            flare.gameObject.SetActive(true);flare.position=surface;flare.localScale=Vector3.one*.23f;
            Splash((age-1.18f)/.92f);
        }
        if(age>=1.45f)eyes.Illuminate(skipperHead,Vector3.zero);
        Vector3 face=skipperHead.position;
        var forward=Vector3.ProjectOnPlane(gaze-face,Vector3.up).normalized;
        var right=Vector3.Cross(Vector3.up,forward);
        if(Vector3.Dot(right,outward)<0)right=-right;
        Vector3 wide=boat.position+outward*7-approach*5+Vector3.up*3;
        Vector3 low=surface-forward*2.35f+right*1.1f+Vector3.up*.42f;
        Vector3 high=gaze+right*2.25f-forward*1.45f+Vector3.up*1.55f;
        float down=Ease(4.4f,6.65f);
        Vector3 pos=Vector3.Lerp(wide,low,Ease(.85f,2.65f));
        pos=Vector3.Lerp(pos,high,down)+right*(Mathf.Sin(down*Mathf.PI)*4);
        Vector3 aim=Vector3.Lerp(face+Vector3.up*.48f,Vector3.Lerp(face,gaze,.25f),Ease(1,2.5f));
        aim=Vector3.Lerp(aim,Vector3.Lerp(face,gaze,.34f),down);
        pos=Vector3.Lerp(cameraStart,pos,Ease(0,.85f));
        pos.y=Mathf.Max(pos.y,site.y+storm.Wave(pos)+.27f);
        cam.transform.SetPositionAndRotation(pos,Quaternion.Slerp(startLook,Quaternion.LookRotation(aim-pos),Ease(0,.85f)));
        cam.fieldOfView=Mathf.Lerp(49,66,Ease(0,1.6f));
    }

    void Portrait()
    {
        var sheet=Resources.Load<Texture2D>("HarborCaptainSheet");
        if(!sheet)return;
        var portrait=new GameObject("Captain portrait",typeof(RectTransform),typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
        var rect=portrait.rectTransform;
        rect.SetParent(prompts.transform,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
        rect.anchoredPosition=new Vector2(22,-22);rect.sizeDelta=new Vector2(106,122);
        portrait.texture=sheet;
        portrait.uvRect=new Rect(178f/2673,405f/643,130f/2673,150f/643);
        portrait.raycastTarget=false;
        var outline=portrait.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor=Color.black;outline.effectDistance=new Vector2(3,-3);
    }
}
