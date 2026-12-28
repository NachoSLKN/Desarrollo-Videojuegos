using UnityEngine;
using System.IO;
using System;
using System.Collections;

public sealed class StoryArchive : MonoBehaviour
{
    public readonly struct Entry
    {
        public readonly string id,title,scene,description;
        public Entry(string key,string label,string location,string note)
        {id=key;title=label;scene=location;description=note;}
    }
    public static readonly Entry[] Entries = {
        new("atlantic","FALSE BEACON",SeaPrologue.Scene,"A fishing boat follows the wrong light."),
        new("window","HOGARTH?S WINDOW",SeaPrologue.Scene,"A light falls beyond the bedroom window."),
        new("pines","IN THE PINES",SeaPrologue.Scene,"Footsteps shake the forest floor."),
        new("arrival","INTO ROCKWELL",SeaPrologue.Scene,"Two friends arrive from the woods."),
        new("twilight","LAST LIGHT","Chapter02_Rockwell_3D","Night reaches the coast."),
        new("rooftop","A HELPING HAND","Chapter02_Rockwell_3D","A lift above Main Street."),
        new("accusation","THE ACCUSATION","Chapter02_Rockwell_3D","A witness calls in the army.")
    };
    public static string Replay {get;private set;}
    public static bool ReturnToShelf {get;private set;}
#if UNITY_EDITOR
    public static bool Testing;
#else
    public static bool Testing => false;
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){
        Replay=null;ReturnToShelf=false;
#if UNITY_EDITOR
        Testing=false;
#endif
    }
    static string Prefix=>Testing?"IG.test.final.":"IG.archive.v1.";
    public static string PathFor(string id)=>Path.Combine(Application.persistentDataPath,Prefix+id+".png");
    public static bool Open(Entry item)=>item.id is "window" or "accusation" || PlayerPrefs.GetInt(Prefix+"film."+item.id)==1;
    public static void Play(Entry item)
    {
        if(!Open(item)||Replay!=null)return;
        Replay=item.id;
        if(!((item.id is "atlantic" or "window")?SeaPrologue.Begin():(item.id=="pines" || item.id=="arrival")?ForestChapter.Begin():SceneTransition.TryLoad(item.scene)))Replay=null;
    }
    public static void Complete(string id)
    {
        if(Replay!=null){ExitReplay();return;}
        PlayerPrefs.SetInt(Prefix+"film."+id,1);
        PlayerPrefs.Save();
    }
    public static void ExitReplay()
    {
        if(Replay==null)return;
        ReturnToShelf=true;
        Replay=null;
        SceneTransition.TryLoad("ComicMenuPrototype");
    }
    public static bool TakeReturn(){bool value=ReturnToShelf;ReturnToShelf=false;return value;}
    public static int Stage(string id)=>File.Exists(PathFor(id))?Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"photo."+id,1),1,3):0;
    public static void Mark(string id,int value)
    {PlayerPrefs.SetInt(Prefix+"photo."+id,value);PlayerPrefs.Save();}
    public static float Zoom(string id)=>Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"zoom."+id,1),1,1.8f);
    public static void Edit(string id,float zoom){PlayerPrefs.SetFloat(Prefix+"zoom."+id,zoom);PlayerPrefs.Save();}
    public static Texture2D Read(string id)
    {
        if(Stage(id)<2)return null;
        var image=new Texture2D(2,2);
        try{
            if(new FileInfo(PathFor(id)).Length<12000000 && image.LoadImage(File.ReadAllBytes(PathFor(id)),true))return image;
        }catch(IOException e){Debug.LogWarning(e.Message);}
        Destroy(image);return null;
    }
    public static void Photograph(Camera source,string id)
    {
        if(!source || Replay!=null || Stage(id)>0)return;
        var task=new GameObject("Contact print").AddComponent<StoryArchive>();
        task.StartCoroutine(task.Expose(source,id));
    }
    IEnumerator Expose(Camera source,string id)
    {
        yield return null;
        if(!source || Replay!=null || Stage(id)>0){Destroy(gameObject);yield break;}
        var cam=gameObject.AddComponent<Camera>();
        cam.enabled=false;
        cam.CopyFrom(source);
        cam.enabled=false;
        transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
        var target=RenderTexture.GetTemporary(1280,720,24);
        var old=RenderTexture.active;
        var photo=new Texture2D(1280,720,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=target;
            cam.Render();
            RenderTexture.active=target;
            photo.ReadPixels(new Rect(0,0,1280,720),0,0,false);
            float min=1,max=0;
            for(int y=30;y<720;y+=60)for(int x=30;x<1280;x+=60){
                float light=photo.GetPixel(x,y).grayscale;
                min=Mathf.Min(light,min);max=Mathf.Max(light,max);
            }
            if(max-min>.025f){
                string path=PathFor(id),tmp=path+"."+Guid.NewGuid()+".tmp";
                File.WriteAllBytes(tmp,photo.EncodeToPNG());
                File.Move(tmp,path);
                Debug.Log("Photo saved "+path);
                if(!Testing)show=true;
            }
        }catch(Exception e){Debug.LogWarning("Exposure skipped "+e.Message);}
        finally{
            RenderTexture.active=old;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);
            Destroy(photo);Destroy(cam);Destroy(gameObject,1.4f);
        }
    }
    bool show;
    void OnGUI(){GUI.skin.font=ComicType.Shared.letters;if(show)GUI.Box(new Rect(Screen.width-205,30,175,34),"PHOTO  /  IN THE ALBUM");}
}
