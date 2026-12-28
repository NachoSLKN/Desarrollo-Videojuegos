using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;

// Cosmetic try-on for the base character. Never writes to inventory or transfers player control.
[DefaultExecutionOrder(164)]
public sealed class ArmorTryOn : MonoBehaviour
{
    Animator source,recipient;
    GameObject template,mount,armor;
    Renderer[] originals;
    AnimatorCullingMode oldCull;
    HumanPoseHandler reader,writer;
    HumanPose pose;
    bool open;
    ArmorDeployment motion;
    RockwellPlayerRig rig;
    public void Bind(GameObject war,RockwellPlayerRig owner){template=war;rig=owner;}
    void StartTrial(){
        source=GetComponent<Animator>();
        var prefab=template.transform.Find("IronGiant_Player_LeftArmWar_Visual");
        var target=template.GetComponent<Animator>();
        if(!source || !source.isHuman || !target || !target.isHuman || !prefab)return;
        armor=template.GetComponent<IronGiantCannon>().ArmorSource;
        originals=GetComponentsInChildren<Renderer>(true).Where(r=>r is SkinnedMeshRenderer || r.transform.parent && (r.transform.parent.name=="LeftEyeFX"||r.transform.parent.name=="RightEyeFX")).Where(r=>!r.forceRenderingOff).ToArray();
        mount=new GameObject("Live armor fitting");
        mount.transform.SetParent(transform,false);
        mount.transform.localPosition=Vector3.up*1.15f;
        var visual=Instantiate(prefab,mount.transform,false);
        visual.name=prefab.name;
        foreach(var c in visual.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var fx in visual.GetComponentsInChildren<ParticleSystem>(true))fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        recipient=mount.AddComponent<Animator>();
        recipient.avatar=target.avatar;
        recipient.runtimeAnimatorController=target.runtimeAnimatorController;
        recipient.applyRootMotion=false;
        recipient.Rebind();
        recipient.Update(0);
        recipient.enabled=false;
        oldCull=source.cullingMode;
        source.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        reader=new HumanPoseHandler(source.avatar,source.transform);
        writer=new HumanPoseHandler(recipient.avatar,recipient.transform);
        GiantAppearance.Shared.Finish(mount.transform,true);
        foreach(var r in originals)r.forceRenderingOff=true;
        open=true;
        IronGiantCannon.ShowArmor(mount.transform,armor,UpgradeManager.GiantVariant.FullArmor,true);
        motion=mount.GetComponent<ArmorDeployment>();
    }
    void LateUpdate(){
        if(!rig || rig.IsHogarth || rig.IsCinematic || Time.timeScale<=0 || SceneTransition.IsLoading){
            if(mount && (!rig || rig.IsCinematic || rig.IsHogarth))Clear();
            return;
        }
        if(Keyboard.current?.qKey.wasPressedThisFrame==true){
            if(!mount)StartTrial();
            else{
                open=!open;
                IronGiantCannon.ShowArmor(mount.transform,armor,UpgradeManager.GiantVariant.FullArmor,open);
            }
        }
        if(!mount)return;
        if(!open && !motion.Locked){Clear();return;}
        reader.GetHumanPose(ref pose);
        writer.SetHumanPose(ref pose);
        mount.transform.position+=source.GetBoneTransform(HumanBodyBones.Hips).position-recipient.GetBoneTransform(HumanBodyBones.Hips).position;
    }
    void OnDisable()=>Clear();
    void Clear(){
        if(!mount)return;
        foreach(var r in originals)if(r)r.forceRenderingOff=false;
        if(source)source.cullingMode=oldCull;
        reader?.Dispose();writer?.Dispose();reader=writer=null;
        mount.SetActive(false);Destroy(mount);mount=null;open=false;
    }
}