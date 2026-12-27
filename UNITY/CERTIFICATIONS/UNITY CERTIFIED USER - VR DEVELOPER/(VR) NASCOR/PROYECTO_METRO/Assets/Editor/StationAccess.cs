using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;

public static class StationAccess
{
    [MenuItem("Tools/NASCOR/Station access")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.name != "SampleScene") return;
        var station = GameObject.Find("Metro");
        if (!station) throw new System.InvalidOperationException("Station mesh root missing");
        int count = 0;
        string[] solid = { "Pared", "TapaPared", "Pilar_LP", "BancoMadera", "Papelera", "SeparadorEscalera", "SujetaBarandilla", "ArcoSeparatorio" };
        foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.sharedMesh || !solid.Any(prefix => filter.name.StartsWith(prefix))) continue;
            if (!filter.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger))
            {
                var collider = Undo.AddComponent<MeshCollider>(filter.gameObject);
                collider.sharedMesh = filter.sharedMesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
            count++;
        }
        foreach(var gate in Object.FindObjectsByType<MetroBoarding>(FindObjectsSortMode.None))
        {
            if(!gate.left.name.StartsWith("PUERTA_2_")) continue;
            Undo.RecordObject(gate.rider,"Clear starting view");
            gate.rider.position=gate.PlatformStart();
            PrefabUtility.RecordPrefabInstancePropertyModifications(gate.rider);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Station save failed");
        Debug.Log("NASCOR station solid objects: "+count);
    }
}
