using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class RockwellLayoutEditor
{
    const string Dir="Assets/Art/RockwellLayout";
    const string File=Dir+"/Editable Rockwell.prefab";
    static RockwellLayoutEditor(){
        EditorSceneManager.sceneSaving+=(scene,path)=>{
            if(Application.isPlaying)return;
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<RockwellLayout>(out var layout)){
                    layout.ReadChanges();EditorUtility.SetDirty(layout);
                }
        };
    }
    static readonly Dictionary<Object,Object> saved=new();
    static readonly Dictionary<(Material,Color),Material> paints=new();
    static Object bank;
    static T Keep<T>(T obj) where T:Object{
        if(!obj || EditorUtility.IsPersistent(obj))return obj;
        if(saved.TryGetValue(obj,out var cached))return (T)cached;
        T copy;
        if(obj is Texture2D texture && !texture.isReadable){
            var temp=RenderTexture.GetTemporary(texture.width,texture.height);
            var prior=RenderTexture.active;
            try{
                Graphics.Blit(texture,temp);RenderTexture.active=temp;
                var readable=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
                readable.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);readable.Apply();
                readable.filterMode=texture.filterMode;readable.wrapMode=texture.wrapMode;
                copy=(T)(Object)readable;
            }finally{RenderTexture.active=prior;RenderTexture.ReleaseTemporary(temp);}
        }else copy=Object.Instantiate(obj);
        copy.name=obj.name;copy.hideFlags=HideFlags.None;
        AssetDatabase.AddObjectToAsset(copy,bank);saved.Add(obj,copy);return copy;
    }
    static Material Paint(Material source,Renderer renderer){
        if(!source)return null;
        var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
        Color color=block.HasColor("_BaseColor")?block.GetColor("_BaseColor"):source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):Color.white;
        if(paints.TryGetValue((source,color),out var cached))return cached;
        var mat=new Material(source){name=source.name+" preview"};
        if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);
        foreach(var field in mat.GetTexturePropertyNames()){
            var tex=mat.GetTexture(field);
            if(tex is Texture2D && !EditorUtility.IsPersistent(tex) && tex!=Texture2D.whiteTexture && tex!=Texture2D.blackTexture)mat.SetTexture(field,Keep(tex));
        }
        AssetDatabase.AddObjectToAsset(mat,bank);paints.Add((source,color),mat);return mat;
    }
    static Transform Copy(Transform source,Transform parent,string path,RockwellLayout layout,bool root=false){
        var t=new GameObject(source.name).transform;
        t.SetParent(parent,false);
        if(root){t.SetPositionAndRotation(source.position,source.rotation);t.localScale=source.lossyScale;}
        else{t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;}
        var marker=source.GetComponent<TownSpeaker>();
        if(source.TryGetComponent<StreetSense>(out var sense)){
            if(sense.military){Object.DestroyImmediate(t.gameObject);return null;}
            if(marker){
                var prefab=Resources.Load<GameObject>("RockwellCast/"+marker.id);
                if(prefab){
                    var child=(GameObject)PrefabUtility.InstantiatePrefab(prefab,t);
                    var sk=source.GetComponentInChildren<SkinnedMeshRenderer>();
                    if(sk)child.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=sk.sharedMaterial;
                    foreach(var b in child.GetComponentsInChildren<Transform>())
                        if(b.name=="LeftArm" || b.name=="RightArm"){
                            var from=System.Array.Find(source.GetComponentsInChildren<Transform>(),v=>v.name==b.name);
                            if(from)b.localRotation=from.localRotation;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                        }
                }
            }
        }else{
            if(source.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh &&
                source.TryGetComponent<MeshRenderer>(out var r) && !source.GetComponent<TMPro.TMP_Text>()){
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=Keep(filter.sharedMesh);
                var view=t.gameObject.AddComponent<MeshRenderer>();
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)slots[i]=Paint(slots[i],r);
                view.sharedMaterials=slots;view.shadowCastingMode=r.shadowCastingMode;
            }
            foreach(var pair in RockwellLayout.Children(source,path))
                if(!(pair.obj is RectTransform))Copy(pair.obj,t,pair.key,layout);
        }
        if(!root && t.childCount==0 && !t.GetComponent<Renderer>()){
            Object.DestroyImmediate(t.gameObject);return null;
        }
        if(!root)layout.items.Add(new RockwellLayout.Item{key=path,preview=t,original=t.localPosition,rotation=t.localRotation,scale=t.localScale});
        return t;
    }
    public static string Capture(){
        if(!Application.isPlaying)return "Run in Play Mode";
        var road=Object.FindFirstObjectByType<RockwellRoadside>();
        if(!road || !Object.FindFirstObjectByType<TownInteraction>())return "Town still loading";
        if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets/Art","RockwellLayout");
        if(System.IO.File.Exists(File))return "Layout already exists";
        var scene=EditorSceneManager.NewPreviewScene();
        try{
            var mesh=new Mesh{name="Rockwell preview geometry"};
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Dir+"/Geometry.asset"));bank=mesh;
            var instance=new GameObject("Editable Rockwell");SceneManager.MoveGameObjectToScene(instance,scene);
            var layout=instance.AddComponent<RockwellLayout>();
            var art=layout.artwork=new GameObject("Town placements").transform;art.SetParent(instance.transform,false);art.tag="EditorOnly";
            foreach(var pair in RockwellLayout.Children(road.transform,"")){
                var t=pair.obj;
                if(t.GetComponent<RockwellCoastalScenery>()||t.GetComponent<RockwellRailLoop>()||t.GetComponent<StreetPopulation>()||
                    t.name=="Mountain clearing" || t.name.Contains("ubstation") || t.name.StartsWith("Traffic ")){
                    var copy=Copy(t,art,pair.key,layout,true);
                    if(t.GetComponent<RockwellCoastalScenery>())RockwellLayout.DetailLevels(copy);
                }
            }
            EditorUtility.SetDirty(bank);AssetDatabase.SaveAssetIfDirty(bank);
            var asset=PrefabUtility.SaveAsPrefabAsset(instance,File,out bool ok);
            return "Saved "+ok+" placements "+layout.items.Count+" materials "+paints.Count+" meshes "+saved.Count;
        }finally{saved.Clear();paints.Clear();bank=null;EditorSceneManager.ClosePreviewScene(scene);}
    }
    public static string Install(){
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying || scene.name!="Chapter02_Rockwell_3D" || scene.isDirty)return "Scene not ready";
        if(Object.FindFirstObjectByType<RockwellLayout>())return "Already installed";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(File);
        if(!prefab)return "Missing layout";
        var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
        Undo.RegisterCreatedObjectUndo(root,"Place Rockwell");
        EditorSceneManager.MarkSceneDirty(scene);
        return "Saved "+EditorSceneManager.SaveScene(scene)+" / "+root.GetComponent<RockwellLayout>().items.Count;
    }
}