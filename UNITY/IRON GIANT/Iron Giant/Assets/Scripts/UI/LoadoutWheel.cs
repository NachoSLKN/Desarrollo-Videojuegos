using UnityEngine;
using UnityEngine.InputSystem;
using Armor=UpgradeManager.GiantVariant;
using Outfit=UpgradeManager.Outfit;

// Rockwell only. A single time-scale owner prevents a wheel cancel from opening Pause.
[DefaultExecutionOrder(-105)]
public sealed class LoadoutWheel : MonoBehaviour
{
    enum Item { Base,Plasma,Missiles,Arms,Legs,PlasmaLegs,MissileLegs,Combat,Laser,Flight,Cape,Partner,Hands,Lamp,Rifle,Classic,Explorer,Book }
    static readonly Item[] giant={Item.Base,Item.Plasma,Item.Missiles,Item.Arms,Item.PlasmaLegs,Item.MissileLegs,Item.Combat,Item.Legs,Item.Flight,Item.Laser,Item.Cape,Item.Book,Item.Partner};
    static readonly Item[] boy={Item.Hands,Item.Lamp,Item.Rifle,Item.Classic,Item.Explorer,Item.Partner};
    static readonly string[] labels={"BASE","PLASMA","MISSILES","DUAL","LEGS","PLASMA +","MISSILE +","COMBAT","LASER","FLIGHT","CAPE","STAY","HANDS","LAMP","RIFLE","CLASSIC","EXPLORER","BOOK"};
    static readonly Color ink=new Color32(18,28,37,255),paper=new Color32(255,235,191,255),amber=new Color32(255,161,53,255),teal=new Color32(117,222,210,255);
    RockwellPlayerRig rig;
    CharacterOutfits outfits;
    IronGiantMovement motor;
    Item[] items;
    Vector2 pointer;
    bool pad,opened;
    int pick=-1;
    float previous;
    Texture2D ring,wedge;
    int segments;
    GUIStyle type;
    static LoadoutWheel owner;
    static int cancelled=-1;
    public static bool Active=>owner;
    public static bool BlocksPause=>owner || cancelled==Time.frameCount;
    public void Bind(RockwellPlayerRig player){rig=player;motor=rig.Giant.GetComponent<IronGiantMovement>();}
    bool Available=>rig && !rig.IsCinematic && !SceneTransition.IsLoading && !SeaPrologue.Active && !ForestChapter.Active &&
        !RooftopLift.Waiting && !RooftopLift.Playing && StoryArchive.Replay==null && (!AnnieDiner.Busy || AnnieDiner.Inside) &&
        (rig.IsHogarth?rig.Hogarth.GetComponent<HogarthMovement>().HasControl:motor && motor.isActiveAndEnabled && motor.HasControl);
    void Update(){
        var k=Keyboard.current;var g=Gamepad.current;
        if(!opened){
            if(owner || Time.timeScale<=0 || !(k?.rKey.wasPressedThisFrame==true || g?.leftShoulder.wasPressedThisFrame==true) || !Available)return;
            items=rig.IsHogarth?boy:giant;
            outfits=(rig.IsHogarth?rig.Hogarth:rig.Giant).GetComponent<CharacterOutfits>();
            pad=g?.leftShoulder.isPressed==true;
            pointer=Vector2.zero;pick=-1;previous=Time.timeScale;
            opened=true;owner=this;Time.timeScale=0;BuildRing(items.Length);
            return;
        }
        if(!Available || GameControls.PausePressed || g?.buttonEast.wasPressedThisFrame==true){
            cancelled=Time.frameCount;Close(false);return;
        }
        if(pad)pointer=g!=null?g.rightStick.ReadValue():Vector2.zero;
        else if(Mouse.current!=null)pointer=Vector2.ClampMagnitude(pointer+Mouse.current.delta.ReadValue()/Mathf.Max(80,Screen.height*.16f),1);
        float step=360f/items.Length;
        pick=pointer.magnitude<.24f?-1:Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(pointer.x,pointer.y)*Mathf.Rad2Deg+step/2,360)/step)%items.Length;
        if(pad?g?.leftShoulder.isPressed!=true:k?.rKey.isPressed!=true)Close(true);
    }
    void Close(bool choose){
        if(!opened)return;
        opened=false;owner=null;Time.timeScale=previous;
        if(choose && pick>=0 && Allowed(items[pick]))Use(items[pick]);
    }
    void OnDisable()=>Close(false);
    void OnApplicationFocus(bool focus){if(!focus)Close(false);}
    void OnDestroy(){if(ring)Destroy(ring);if(wedge)Destroy(wedge);}
    static Armor Parts(Item x)=>x switch{
        Item.Plasma=>Armor.LeftArmWar,Item.Missiles=>Armor.RightArm,Item.Arms=>Armor.LeftArmWar|Armor.RightArm,
        Item.Legs=>Armor.Legs,Item.PlasmaLegs=>Armor.LeftArmWar|Armor.Legs,Item.MissileLegs=>Armor.RightArm|Armor.Legs,
        Item.Combat=>Armor.FullArmor,_=>Armor.Normal};
    bool Allowed(Item x){
        var inv=UpgradeManager.Instance;
        if(!rig.IsHogarth && UpgradeManager.TestingGear && x!=Item.Partner)return true;
        switch(x){
            case Item.Book:return true;
            case Item.Partner:return rig.CanCommandPartner;
            case Item.Classic:case Item.Hands:return outfits;
            case Item.Lamp:case Item.Rifle:return outfits && outfits.alternatives is {Length:>0};
            case Item.Explorer:return outfits && inv && inv.Owns(Outfit.Explorer);
            case Item.Cape:return outfits && inv && inv.Owns(Outfit.Cape);
            case Item.Laser:return UpgradeManager.CanFireEyeLaser;
            case Item.Flight:return UpgradeManager.CanFly;
            default:return x==Item.Base || (inv && (inv.Purchased&Parts(x))==Parts(x));
        }
    }
    void Use(Item x){
        var inv=UpgradeManager.Instance;
        switch(x){
            case Item.Partner:
                var ui=FindFirstObjectByType<ChapterPresentation>();
                if(ui)ui.TogglePartner();else rig.TogglePartner();
                break;
            case Item.Hands:case Item.Rifle:case Item.Lamp:
                outfits.ChooseTool(x==Item.Lamp?1:x==Item.Rifle?2:0);break;
            case Item.Book:
                if(!rig.Giant.TryGetComponent<BookGiantSkin>(out var book))book=rig.Giant.AddComponent<BookGiantSkin>();
                book.Wear(!book.Wearing);break;
            case Item.Classic:case Item.Explorer:case Item.Cape:
                if(x==Item.Cape)rig.Giant.GetComponent<BookGiantSkin>()?.Wear(false);
                var kind=x==Item.Cape?Outfit.Cape:Outfit.Explorer;
                bool on=x==Item.Cape?outfits.Selection==0:x==Item.Explorer;
                if(inv && !(UpgradeManager.TestingGear && kind==Outfit.Cape))inv.SetOutfit(kind,on);
                rig.Dress(kind,on);break;
            case Item.Laser:
                var eyeGun=rig.Giant.GetComponent<IronGiantCannon>();
                if(eyeGun)eyeGun.EyeSelected=true;
                break;
            case Item.Flight:
                if(UpgradeManager.TestingGear && !motor.InFlight && !UpgradeManager.HasArmor(Armor.Legs))
                    rig.Giant.GetComponent<IronGiantCannon>()?.EquipOwned(UpgradeManager.Equipped|Armor.Legs);
                motor.ToggleFlight();break;
            default:
                var gun=rig.Giant.GetComponent<IronGiantCannon>();
                if(gun)gun.EquipOwned(Parts(x));
                break;
        }
    }
    string Label(Item x)=>x switch{
        Item.Partner=>rig.PartnerStays?"FOLLOW":"STAY",
        Item.Flight when motor.InFlight=>"LAND",
        Item.Book when rig.Giant.TryGetComponent<BookGiantSkin>(out var skin) && skin.Wearing=>"ORIGINAL",
        Item.Cape when outfits && outfits.Selection!=0=>"NO CAPE",
        _=>labels[(int)x]};
    string Hint(Item x){
        if(!Allowed(x))return x==Item.Partner?"UNAVAILABLE":"LOCKED  /  DEAN'S";
        return x switch{
            Item.PlasmaLegs=>"PLASMA + LEGS",Item.MissileLegs=>"MISSILES + LEGS",
            Item.Combat=>"COMBAT  /  Y CANNON",Item.Arms=>"BOTH ARMS",Item.Laser=>"BEAM  /  RMB + LMB",
            Item.Rifle=>"TOY RIFLE",Item.Lamp=>"FLASHLIGHT",Item.Hands=>"EMPTY HANDS",
            Item.Partner=>rig.PartnerStays?"FOLLOW ME":"STAY HERE",
            _=>Label(x)};
    }
    void BuildRing(int n){
        if(segments==n)return;
        segments=n;
        if(ring)Destroy(ring);if(wedge)Destroy(wedge);
        const int size=640;
        ring=new Texture2D(size,size,TextureFormat.RGBA32,false);
        wedge=new Texture2D(size,size,TextureFormat.RGBA32,false);
        var a=new Color32[size*size];var b=new Color32[a.Length];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=x-319.5f,dy=y-319.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
            float angle=Mathf.Atan2(dx,dy)/(2*Mathf.PI)+.5f;
            float tooth=angle*48-Mathf.Floor(angle*48);
            int i=y*size+x;
            if(r>302+14*tooth)continue;
            float delta=Mathf.Abs(angle*n-Mathf.Round(angle*n));
            if(r>302)a[i]=ink;
            else if(r>296 || (r>138 && r<143))a[i]=paper;
            else if(r<132)a[i]=new Color32(16,26,34,250);
            else if(r<149 || r>291 || delta>.484f)a[i]=ink;
            else{
                a[i]=new Color32(35,51,60,243);
                if(Mathf.Abs(angle-.5f)*n<.484f)b[i]=amber;
            }
        }
        ring.SetPixels32(a);ring.Apply(false,true);wedge.SetPixels32(b);wedge.Apply(false,true);
    }
    void Text(float x,float y,float width,string label,int size,Color color){
        type.fontSize=size;type.normal.textColor=color;
        while(type.fontSize>12 && type.CalcSize(new GUIContent(label)).x>width)type.fontSize--;
        GUI.Label(new Rect(x-width*.5f,y-19,width,38),label,type);
    }
    void Icon(Item x,Vector2 c,Color color,bool locked){
        GUI.color=color;
        void Bar(float a,float b,float w,float h,float angle=0){
            var old=GUI.matrix;var p=c+new Vector2(a,b);
            if(angle!=0)GUIUtility.RotateAroundPivot(angle,p);
            GUI.DrawTexture(new Rect(p.x-w/2,p.y-h/2,w,h),Texture2D.whiteTexture);
            GUI.matrix=old;
        }
        if(locked){
            Bar(0,5,21,15);Bar(-6,-6,4,10);Bar(6,-6,4,10);Bar(0,-11,15,4);
        }else switch(x){
            case Item.Partner:Bar(-9,-7,8,9);Bar(9,-7,8,9);Bar(-9,6,13,12);Bar(9,6,13,12);break;
            case Item.Hands:Bar(0,5,20,14);for(int i=0;i<4;i++)Bar(-8+5*i,-7,3,14);Bar(-13,2,5,12,-30);break;
            case Item.Lamp:Bar(-5,0,24,9);Bar(7,0,7,17);for(int i=-1;i<=1;i++)Bar(17,i*7,8,2,20*i);break;
            case Item.Rifle:Bar(-3,0,29,6);Bar(14,-2,16,3);Bar(-15,4,10,9,-12);Bar(1,6,4,10,-16);break;
            case Item.Book:Bar(-8,0,13,20,-7);Bar(8,0,13,20,7);Bar(0,0,2,23);break;
            case Item.Laser:Bar(0,-7,27,4);Bar(-6,4,3,14);Bar(6,4,3,14);break;
            case Item.Classic:case Item.Cape:case Item.Explorer:
                Bar(0,2,16,22);Bar(-11,-6,10,10,-30);Bar(11,-6,10,10,30);
                if(x!=Item.Classic)Bar(0,12,30,4);break;
            case Item.Flight:case Item.Legs:
                for(int s=-1;s<=1;s+=2){Bar(s*7,-4,9,17);Bar(s*8,6,12,5);if(x==Item.Flight)Bar(s*7,13,3,6);}break;
            case Item.Combat:case Item.Base:
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Bar(12*Mathf.Cos(a),12*Mathf.Sin(a),x==Item.Combat?8:4,10,i*45);}
                if(x==Item.Combat)Bar(0,0,9,9,45);break;
            default:
                int count=x==Item.Arms?2:1;
                for(int i=0;i<count;i++){int a=i*18-(count-1)*9;Bar(a,0,11,18);Bar(a,-11,6,6);Bar(a,11,15,4);}
                if(x==Item.Missiles||x==Item.MissileLegs)Bar(0,-13,7,7,45);
                if(x==Item.PlasmaLegs||x==Item.MissileLegs){Bar(16,0,11,3);Bar(16,0,3,11);}break;
        }
        GUI.color=Color.white;
    }
    void OnGUI(){
        if(!opened || Event.current.type!=EventType.Repaint)return;
        type??=new GUIStyle(GUIStyle.none){font=ComicType.Shared.letters,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        GUI.depth=-110;
        GUI.color=new Color(.025f,.045f,.06f,.48f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
        float scale=Mathf.Min(Screen.width,Screen.height)/750f;
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),Quaternion.identity,Vector3.one*scale);
        Rect square=new Rect(-320,-320,640,640);
        GUI.DrawTexture(square,ring);
        float step=360f/items.Length;
        if(pick>=0){
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(step*pick,Vector2.zero);
            GUI.DrawTexture(square,wedge);GUI.matrix=old;
        }
        for(int i=0;i<items.Length;i++){
            var item=items[i];float angle=i*step*Mathf.Deg2Rad;
            var center=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*219;
            var tint=i==pick?ink:Allowed(item)?paper:new Color(.59f,.64f,.65f);
            Icon(item,center-Vector2.up*12,tint,!Allowed(item));
            Text(center.x,center.y+19,items.Length==6?147:99,Label(item),18,tint);
            if(!rig.IsHogarth && (int)item<=7 && Parts(item)==UpgradeManager.Equipped){
                var p=center*1.25f;GUI.color=i==pick?ink:teal;
                GUI.DrawTexture(new Rect(p.x-5,p.y-5,10,10),Texture2D.whiteTexture);GUI.color=Color.white;
            }
        }
        Text(0,-42,182,rig.IsHogarth?"HOGARTH":UpgradeManager.TestingGear?"GIANT / TEST":"IRON GIANT",18,teal);
        Text(0,0,236,pick<0?"EQUIPMENT":Hint(items[pick]),27,paper);
        Text(0,42,180,pick>=0 && Allowed(items[pick])?"RELEASE TO USE":"RELEASE TO CLOSE",15,amber);
        var dot=pointer*121;GUI.color=amber;
        GUI.DrawTexture(new Rect(dot.x-5,-dot.y-5,10,10),Texture2D.whiteTexture);GUI.color=Color.white;
        Text(0,344,655,pad?"RIGHT STICK   /   RELEASE LB TO SELECT   /   B CANCEL":"MOUSE   /   RELEASE R TO SELECT   /   ESC CANCEL",19,paper);
        GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
    }
}