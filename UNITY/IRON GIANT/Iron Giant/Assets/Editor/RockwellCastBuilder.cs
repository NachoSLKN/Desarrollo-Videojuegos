using UnityEditor;
using UnityEngine;
using System.Linq;
using System.IO;

public static class RockwellCastBuilder
{
    [InitializeOnLoadMethod]
    static void CheckCast()
    {
        if(!Directory.Exists("Assets/Resources/RockwellCast"))
            EditorApplication.delayCall += Build;
    }

    [MenuItem("Tools/Rockwell/Build cast palettes")]
    public static void Build()
    {
        const string root = "Assets/Art/RockwellCast";
        var shader = Shader.Find("TheVayuputra/ToonShader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new System.Exception("Toon shader unavailable");
        int count = 0;
        if(!AssetDatabase.IsValidFolder("Assets/Resources/RockwellCast"))
            AssetDatabase.CreateFolder("Assets/Resources","RockwellCast");
        foreach (var path in Directory.GetFiles(root,"*.fbx",SearchOption.AllDirectories))
        {
            string modelPath = path.Replace('\\','/');
            string name = Path.GetFileNameWithoutExtension(path);
            if(name.EndsWith("Rig")) continue;
            if(name!="Jeep") modelPath=modelPath.Replace(".fbx","Rig.fbx");
            string folder = root+"/"+name+"/";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            foreach (string palette in new[]{"Original","Harbor","Autumn"})
            {
                string key = folder+name+"_"+palette;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder+palette+".png");
                if (!texture || !model) throw new System.Exception("Missing asset "+key);
                var material = AssetDatabase.LoadAssetAtPath<Material>(key+".mat");
                if (!material)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material,key+".mat");
                }
                material.mainTexture = texture;
                material.color = Color.white;
                material.SetFloat("_MinimumShade",.56f);
                material.SetFloat("_ScenePointLighting",1);
                material.SetFloat("_StrokeWidth",name=="Jeep"?.005f:.0028f);
                material.SetColor("_EdgeColor",Color.black);
                material.SetColor("_GlossTint",Color.black);
                EditorUtility.SetDirty(material);
                var go = Object.Instantiate(model);
                try
                {
                    go.name = name+"_"+palette;
                    var renderers = go.GetComponentsInChildren<Renderer>();
                    if(renderers.Length!=1) throw new System.Exception("Check renderer "+key);
                    foreach(var r in renderers) r.sharedMaterials=r.sharedMaterials.Select(_=>material).ToArray();
                    PrefabUtility.SaveAsPrefabAsset(go,key+".prefab",out bool saved);
                    if(!saved) throw new System.Exception("Save failed "+key);
                    if(name!="Jeep" && palette=="Original")
                        PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/RockwellCast/"+name+".prefab");
                    count++;
                }
                finally { Object.DestroyImmediate(go); }
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Rockwell cast prefabs saved "+count);
    }
}
