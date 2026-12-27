using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
public static class MetroSetup {
[MenuItem("Tools/NASCOR/Boarding")]
public static void Build(){
if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="SampleScene")return;
var rr=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
var suit=(SkinnedMeshRenderer)rr.First(r=>r.name=="genSuit_LOD0" && (r.transform.parent.name=="genSuit"||r.transform.parent.name=="genSuit_Beige"));
var src=suit.transform.parent;
var types=new[]{"Beige","Blue","Striped","DarkBlue"};
var paths=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Art/Characters/Passengers/genSuit"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
for(int i=0;i<4;i++){
var left=rr.First(r=>r.name=="PUERTA_"+(i+1)+"_IZQUIERDA");
var right=rr.First(r=>r.name=="PUERTA_"+(i+1)+"_DERECHA");
var gate=left.GetComponent<MetroBoarding>()??Undo.AddComponent<MetroBoarding>(left.gameObject);
var person=gate.rider?gate.rider:(i==0?src:Object.Instantiate(src,src.parent));
if(i>0 && !gate.rider) Undo.RegisterCreatedObjectUndo(person.gameObject,"Passenger");
person.name="genSuit_"+types[i];
person.position=new Vector3(-2.75f,.14f,(left.bounds.center.z+right.bounds.center.z)/2+1.35f);
var mp="Assets/Art/Characters/Passengers/Materials/Suit_"+types[i]+".mat";
var m=AssetDatabase.LoadAssetAtPath<Material>(mp);
if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(paths.First(p=>p.EndsWith("_"+types[i]+"_D.tif")));m.SetFloat("_Smoothness",.19f);AssetDatabase.CreateAsset(m,mp);}
foreach(var skin in person.GetComponentsInChildren<SkinnedMeshRenderer>(true)){skin.sharedMaterial=m;PrefabUtility.RecordPrefabInstancePropertyModifications(skin);}
foreach(var b in person.GetComponentsInChildren<Transform>()){
if(b.name=="genSuit_LeftArm"||b.name=="genSuit_RightArm"){
var arm=PrefabUtility.GetCorrespondingObjectFromSource(b);
if(arm)b.localRotation=arm.localRotation;
}}
gate.left=left;gate.right=right;gate.stagger=i*.83f;gate.rider=person;if(i==1||i==2)person.position=gate.PlatformStart();EditorUtility.SetDirty(gate);
PrefabUtility.RecordPrefabInstancePropertyModifications(person);
}
foreach(var r in rr){
var ms=r.sharedMaterials;bool dirty=false;
for(int j=0;j<ms.Length;j++){
var m=ms[j]; if(!m||m.mainTexture||!AssetDatabase.GetAssetPath(m).StartsWith("Assets/Art/Station/"))continue;
string key=m.name.Replace("EscaleraV1","Escalera").Replace("EscaleraV","Escalera").Replace("CableTexture","CablesTexture").Replace("CartelSalida_Izquierda","CartelSalida");
if(key.StartsWith("CartelInformativo"))key="CartelInformativo";
var tex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Station/textures/"+key+"_albedo.jpeg");if(!tex)continue;
var mp="Assets/Art/Station/Materials/Metro_"+m.name+".mat";
var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);
if(!mat){mat=new Material(m);mat.mainTexture=tex;mat.color=Color.white;AssetDatabase.CreateAsset(mat,mp);}
ms[j]=mat;dirty=true;
}
if(dirty){r.sharedMaterials=ms;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
}
AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(src.gameObject.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(src.gameObject.scene);

Debug.Log("NASCOR boarding saved");
}
}




