using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent, DefaultExecutionOrder(320)]
public sealed class CharacterOutfits : MonoBehaviour
{
    public OutfitDefinition[] alternatives;
    public SkinnedMeshRenderer body;
    public int Selection { get; private set; }
    public Light Lamp { get; private set; }
    readonly List<GameObject> pieces = new();
    Material original;
    InputAction change, flashlight;
    HogarthMovement boy;
    IronGiantMovement giant;
    Transform alternateChest;
    Transform toy, torch;
    Vector3 rightGrip, leftGrip;
    Transform jerseyBase, jerseyTop;
    MaterialPropertyBlock jersey;

    static Vector3 Grip(Transform hand)
    {
        var knuckles=Vector3.zero;
        int count=0;
        foreach(Transform finger in hand)
            if(finger.name.EndsWith("Middle1") || finger.name.EndsWith("Index1") || finger.name.EndsWith("Ring1")){
                knuckles+=finger.localPosition;
                count++;
            }
        if(count>0)return knuckles*(.85f/count);
        return Vector3.up*(.05f/Mathf.Max(.001f,hand.lossyScale.y));
    }

    void FitExplorer()
    {
        Transform left=Bone("mixamorig:LeftHand");
        if(!left || !Lamp || !toy)return;
        var lens=Lamp.transform.parent.Find("Trail lamp");
        if(!lens)return;
        var helmet=Lamp.transform.parent;
        var olive=new MaterialPropertyBlock();
        olive.SetColor("_BaseColor",new Color(.32f,.32f,.15f));
        foreach(Transform part in helmet)
            if (part.name=="Crown" || part.name=="Shell" || part.name=="Rim")
                part.GetComponent<Renderer>().SetPropertyBlock(olive);
        var crown=helmet.Find("Crown");
        if(crown)
        {
            var band=Instantiate(crown,helmet,false);
            band.name="Khaki helmet band";
            band.localPosition=new Vector3(0,.224f,.012f);
            band.localScale=new Vector3(.471f,.086f,.45f);
            olive.SetColor("_BaseColor",new Color(.71f,.49f,.26f));
            band.GetComponent<Renderer>().SetPropertyBlock(olive);
        }
        jerseyBase=Bone("mixamorig:Hips");
        jerseyTop=Bone("mixamorig:Neck");
        jersey=new MaterialPropertyBlock();
        torch=new GameObject("Explorer flashlight").transform;
        torch.SetParent(left,false);
        // The imported skeleton uses FBX units. Preserve the props' metre dimensions.
        foreach(var prop in new[]{torch,toy}){
            var s=prop.parent.lossyScale;
            prop.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(s.x)),1/Mathf.Max(.001f,Mathf.Abs(s.y)),1/Mathf.Max(.001f,Mathf.Abs(s.z)));
        }
        pieces.Add(torch.gameObject);
        leftGrip=Grip(left);
        rightGrip=Grip(toy.parent);
        var handle=Instantiate(lens,torch,false);
        handle.name="Flashlight grip";
        var rim=helmet.Find("Rim");
        if(rim && rim.TryGetComponent<Renderer>(out var trim))
            handle.GetComponent<Renderer>().sharedMaterial=trim.sharedMaterial;
        handle.localScale=new Vector3(.057f,.057f,.18f);
        handle.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        lens.SetParent(torch,false);
        lens.SetLocalPositionAndRotation(Vector3.forward*.09f,Quaternion.identity);
        lens.localScale=new Vector3(.092f,.092f,.07f);
        Lamp.transform.SetParent(torch,false);
        Lamp.transform.SetLocalPositionAndRotation(Vector3.forward*.155f,Quaternion.identity);
        Lamp.type=LightType.Point;
        Lamp.range=5;
        Lamp.intensity=2.1f;
        Lamp.shadows=LightShadows.None;
        Lamp.enabled=true;
        PoseProps();
    }

    bool stowed;
    public void ChooseTool(int index){
        if(index!=0 && !toy && alternatives is {Length:>0} && alternatives[0])FitGear(alternatives[0],true);
        stowed=index==0;
        if(toy)toy.gameObject.SetActive(index==2);
        if(torch)torch.gameObject.SetActive(index==1);
        if(Lamp)Lamp.enabled=index==1;
        lightWeight=rifleWeight=0;
    }
    public bool ExplorerAiming => !stowed && boy && boy.isActiveAndEnabled && boy.HasControl && !boy.IsAttached &&
        toy && torch && Lamp && !GameControls.PartnerPointer && Mouse.current?.rightButton.isPressed==true;
    public bool AimLeft => Lamp && Lamp.enabled;
    float rifleWeight, lightWeight;
    Animator explorerRig;
    readonly RaycastHit[] aimHits=new RaycastHit[16];

    void AimArm(bool left,float weight,Vector3 direction,Vector3 right)
    {
        if(weight<=0 || !explorerRig || !explorerRig.isHuman)return;
        var upper=explorerRig.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
        var lower=explorerRig.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
        var hand=explorerRig.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        if(!upper || !lower || !hand)return;
        float reach=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
        var goal=upper.position+direction*(reach*(left?.91f:.78f))+right*(left?-.035f:.025f);
        var pole=right*(left?-.33f:.33f)-Vector3.up;
        var a=upper.localRotation;
        var b=lower.localRotation;
        GiantVehicleThrow.SolveLimb(upper,lower,hand,goal,pole);
        upper.localRotation=Quaternion.Slerp(a,upper.localRotation,weight);
        lower.localRotation=Quaternion.Slerp(b,lower.localRotation,weight);
    }

    void OnGUI()
    {
        if(!ExplorerAiming || Time.timeScale<=0)return;
        var saved=GUI.color;
        float x=Screen.width*.5f,y=Screen.height*.5f;
        for(int pass=0;pass<2;pass++)
        {
            GUI.color=pass==0?Color.black:new Color(1,.89f,.53f);
            float h=pass==0?4:2;
            for(int s=-1;s<=1;s+=2)
            {
                GUI.DrawTexture(new Rect(x+s*10-4,y-h*.5f,8,h),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x-h*.5f,y+s*10-4,h,8),Texture2D.whiteTexture);
            }
        }
        GUI.color=saved;
    }

    void LateUpdate()=>PoseProps();
    public void PoseProps()
    {
        if(!toy || !torch)return;
        if (jerseyBase && jerseyTop)
        {
            var axis=jerseyTop.position-jerseyBase.position;
            axis/=Mathf.Max(.00001f,axis.sqrMagnitude);
            jersey ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(jersey);
            jersey.SetVector("_ShirtAxis",new Vector4(axis.x,axis.y,axis.z,-Vector3.Dot(axis,jerseyBase.position)));
            body.SetPropertyBlock(jersey);
        }
        if(!explorerRig)explorerRig=body.GetComponentInParent<Animator>();
        var basis=explorerRig?explorerRig.transform:transform;
        bool aim=ExplorerAiming;
        float step=Time.deltaTime*6;
        rifleWeight=Mathf.MoveTowards(rifleWeight,aim && !AimLeft?1:0,step);
        lightWeight=Mathf.MoveTowards(lightWeight,aim && AimLeft?1:0,step);
        var cam=(lightWeight+rifleWeight)>0?Camera.main:null;
        Vector3 target=basis.position+basis.forward*25;
        if(cam)
        {
            Ray ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
            float depth=Mathf.Max(.35f,Vector3.Dot(basis.position-ray.origin,ray.direction)+.7f);
            var shot=new Ray(ray.GetPoint(depth),ray.direction);
            float range=80;
            int count=Physics.RaycastNonAlloc(shot,aimHits,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(!aimHits[i].transform.IsChildOf(transform))range=Mathf.Min(range,aimHits[i].distance);
            target=shot.GetPoint(range);
            AimArm(false,rifleWeight,ray.direction,cam.transform.right);
            AimArm(true,lightWeight,ray.direction,cam.transform.right);
        }
        var grip=toy.parent.TransformPoint(rightGrip);
        var origin=torch.parent.TransformPoint(leftGrip);
        toy.rotation=Quaternion.Slerp(basis.rotation*Quaternion.Euler(32,9,0),
            Quaternion.LookRotation(target-grip),rifleWeight);
        toy.position=grip-toy.TransformVector(new Vector3(0,.053f,-.062f));
        torch.rotation=Quaternion.Slerp(basis.rotation*Quaternion.Euler(12,-7,0),
            Quaternion.LookRotation(target-origin),lightWeight);
        torch.position=origin;
        if(Lamp)
        {
            bool spot=lightWeight>.05f;
            Lamp.type=spot?LightType.Spot:LightType.Point;
            if(spot){Lamp.spotAngle=36;Lamp.innerSpotAngle=20;}
            Lamp.range=Mathf.Lerp(5,23,lightWeight);
            Lamp.intensity=Mathf.Lerp(2.1f,38f,lightWeight);
        }
    }

    // The equipped player uses a Mixamo skeleton. Keep the authored hero assets shared.
    public static void BindUpgradedGiant(GameObject original, GameObject equipped)
    {
        if (!original || !equipped || equipped.GetComponent<CharacterOutfits>() ||
            !original.TryGetComponent<CharacterOutfits>(out var source)) return;
        var chest = System.Array.Find(equipped.GetComponentsInChildren<Transform>(true),
            t => t.name == "mixamorig:Spine2");
        if (!chest) return;
        var outfit = equipped.AddComponent<CharacterOutfits>();
        outfit.alternatives = source.alternatives;
        outfit.alternateChest = chest;
        outfit.body = equipped.GetComponentInChildren<SkinnedMeshRenderer>(true);
    }

    void Start()
    {
        boy = GetComponent<HogarthMovement>();
        giant = GetComponent<IronGiantMovement>();
        var input = GetComponent<PlayerInput>().actions;
        if(giant)change = input.FindAction("Player/Outfit", true).Clone();
        flashlight = input.FindAction("Player/Flashlight", true).Clone();
        OnEnable();
    }

    void OnEnable() { if(giant && !boy)change?.Enable(); else change?.Disable(); flashlight?.Enable(); }
    void OnDisable() { change?.Disable(); flashlight?.Disable(); }
    void OnDestroy() { change?.Dispose(); flashlight?.Dispose(); }

    void Update()
    {
        if (Time.timeScale <= 0 || !(boy && boy.isActiveAndEnabled && boy.HasControl ||
                                    giant && giant.isActiveAndEnabled && giant.HasControl)) return;
        if (giant && !boy && change?.WasPressedThisFrame()==true){
            if(giant && TryGetComponent<BookGiantSkin>(out var worn) && worn.Wearing)worn.Wear(false);
            else if(giant && Selection==alternatives.Length){
                if(!TryGetComponent<BookGiantSkin>(out var book))book=gameObject.AddComponent<BookGiantSkin>();
                book.Wear(true);
            }
            else Select((Selection + 1) % (alternatives.Length + 1));
        }
        bool toggle=flashlight?.WasPressedThisFrame()==true;
        if(boy && Selection==0 && !toy && alternatives is {Length:>0} && alternatives[0] &&
            (toggle || Mouse.current?.rightButton.isPressed==true))
        {
            FitGear(alternatives[0],true);
            if(Lamp)Lamp.enabled=false;
        }
        if(toggle) ToggleLamp();
    }

    public void ToggleLamp()
    {
        if (Lamp) ChooseTool(Lamp.enabled?2:1);
    }

    public void Select(int slot)
    {
        if (slot < 0 || slot > alternatives.Length || slot == Selection) return;
        var outfit = slot == 0 ? null : alternatives[slot-1];
        if (outfit)
            foreach (var item in outfit.attachments)
                if (!item.visual || !Bone(item.bone)) { Debug.LogWarning("Missing outfit socket: " + item.bone,this); return; }

        foreach (var obj in pieces) { obj.SetActive(false); Destroy(obj); }
        pieces.Clear();
        rifleWeight=lightWeight=0;
        toy=torch=jerseyBase=jerseyTop=null;
        Lamp = null;
        if (original) { body.sharedMaterial = original; original = null; }
        stowed=false;
        Selection = slot;
        if (!outfit) return;
        if (outfit.bodyMaterial)
        {
            original = body.sharedMaterial;
            body.sharedMaterial = outfit.bodyMaterial;
        }
        FitGear(outfit,false);
    }

    void FitGear(OutfitDefinition outfit,bool plain)
    {
        foreach (var item in outfit.attachments)
        {
            if(!item.visual || !Bone(item.bone))continue;
            if(plain && item.bone!="mixamorig:RightHand" && !item.visual.GetComponentInChildren<Light>(true))continue;
            var obj = Instantiate(item.visual, Bone(item.bone), false);
            pieces.Add(obj);
            if(item.bone=="mixamorig:RightHand")toy=obj.transform;
            if (!Lamp) Lamp = obj.GetComponentInChildren<Light>(true);
        }
        if(Lamp && toy)
        {
            var hat=Lamp.transform.parent;
            FitExplorer();
            if(plain && torch)
            {
                jerseyBase=jerseyTop=null;
                if(hat && hat!=transform && pieces.Exists(o=>hat==o.transform || hat.IsChildOf(o.transform)))
                    hat.gameObject.SetActive(false);
            }
        }
    }

    Transform Bone(string id)
    {
        if (alternateChest && id == "CC_Base_Spine02") return alternateChest;
        return body ? System.Array.Find(body.bones, b => b && b.name == id) : null;
    }
}
