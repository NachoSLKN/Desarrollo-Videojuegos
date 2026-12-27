using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;

public static class StationCheck
{
    const string Report="Temp/StationCheck.txt";
    static double start;
    static string last;
    [MenuItem("Tools/NASCOR/Test station entry")]
    static void Check()
    {
        if(!Application.isPlaying || SceneManager.GetActiveScene().name!="SampleScene")return;
        var body=GameObject.Find("PC Player").GetComponent<CharacterController>();
        var circle=GameObject.Find("Circle");
        File.WriteAllText(Report,"Active cameras "+Camera.allCamerasCount+"; colliders "+Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Length+"\n");
        var gate=Object.FindObjectsByType<MetroBoarding>(FindObjectsSortMode.None).First(g=>g.left.name.StartsWith("PUERTA_2_"));
        File.AppendAllText(Report,"Passenger "+gate.rider.position+"; player "+body.transform.position+"\n");
        circle.SendMessage("Begin");
        body.Move(Vector3.forward*20);
        File.AppendAllText(Report,"Forward sweep "+body.transform.position+"\n");
        body.enabled=false;
        body.transform.position=circle.transform.position+Vector3.up*.015f;
        body.enabled=true;
        body.Move(Vector3.down*.001f);
        start=EditorApplication.timeSinceStartup;
        last="";
        EditorApplication.update-=Observe;
        EditorApplication.update+=Observe;
    }
    static void Observe()
    {
        if(!Application.isPlaying){EditorApplication.update-=Observe;return;}
        var anim=GameObject.Find("Pivote_Puerta_Conductor")?.GetComponent<Animator>();
        var state=anim?anim.GetCurrentAnimatorStateInfo(0):default;
        var info=SceneManager.GetActiveScene().name+" "+(state.IsName("Conductor_Abrir")?"opening":state.IsName("Conductor_Cerrar")?"closing":"idle")+" fade="+(GameObject.Find("Fade")!=null)+" cab="+(Object.FindFirstObjectByType<MetroCab>()!=null);
        if(info!=last){File.AppendAllText(Report,Time.time+" "+info+"\n");last=info;}
        if(info.EndsWith("cab=True")){
            EditorApplication.update-=Observe;
            var cab=Object.FindFirstObjectByType<MetroCab>();
            cab.SendMessage("Press","Teléfono");
            cab.SendMessage("Press","Teléfono");
            cab.SendMessage("Press","9");
            cab.SendMessage("Press","Aceptar");
            EditorApplication.update+=CheckRed;
        }
        if(EditorApplication.timeSinceStartup-start>90)EditorApplication.update-=Observe;
    }
    static void CheckRed(){
        var cab=Object.FindFirstObjectByType<MetroCab>();
        if(!cab || EditorApplication.timeSinceStartup-start>90){EditorApplication.update-=CheckRed;return;}
        if(cab.KeypadColor.r<.7f)return;
        EditorApplication.update-=CheckRed;
        File.AppendAllText(Report,"Red "+cab.KeypadColor+"\n");
        foreach(var key in new[]{"4","7","2","6","Aceptar"})cab.SendMessage("Press",key);
        EditorApplication.update+=CheckGreen;
    }
    static void CheckGreen(){
        var cab=Object.FindFirstObjectByType<MetroCab>();
        if(!cab || EditorApplication.timeSinceStartup-start>90){EditorApplication.update-=CheckGreen;return;}
        if(cab.KeypadColor.g<.5f)return;
        EditorApplication.update-=CheckGreen;
        File.AppendAllText(Report,"Green "+cab.KeypadColor+"\n");
    }
}

