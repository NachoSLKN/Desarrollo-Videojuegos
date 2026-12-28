using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public sealed class TownInteraction : MonoBehaviour
{
    static TownInteraction current;
    RockwellPlayerRig rig;
    HogarthMovement boy;
    RockwellDayNight cycle;
    TownSpeaker near,talking,occupied;
    Texture2D burst,portrait;
    float began;
    int page;
    GUIStyle text;
    InputAction exit;
    Vector3 outside;
    Quaternion facing;
    bool inside;
    public static bool SpeakingTo(Transform t)=>current && current.talking && current.talking.transform==t;
    void OnEnable(){current=this;rig=GetComponent<RockwellPlayerRig>();cycle=FindFirstObjectByType<RockwellDayNight>();burst=Resources.Load<Texture2D>("HUD/Comics/Elementos/04_Grito");}
    void OnDisable(){StopAllCoroutines();Leave();Close();if(current==this)current=null;}
    bool Ready=>rig && rig.IsHogarth && !rig.IsCinematic && boy && boy.isActiveAndEnabled && boy.HasControl && !boy.IsAttached && !boy.IsOnLedge && !SceneTransition.IsLoading && !LoadoutWheel.Active && !AnnieDiner.DoorReady && (!cycle || !cycle.IsTransitioning) && Time.timeScale>0;
    bool Reach(TownSpeaker s,float range){
        if(!s || !s.isActiveAndEnabled || !s.Available)return false;
        Vector3 p=boy.transform.position+Vector3.up*1.05f;
        if((s.Point-p).sqrMagnitude>range*range || (s.booth && p.x<s.Point.x))return false;
        if(Physics.Linecast(p,s.Point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(s.transform) && !hit.transform.IsChildOf(boy.transform) && hit.collider!=s.booth)return false;
        return true;
    }
    void LateUpdate(){
        if(occupied || exit!=null)return;
        if(!boy && rig && rig.Hogarth)boy=rig.Hogarth.GetComponent<HogarthMovement>();
        if(!Ready){near=null;Close();return;}
        if(talking){
            if(!Reach(talking,3.35f)||Keyboard.current?.backspaceKey.wasPressedThisFrame==true)Close();
            return;
        }
        TownSpeaker best=null;
        float range=2.65f;
        foreach(var s in TownSpeaker.All){
            if(!Reach(s,range))continue;
            best=s;range=Vector3.Distance(s.Point,boy.transform.position+Vector3.up*1.05f);
        }
        if(best!=near){near=best;began=Time.time;}
    }
    public static bool Use(HogarthMovement player,InputAction action){
        var c=current;
        if(!c || player!=c.boy || !c.Ready)return false;
        if(c.talking){if(++c.page>1)c.Close();else c.portrait=Resources.Load<Texture2D>("HUD/Portraits/Hogarth");return true;}
        if(!c.Reach(c.near,2.7f))return false;
        if(c.near.booth){
            if(!player.GetComponent<CharacterController>().isGrounded)return true;
            if(c.rig.BeginCinematic())c.StartCoroutine(c.Visit(c.near,action));
            return true;
        }
        c.talking=c.near;c.near=null;c.page=0;c.began=Time.time;
        c.portrait=Resources.Load<Texture2D>("HUD/Portraits/"+c.talking.id);
        if(c.talking.TryGetComponent<StreetMotor>(out var motor))motor.Face(player.transform.position);
        return true;
    }
    void Close(){if(talking)talking.next=Time.time+4;talking=null;portrait=null;}
    IEnumerator Visit(TownSpeaker booth,InputAction action){
        occupied=booth;near=null;outside=boy.transform.position;facing=boy.transform.rotation;
        exit=action.Clone();exit.Enable();
        var body=boy.GetComponent<CharacterController>();
        var center=booth.booth.bounds.center;
        center.y=booth.booth.bounds.min.y+.025f-(body.center.y-body.height*.5f)*boy.transform.lossyScale.y;
        body.enabled=false;
        var start=booth.door.localRotation;
        var open=Quaternion.AngleAxis(-102,Vector3.up)*start;
        try{
            for(int leg=0;leg<2;leg++){
                if(!booth || !booth.door)yield break;
                for(float t=0;t<1;t+=Time.deltaTime/1.35f){
                    if(!booth || !booth.door)yield break;
                    float a=Mathf.SmoothStep(0,1,t/.26f)-Mathf.SmoothStep(0,1,(t-.73f)/.27f);
                    booth.door.localRotation=Quaternion.Slerp(start,open,a);
                    float u=Mathf.SmoothStep(0,1,(t-.21f)/.55f);
                    float k=leg==0?u:1-u;
                    Vector3 entry=center+Vector3.right*.86f;
                    var pos=k<.5f?Vector3.Lerp(outside,entry,k*2):Vector3.Lerp(entry,center,k*2-1);
                    boy.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(leg==0?Vector3.left:Vector3.right));
                    yield return null;
                }
                booth.door.localRotation=start;
                if(leg==0){
                    inside=true;
                    boy.transform.SetPositionAndRotation(center,Quaternion.LookRotation(Vector3.right));
                    while(booth && !(Time.timeScale>0 && (exit.WasPressedThisFrame() || Keyboard.current?.eKey.wasPressedThisFrame==true)))yield return null;
                    inside=false;
                }
            }
        }finally{if(booth && booth.door)booth.door.localRotation=start;Leave();}
    }
    void Leave(){
        if(exit==null)return;
        exit.Dispose();exit=null;inside=false;occupied=null;
        if(boy)boy.PlaceAtDoor(outside,facing);
        if(rig && rig.IsCinematic)rig.EndCinematic();
    }
    void OnGUI(){
        if(Time.timeScale<=0 || (!inside&&!near&&!talking))return;
        var saved=GUI.color;var matrix=GUI.matrix;var depth=GUI.depth;
        GUI.depth=-110;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        text??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=true};
        void Fill(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        void Label(Rect r,string value,int size,TextAnchor anchor){
            text.fontSize=size;text.alignment=anchor;text.normal.textColor=Color.black;GUI.Label(r,value,text);
        }
        var yellow=new Color(1,.8f,.14f);
        if(talking){
            float x=w*.5f-400,y=h-182+20*(1-Mathf.Clamp01((Time.time-began)*8));
            Fill(new Rect(x+7,y+8,800,148),Color.black);Fill(new Rect(x,y,800,148),Color.black);
            Fill(new Rect(x+4,y+4,792,140),Color.white);Fill(new Rect(x+4,y+4,140,140),yellow);
            if(portrait)GUI.DrawTexture(new Rect(x+5,y+5,138,138),portrait,ScaleMode.ScaleToFit);
            Label(new Rect(x+162,y+8,400,32),page==0?talking.id.ToUpperInvariant():"HOGARTH",21,TextAnchor.MiddleLeft);
            Label(new Rect(x+162,y+39,604,71),page==0?talking.Line:Reply(talking.id),23,TextAnchor.MiddleLeft);
            Label(new Rect(x+420,y+108,350,28),page==0?"[ E ]  REPLY":"[ E ]  CLOSE",16,TextAnchor.MiddleRight);
        }else{
            float x=w*.5f,y=h-112;
            if(near && Camera.main){
                var p=Camera.main.WorldToScreenPoint(near.Point+Vector3.up*1.12f);
                if(p.z>0 && p.x>0 && p.x<Screen.width && p.y>0 && p.y<Screen.height){
                    x=Mathf.Clamp(p.x/scale,90,w-90);y=Mathf.Clamp(h-p.y/scale,80,h-110);
                }
            }
            float pulse=1+.22f*Mathf.Exp(-7*(Time.time-began))*Mathf.Sin((Time.time-began)*25);
            GUIUtility.ScaleAroundPivot(Vector2.one*pulse,new Vector2(x,y));
            if(burst)GUI.DrawTexture(new Rect(x-61,y-46,122,92),burst);
            Fill(new Rect(x-23,y-23,46,46),Color.black);Fill(new Rect(x-20,y-20,40,40),yellow);
            Label(new Rect(x-20,y-20,40,40),"E",28,TextAnchor.MiddleCenter);
            Fill(new Rect(x-58,y+34,116,29),yellow);
            Label(new Rect(x-58,y+34,116,29),inside?"EXIT":near.booth?"ENTER":"TALK",17,TextAnchor.MiddleCenter);
        }
        GUI.matrix=matrix;GUI.color=saved;GUI.depth=depth;
    }
    static string Reply(string id)=>id switch{
        "Annie"=>"Thanks, Mom. Can I take a piece for a friend?",
        "Teacher"=>"How big is the door, exactly?",
        "Mechanic" or "Clerk"=>"Maybe I should check the scrapyard.",
        "Veteran" or "Reporter" or "Glasses" or "Detective"=>"Did anybody else see it?",
        "Schoolboy"=>"Okay. On your marks...",
        "Blonde"=>"I've got some tape in my bag!",
        "Waitress"=>"I can carry the shakes too!",
        "Teen"=>"Try tapping the side. Gently.",
        "Suspenders" or "Raincoat" or "RedHat"=>"I'll be careful down by the water.",
        "Burgundy"=>"Yeah! Sometimes my windows rattle.",
        "Lumberjack"=>"How tall do you think it was?",
        _=>"I'll have to tell Dean about that."
    };
}