using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
public static class MeshyCastImport {
 static void Fit(GameObject go,string n){
    float h=n=="Annie"?1.68f:n=="Dean"?1.87f:n=="RadioOperator"?1.69f:1.9f;
    var scale=go.transform.localScale;
    if(!go.TryGetComponent<CapsuleCollider>(out var c))c=go.AddComponent<CapsuleCollider>();
    c.direction=1;c.isTrigger=false;c.height=h/scale.y;
    c.center=Vector3.up*c.height*.5f;
    c.radius=(n=="Rogard"?.34f:n=="Kent"?.31f:.26f)/Mathf.Max(scale.x,scale.z);
    if(!go.TryGetComponent<Rigidbody>(out var body))body=go.AddComponent<Rigidbody>();
    body.isKinematic=true;body.useGravity=false;
    body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
 }
 public static string FitPhysics(){
    if(EditorApplication.isPlayingOrWillChangePlaymode)return "Exit Play first";
    foreach(string n in new[]{"Annie","Dean","Kent","Rogard","RadioOperator"}){
        string path="Assets/Resources/MeshyCast/"+n+".prefab";
        using(var scope=new PrefabUtility.EditPrefabContentsScope(path))Fit(scope.prefabContentsRoot,n);
    }
    return "Fitted five prefabs";
 }
 public static string Build()=>BuildCast(new[]{"Annie","Dean","Kent","Rogard","RadioOperator"});
 public static string Book()=>BuildCast(new[]{"BookGiant"});
 static string BuildCast(string[] names){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return "Exit Play first";
  string result="";
  foreach(string n in names){
   string d="Assets/Art/MeshyCast/"+n+"/";
   var clips=new System.Collections.Generic.List<AnimationClip>();
   foreach(string action in new[]{"Idle","Walk","Run"}){
    string path=d+action+".fbx";
    var imp=(ModelImporter)AssetImporter.GetAtPath(path);
    if(imp.animationType!=ModelImporterAnimationType.Human || imp.clipAnimations.Length==0){
    imp.animationType=ModelImporterAnimationType.Human;
    imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
    imp.importAnimation=true;
    imp.SaveAndReimport();
    var items=imp.defaultClipAnimations;
    foreach(var item in items){item.loopTime=true;item.lockRootPositionXZ=true;item.lockRootHeightY=true;item.lockRootRotation=true;}
    imp.clipAnimations=items;
    imp.SaveAndReimport();
    }
    var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__") && c.length>0);
    if(!clip||!clip.humanMotion)return result+n+action+" invalid clip";
    clips.Add(clip);
   }
   var scene=EditorSceneManager.NewPreviewScene();
   try{
    var model=AssetDatabase.LoadAssetAtPath<GameObject>(d+"Idle.fbx");
    var go=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
    PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
    go.name=n;
    var animator=go.GetComponent<Animator>();
    if(!animator || !animator.isHuman)return result+n+" invalid Avatar";
    animator.applyRootMotion=false;
    var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();
    var mat=AssetDatabase.LoadAssetAtPath<Material>(d+n+".mat");
    if(!mat){mat=new Material(Shader.Find("TheVayuputra/ToonShader"));AssetDatabase.CreateAsset(mat,d+n+".mat");}
    mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(d+(n=="BookGiant"?"Color.jpg":"Color.png"));
    if(!mat.mainTexture)return result+n+" missing texture";
    mat.shader=Shader.Find("TheVayuputra/ToonShader");
    mat.color=Color.white;
    mat.SetFloat("_MinimumShade",.56f);
    mat.SetFloat("_ScenePointLighting",1);
    mat.SetFloat("_StrokeWidth",.0028f);
    mat.SetColor("_EdgeColor",Color.black);
    mat.SetColor("_GlossTint",Color.black);
    EditorUtility.SetDirty(mat);
    foreach(var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>())sk.sharedMaterials=sk.sharedMaterials.Select(x=>mat).ToArray();
    var ctl=AssetDatabase.LoadAssetAtPath<AnimatorController>(d+n+".controller");
    if(!ctl){
     ctl=AnimatorController.CreateAnimatorControllerAtPath(d+n+".controller");
     var state=ctl.CreateBlendTreeInController("Movement",out var tree);
     tree.blendParameter="Speed";
     tree.useAutomaticThresholds=false;
     for(int i=0;i<3;i++)tree.AddChild(clips[i],i*.5f);
     ctl.layers[0].stateMachine.defaultState=state;
    }
    if(!ctl.parameters.Any(x=>x.name=="Speed"))ctl.AddParameter("Speed",AnimatorControllerParameterType.Float);
    animator.runtimeAnimatorController=ctl;
    var mesh=new Mesh();
    skin.BakeMesh(mesh,true);
    float h=mesh.bounds.size.y;
    if(h<=0)return result+"invalid mesh";
    go.transform.localScale*=(n=="Annie"?1.68f:n=="Dean"?1.87f:n=="RadioOperator"?1.69f:1.9f)/h;
    if(n!="BookGiant")Fit(go,n);
    var prefab=PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/MeshyCast/"+n+".prefab");
    if(!prefab)return result+"save failed";
    result+=n+" "+skin.bones.Length+" bones height "+h+" clips ";
    foreach(var c in clips){
     var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
     c.SampleAnimation(go,0);var start=hand.position;
     c.SampleAnimation(go,c.length*.33f);
     result+=Vector3.Distance(start,hand.position).ToString("F4")+" ";
    }
    Object.DestroyImmediate(mesh);
   }finally{EditorSceneManager.ClosePreviewScene(scene);}
  }
  AssetDatabase.SaveAssets();
  return result;
 }
}