using UnityEngine;
using System.Collections.Generic;

// Cosmetic only. The original skeleton remains the movement and interaction rig.
[DefaultExecutionOrder(345)]
public sealed class BookGiantSkin : MonoBehaviour
{
    Animator book;
    Transform skull;
    CharacterController capsule;
    readonly List<Renderer> hidden=new();
    public bool Wearing=>book && book.gameObject.activeSelf;
    public Vector3 Eyes=>skull.position+transform.up*.49f+transform.forward*.83f;
    public void Wear(bool value){
        if(value==Wearing)return;
        if(!value){
            book.gameObject.SetActive(false);
            foreach(var r in hidden)if(r)r.forceRenderingOff=false;
            hidden.Clear();
            return;
        }
        GetComponent<CharacterOutfits>()?.Select(0);
        GetComponent<IronGiantCannon>()?.StowForBook();
        capsule=GetComponent<CharacterController>();
        if(!book){
            var asset=Resources.Load<GameObject>("MeshyCast/BookGiant");
            var model=Instantiate(asset,transform,false);
            book=model.GetComponent<Animator>();
            book.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            skull=book.GetBoneTransform(HumanBodyBones.Head);
            model.transform.localScale*=GiantAppearance.Shared.height/(1.9f*transform.lossyScale.y);
            model.transform.localPosition=Vector3.up*(capsule.center.y-capsule.height*.5f);
            model.transform.localRotation=Quaternion.identity;
        }
        book.gameObject.SetActive(true);
        foreach(var r in GetComponentsInChildren<Renderer>(true)){
            if(r.transform.IsChildOf(book.transform) || r.forceRenderingOff ||
               !(r is MeshRenderer || r is SkinnedMeshRenderer))continue;
            hidden.Add(r);r.forceRenderingOff=true;
        }
    }
    void LateUpdate(){
        if(!Wearing)return;
        var v=capsule.velocity;v.y=0;
        book.SetFloat("Speed",Mathf.Clamp01(v.magnitude/12f),.15f,Time.deltaTime);
    }
}