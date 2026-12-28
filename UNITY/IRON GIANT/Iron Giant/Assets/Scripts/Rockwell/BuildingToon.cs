using UnityEngine;
using UnityEngine.SceneManagement;

// Cover authored structures in every scene, including the character test town.
// Runtime cottages and the lighthouse inherit the same shader from RockwellRoadside.
public sealed class BuildingToon : MonoBehaviour
{
    readonly System.Collections.Generic.Dictionary<Material,Material> finishes = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }

    static void Apply(Scene scene, LoadSceneMode mode)
    {
        foreach(var root in scene.GetRootGameObjects()) Dress(root.transform);
        // Include props assembled in Start, after the authored scene is dressed.
        var roots=scene.GetRootGameObjects();
        foreach(var root in roots)
        {
            if(!root.activeInHierarchy)continue;
            var host=root.GetComponent<BuildingToon>() ?? root.AddComponent<BuildingToon>();
            host.StartCoroutine(AfterBuild(scene));
            break;
        }
    }

    static System.Collections.IEnumerator AfterBuild(Scene scene)
    {
        yield return null;
        if(scene.isLoaded)foreach(var root in scene.GetRootGameObjects())Dress(root.transform);
    }

    public static void Dress(Transform root)
    {
        if(!GiantAppearance.Shared || !GiantAppearance.Shared.metal)return;
        var shader=GiantAppearance.Shared.metal.shader;
        BuildingToon cache=null;
        foreach(var mesh in root.GetComponentsInChildren<Renderer>(true))
        {
            if(!(mesh is MeshRenderer || mesh is SkinnedMeshRenderer) ||
               mesh.GetComponent<TMPro.TMP_Text>() || mesh.GetComponent<TMPro.TMP_SubMesh>()) continue;
            var slots=mesh.sharedMaterials;
            bool changed=false;
            for(int i=0;i<slots.Length;i++)
            {
                var source=slots[i];
                if(!source || source.shader==shader || source.renderQueue>=2500 ||
                   source.IsKeywordEnabled("_EMISSION") || source.IsKeywordEnabled("_ALPHATEST_ON")) continue;
                var shaderName=source.shader.name;
                if(shaderName!="Universal Render Pipeline/Lit" && shaderName!="Standard" &&
                   shaderName!="Universal Render Pipeline/Simple Lit" &&
                   shaderName!="Universal Render Pipeline/Baked Lit" &&
                   !(mesh is MeshRenderer && (shaderName=="Unlit/Texture" || shaderName=="Unlit/Color")) &&
                   !Structure(mesh.transform)) continue;
                if(!cache)
                {
                    cache=root.GetComponent<BuildingToon>() ?? root.gameObject.AddComponent<BuildingToon>();
                }
                if(!cache.finishes.TryGetValue(source,out var styled))
                {
                    styled=new Material(shader){name=source.name+" (comic)"};
                    if(source.HasProperty("_BaseColor") || source.HasProperty("_Color")) styled.color=source.color;
                    if(source.HasProperty("_BaseMap") || source.HasProperty("_MainTex")) {
                        styled.mainTexture=source.mainTexture;
                        styled.mainTextureScale=source.mainTextureScale;
                        styled.mainTextureOffset=source.mainTextureOffset;
                    }
                    RockwellRoadside.Style(styled);
                    if(mesh is SkinnedMeshRenderer)
                    {
                        styled.SetFloat("_MinimumShade",.68f);
                        styled.SetFloat("_StrokeWidth",.004f);
                    }
                    cache.finishes.Add(source,styled);
                }
                slots[i]=styled;
                changed=true;
            }
            if(changed) mesh.sharedMaterials=slots;
        }
    }

    static bool Structure(Transform t)
    {
        for(;t;t=t.parent)
        {
            string n=t.name.ToLowerInvariant();
            if(n.Contains("building") || n.Contains("house") || n.Contains("cottage") ||
               n.Contains("workshop") || n.Contains("central station") || n.Contains("station assembly") ||
               n.Contains("warehouse") || n.Contains("factory") || n.Contains("diner")) return true;
        }
        return false;
    }

    void OnDestroy()
    {
        foreach(var material in finishes.Values) Destroy(material);
    }
}
