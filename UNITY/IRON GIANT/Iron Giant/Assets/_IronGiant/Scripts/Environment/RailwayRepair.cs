using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RailwayRepair : MonoBehaviour, IEyeBeamDamageReceiver
{
    enum Phase { Intact, Approach, Align, Impact, Clear }
    Phase phase;
    RockwellPlayerRig player;
    RockwellReassembly recovery;
    Transform[] spans=new Transform[2];
    float centre, length, split, damage, cooldown;
    int score;
    bool armed=true;
    const int Steps=6;
    const float StartDistance=44;
    Camera view;
    Vector3 oldPosition;
    Quaternion oldRotation;
    bool locked;

    public void Build(Vector3 a,Vector3 b,float distance,Material ink)
    {
        player=FindFirstObjectByType<RockwellPlayerRig>();
        recovery=FindFirstObjectByType<RockwellReassembly>();
        centre=distance;
        length=Vector3.Distance(a,b);
        transform.localPosition=(a+b)*.5f;
        transform.localRotation=Quaternion.LookRotation(b-a);
        for(int i=0;i<2;i++)
        {
            float sign=i==0?-1:1;
            var pivot=spans[i]=new GameObject(i==0?"West hinge":"East hinge").transform;
            pivot.SetParent(transform,false);
            pivot.localPosition=Vector3.forward*sign*length*.5f;
            float mid=-sign*length*.25f;
            void Bar(string name,float x,float y,float z,float w,float h,float depth,Color color,bool solid=false)
            {
                var bar=GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name=name;
                bar.transform.SetParent(pivot,false);
                bar.transform.localPosition=new Vector3(x,y,z);
                bar.transform.localScale=new Vector3(w,h,depth);
                bar.GetComponent<Collider>().enabled=solid;
                var r=bar.GetComponent<Renderer>();
                r.sharedMaterial=ink;
                var props=new MaterialPropertyBlock();
                props.SetColor("_BaseColor",color);r.SetPropertyBlock(props);
            }
            Bar("Breakable span",0,-.39f,mid,2.4f,.55f,length*.5f,new Color(.29f,.26f,.23f),true);
            for(int j=0;j<9;j++)Bar("Sleeper",0,-.06f,mid*(j+.5f)/4.5f,2,.12f,.25f,new Color(.32f,.22f,.17f));
            foreach(int side in new[]{-1,1})
            {
                Bar("Rail",side*.66f,.035f,mid,.1f,.14f,length*.5f,new Color(.42f,.43f,.43f));
                Bar("Girder",side*1.1f,-.7f,mid,.16f,.7f,length*.5f,new Color(.29f,.26f,.23f));
            }
        }
    }

    public void TakeBeamDamage(float amount,Vector3 point,Vector3 direction)
    {
        if(storyRepair || phase!=Phase.Intact || cooldown>0 || amount<=0)return;
        damage+=amount;
        if(damage>=1)Break();
    }

    void Break()
    {
        phase=Phase.Approach;
        damage=0;
        armed=false;
        score=0;
    }

    RailPose pose;
    void Release()
    {
        if(!locked)return;
        locked=false;
        if(pose)pose.End();
        if(view)view.transform.SetPositionAndRotation(oldPosition,oldRotation);
        if(player)player.EndCinematic();
    }

    void OnDisable()=>Release();

    public float Advance(float at,float loop,float advance)
    {
        if(storyRepair)return 0;
        if(!player || !player.Giant || !recovery || Time.timeScale<=0)return advance;
        float remaining=Mathf.Repeat(centre-at,loop);
        trainClear=remaining>length*.5f+4 && remaining<loop-length*.5f-15;
        var giant=player.Giant.transform;
        Vector3 delta=giant.position-transform.position;
        delta.y=0;
        bool available=!player.IsHogarth && !player.IsCinematic && !recovery.BlocksWorldReset && giant.gameObject.activeInHierarchy;
        cooldown=Mathf.Max(0,cooldown-Time.deltaTime);
        if(phase==Phase.Intact && cooldown<=0 && armed && available && delta.magnitude<65 && remaining>52 && remaining<loop-22)Break();
        if(phase==Phase.Approach && remaining>length*.5f+4 && remaining<loop-22)
        {
            if(remaining<=StartDistance+advance)
            {
                if(available && delta.magnitude<5 && Mathf.Abs(giant.position.y-transform.position.y)<GiantAppearance.Shared.height && player.BeginCinematic())
                {
                    locked=true;
                    phase=Phase.Align;
                    var controller=giant.GetComponent<CharacterController>();
                    controller.enabled=false;
                    var pos=giant.position;
                    pos=transform.position-transform.right*4.9f;
                    pos.y=giant.position.y;
                    giant.SetPositionAndRotation(pos,Quaternion.LookRotation(transform.right));
                    controller.enabled=true;
                    pose=RailPose.Begin(giant,this);
                    view=Camera.main;
                    if(view)
                    {
                        oldPosition=view.transform.position;oldRotation=view.transform.rotation;
                        var posCam=transform.TransformPoint(new Vector3(20,6,-14));
                        view.transform.SetPositionAndRotation(posCam,Quaternion.LookRotation(transform.position+Vector3.up*5-posCam));
                    }
                }
                else advance=Mathf.Min(advance,Mathf.Max(0,remaining-StartDistance));
            }
        }
        if(phase==Phase.Align)
        {
            if(Keyboard.current?.aKey.wasPressedThisFrame==true || Gamepad.current?.dpad.left.wasPressedThisFrame==true)Press(false);
            else if(Keyboard.current?.dKey.wasPressedThisFrame==true || Gamepad.current?.dpad.right.wasPressedThisFrame==true)Press(true);
            if(remaining<=4+advance && phase==Phase.Align)phase=Phase.Impact;
        }
        if(phase==Phase.Impact && remaining<=2.25f+advance)
        {
            Release();
            if(player.IsHogarth)player.SetCharacter(false);
            var cc=giant.GetComponent<CharacterController>();
            cc.enabled=false;giant.position+=transform.right*4.9f;cc.enabled=true;
            recovery.TrainImpact();
            phase=Phase.Clear;
        }
        if(phase==Phase.Clear && remaining>loop-35 && remaining<loop-19)
        {
            phase=Phase.Intact;
            cooldown=8;
        }
        float goal=phase==Phase.Approach||phase==Phase.Align||phase==Phase.Impact?1-score/(float)Steps:0;
        split=Mathf.MoveTowards(split,goal,Time.deltaTime*(goal>split?1.7f:5));
        PoseSpans(split);
        seconds=Mathf.Max(0,(remaining-4)/7);
        distance=delta.magnitude;
        return advance;
    }

    bool storyRepair, trainClear;
    public bool CanStageRepair => trainClear && !locked && !storyRepair && phase!=Phase.Impact && phase!=Phase.Align;
    public void StageRepair(float amount)
    {
        storyRepair=true;
        PoseSpans(1-Mathf.Clamp01(amount));
    }

    public void FinishRepair()
    {
        storyRepair=false;
        phase=Phase.Intact;
        damage=0;
        score=0;
        cooldown=15;
        PoseSpans(0);
    }

    void PoseSpans(float separation)
    {
        split=separation;
        for(int i=0;i<2;i++)spans[i].localRotation=Quaternion.Euler((i==0?1:-1)*12*split,25*split,0);
    }

    public Vector3 Joint(int i) => spans[i].TransformPoint(Vector3.forward*((i==0?1:-1)*length*.5f));

    void Press(bool right)
    {
        score=right==(score%2==1)?score+1:Mathf.Max(0,score-1);
        if(score<Steps)return;
        // Move clear of the gauge before the locomotive crosses the repaired deck.
        var body=player.Giant.GetComponent<CharacterController>();
        body.enabled=false;
        player.Giant.transform.position-=transform.right*.6f;
        body.enabled=true;
        phase=Phase.Clear;
        Release();
    }

    float seconds,distance;
    GUIStyle text;
    void OnGUI()
    {
        if(storyRepair || player && player.IsCinematic && !locked || phase!=Phase.Approach && phase!=Phase.Align || Time.timeScale<=0 || !player || recovery.BlocksWorldReset)return;
        text??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        text.fontSize=Mathf.Clamp(Screen.width/56,14,30);
        string hint=phase==Phase.Align?$"STRAIGHTEN THE RAILS    {(score%2==0?"A  ◀":"D  ▶")}     {score}/{Steps}     {seconds:0.0}s":
            player.IsHogarth?"BRIDGE OUT   •   Switch to the Giant":distance>5?$"BRIDGE OUT   •   Reach the split rails   {distance:0} m":"TRAIN APPROACHING   •   Stand by";
        var rect=new Rect(Screen.width*.15f,Screen.height*.76f,Screen.width*.7f,text.fontSize*2.35f);
        var color=GUI.color;
        GUI.color=new Color(.035f,.055f,.1f,.94f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=new Color(1,.76f,.19f);GUI.DrawTexture(new Rect(rect.x,rect.yMax,rect.width*(phase==Phase.Align?Mathf.Clamp01(seconds/5.71f):1),4),Texture2D.whiteTexture);
        GUI.color=Color.white;text.normal.textColor=new Color(1,.91f,.64f);GUI.Label(rect,hint,text);GUI.color=color;
    }
}
