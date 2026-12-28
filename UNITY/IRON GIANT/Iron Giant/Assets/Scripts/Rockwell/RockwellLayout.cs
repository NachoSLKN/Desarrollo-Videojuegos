using UnityEngine;
using System.Collections.Generic;

// Static placement data survives stripping of the EditorOnly visual hierarchy.
[DefaultExecutionOrder(-900)]
public sealed class RockwellLayout : MonoBehaviour
{
    [System.Serializable] public class Item {
        public string key;
        public Transform preview;
        public Vector3 original,scale,offset,ratio=Vector3.one;
        public Quaternion rotation,turn=Quaternion.identity;
        public bool hidden;
    }
    public Transform artwork;
    public List<Item> items=new();
    static RockwellLayout active;
    void OnEnable(){active=this;}
    void Awake(){
        active=this;
        if(artwork){ReadChanges();artwork.gameObject.SetActive(false);}
    }
    public void ReadChanges(){
        foreach(var item in items){
            var t=item.preview;if(!t)continue;
            item.offset=t.localPosition-item.original;
            item.turn=t.localRotation*Quaternion.Inverse(item.rotation);
            item.ratio=new Vector3(t.localScale.x/Mathf.Max(.00001f,Mathf.Abs(item.scale.x)),t.localScale.y/Mathf.Max(.00001f,Mathf.Abs(item.scale.y)),t.localScale.z/Mathf.Max(.00001f,Mathf.Abs(item.scale.z)));
            item.ratio=Vector3.Scale(item.ratio,new Vector3(Mathf.Sign(item.scale.x),Mathf.Sign(item.scale.y),Mathf.Sign(item.scale.z)));
            item.hidden=!t.gameObject.activeSelf;
        }
    }
    public static IEnumerable<(Transform obj,string key)> Children(Transform parent,string path){
        var counts=new Dictionary<string,int>();
        foreach(Transform t in parent){
            counts.TryGetValue(t.name,out int n);counts[t.name]=n+1;
            yield return (t,path+"/"+t.name+"#"+n);
        }
    }
    static void Place(Transform parent,string path,Dictionary<string,Item> map){
        foreach(var pair in Children(parent,path)){
            var t=pair.obj;
            if(map.TryGetValue(pair.key,out var item)){
                if(item.hidden)t.gameObject.SetActive(false);
                t.localPosition+=item.offset;
                t.localRotation=item.turn*t.localRotation;
                t.localScale=Vector3.Scale(t.localScale,item.ratio);
                if(t.TryGetComponent<StreetMotor>(out var motor))motor.ShiftRoute(item.offset);
            }
            if(t.childCount>0)Place(t,pair.key,map);
        }
    }
    static void ApplyPart(Transform root,bool people){
        if(!active)return;
        var map=new Dictionary<string,Item>();
        foreach(var i in active.items)
            if(i.hidden || i.offset.sqrMagnitude>.000001f || i.turn!=Quaternion.identity || i.ratio!=Vector3.one)map[i.key]=i;
        if(map.Count==0)return;
        foreach(var pair in Children(root,"")){
            if(people!=pair.obj.TryGetComponent<StreetPopulation>(out _))continue;
            Place(pair.obj,pair.key,map);
        }
    }
    public static void Apply(Transform root)=>ApplyPart(root,false);
    public static void Residents(Transform root){
        ApplyPart(root,true);
        foreach(var resident in root.GetComponentsInChildren<CivilianRoutine>(true)){
            if(resident.GetComponent<LODGroup>())continue;
            var skins=resident.GetComponentsInChildren<SkinnedMeshRenderer>();
            if(skins.Length==0)continue;
            var lod=resident.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.017f,skins)});
            lod.RecalculateBounds();
        }
    }
    public static void DetailLevels(Transform coast){
        foreach(Transform t in coast){
            if(t.GetComponent<LODGroup>() || t.GetComponentInChildren<LODGroup>(true))continue;
            if(!t.name.EndsWith(" building") && !t.name.StartsWith("Fisher_Boat") && t.name!="Main Street sidewalk")continue;
            var all=t.GetComponentsInChildren<MeshRenderer>();
            if(all.Length<2)continue;
            var large=new List<Renderer>();
            foreach(var r in all)if(r.bounds.size.sqrMagnitude>4f)large.Add(r);
            if(large.Count==0 || large.Count==all.Length)continue;
            var lod=t.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.065f,all),new LOD(.004f,large.ToArray())});
            lod.RecalculateBounds();
        }
    }
}