using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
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

    static Vector3 Grip(Transform hand)
    {
        foreach(Transform finger in hand)
            if(finger.name.Contains("Middle1"))return finger.localPosition*.78f;
        return new Vector3(0,.055f,0);
    }

    void FitExplorer()
    {
        Transform left=Bone("mixamorig:LeftHand");
        if(!left || !Lamp || !toy)return;
        var lens=Lamp.transform.parent.Find("Trail lamp");
        if(!lens)return;
        torch=new GameObject("Explorer flashlight").transform;
        torch.SetParent(left,false);
        pieces.Add(torch.gameObject);
        leftGrip=Grip(left);
        rightGrip=Grip(toy.parent);
        var handle=Instantiate(lens,torch,false);
        handle.name="Flashlight grip";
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

    void LateUpdate()=>PoseProps();
    public void PoseProps()
    {
        if(!toy || !torch)return;
        var frame=body.GetComponentInParent<Animator>();
        var basis=frame?frame.transform:transform;
        // Anchor at the knuckles while damping the wrist roll of running clips.
        toy.rotation=basis.rotation*Quaternion.Euler(23,9,0);
        toy.position=toy.parent.TransformPoint(rightGrip)-toy.TransformVector(new Vector3(0,.075f,-.062f));
        torch.rotation=basis.rotation*Quaternion.Euler(12,-7,0);
        torch.localPosition=leftGrip;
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
        change = input.FindAction("Player/Outfit", true).Clone();
        flashlight = input.FindAction("Player/Flashlight", true).Clone();
        OnEnable();
    }

    void OnEnable() { change?.Enable(); flashlight?.Enable(); }
    void OnDisable() { change?.Disable(); flashlight?.Disable(); }
    void OnDestroy() { change?.Dispose(); flashlight?.Dispose(); }

    void Update()
    {
        if (Time.timeScale <= 0 || !(boy && boy.isActiveAndEnabled && boy.HasControl ||
                                    giant && giant.isActiveAndEnabled && giant.HasControl)) return;
        if (change.WasPressedThisFrame()) Select((Selection + 1) % (alternatives.Length + 1));
        if (flashlight.WasPressedThisFrame()) ToggleLamp();
    }

    public void ToggleLamp()
    {
        if (Lamp) Lamp.enabled = !Lamp.enabled;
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
        toy=torch=null;
        Lamp = null;
        if (original) { body.sharedMaterial = original; original = null; }
        Selection = slot;
        if (!outfit) return;
        if (outfit.bodyMaterial)
        {
            original = body.sharedMaterial;
            body.sharedMaterial = outfit.bodyMaterial;
        }
        foreach (var item in outfit.attachments)
        {
            var obj = Instantiate(item.visual, Bone(item.bone), false);
            pieces.Add(obj);
            if(item.bone=="mixamorig:RightHand")toy=obj.transform;
            if (!Lamp) Lamp = obj.GetComponentInChildren<Light>(true);
        }
        if(Lamp && toy)FitExplorer();
    }

    Transform Bone(string id)
    {
        if (alternateChest && id == "CC_Base_Spine02") return alternateChest;
        return body ? System.Array.Find(body.bones, b => b && b.name == id) : null;
    }
}
