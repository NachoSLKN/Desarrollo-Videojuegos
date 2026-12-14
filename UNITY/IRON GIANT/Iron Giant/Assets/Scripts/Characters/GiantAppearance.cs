using UnityEngine;

// One reference pose for all chapters. Clothing, exhaust and light effects are independent.
public sealed class GiantAppearance : ScriptableObject
{
    [Min(1)] public float height=19.5f;
    public Material metal;
    static GiantAppearance profile;
    public static GiantAppearance Shared => profile ? profile : profile=Resources.Load<GiantAppearance>("GiantAppearance");

    public void Finish(Transform root, bool cinematic=false)
    {
        if(!cinematic && !root.TryGetComponent<EncounterEyes>(out _))
            root.gameObject.AddComponent<EncounterEyes>().Bind(root);
        if(!metal)return;
        foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh || skin.sharedMesh.vertexCount==0)continue;
            // Modular parts travel beyond the imported idle bounds during the shot.
            skin.updateWhenOffscreen=true;
            var slots=skin.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=metal;
            skin.sharedMaterials=slots;
        }
    }

    // Rest heights in actor space. Both FBX rigs are authored at the same
    // height, but the armoured rig has its origin above the soles.
    public static Bounds Geometry(Transform root)
    {
        bool armored=root.Find("IronGiant_Player_LeftArmWar_Visual");
        float restHeight=armored?3f:2.995f;
        float soles=armored?-1.15f:0;
        return new Bounds(Vector3.up*(soles+restHeight*.5f), Vector3.one*restHeight);
    }

    public void Dress(Transform actor)
    {
        var bounds=Geometry(actor);
        if(bounds.size.y<.1f)return;
        var controller=actor.GetComponent<CharacterController>();
        bool active=controller && controller.enabled;
        if(active)controller.enabled=false;
        float ratio=height/(bounds.size.y*actor.lossyScale.y);
        actor.localScale*=ratio;
        if(controller)
        {
            controller.height=bounds.size.y;
            controller.radius=bounds.size.y*.133f;
            controller.center=new Vector3(0,bounds.center.y,0);
        }
        var probe=actor.Find("GroundCheck");
        if(probe)probe.localPosition=Vector3.up*(bounds.min.y+.08f/actor.lossyScale.y);
        var target=actor.Find("CameraTarget");
        if(target)target.localPosition=Vector3.up*(bounds.min.y+bounds.size.y*.58f);
        Finish(actor);
        if(active)controller.enabled=true;
    }
}
