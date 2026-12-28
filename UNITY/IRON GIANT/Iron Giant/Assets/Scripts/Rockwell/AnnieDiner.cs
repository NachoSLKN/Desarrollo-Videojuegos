using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public sealed class AnnieDiner : MonoBehaviour
{
    const string Diner = "AnniesDiner";
    public const string House = "HughesHome";
    string room;
    Transform home;
    public static bool AtHome => Inside && current.room==House;
    static AnnieDiner current;
    Transform entrance, exit;
    RockwellPlayerRig rig;
    RockwellDayNight cycle;
    bool loading;
    Vector3 outside;
    Quaternion facing;
    Vector2 angles;
    public static Transform Entrance => current ? current.entrance : null;
    public static bool Inside => current && current.exit;
    public static Vector3 RoomCenter => current.exit.parent.position;
    public static bool Busy => current && (current.loading || current.exit);

    // Unity preserves the instance fields on a script reload but clears static references.
    void OnEnable()
    {
        current = this;
        loading = false;
    }

    void OnDisable()
    {
        if (current == this) current = null;
    }

    public void Bind(Transform marker)
    {
        current = this;
        entrance = marker;
        var prefab=Resources.Load<GameObject>("HughesHouse");
        if(prefab)
        {
            var house=Instantiate(prefab,transform,true);
            house.name="Hughes House";
            home=house.transform.Find("Porch/Entrance");
        }
        rig = FindFirstObjectByType<RockwellPlayerRig>();
        cycle = FindFirstObjectByType<RockwellDayNight>();
    }

    Transform NearestDoor()
    {
        if(exit)return exit;
        if(!home || !rig || !rig.Hogarth)return entrance;
        var p=rig.Hogarth.transform.position;
        return !entrance || (home.position-p).sqrMagnitude<(entrance.position-p).sqrMagnitude?home:entrance;
    }

    public static bool DoorReady=>current && (current.loading || current.Near());
    bool Near()
    {
        var door = NearestDoor();
        return door && door.gameObject.activeInHierarchy && rig && rig.IsHogarth && !rig.IsCinematic &&
            !loading && Time.timeScale > 0 && !SceneTransition.IsLoading && (!cycle || !cycle.IsTransitioning) &&
            (rig.Hogarth.transform.position - door.position).sqrMagnitude < 3.24f;
    }

    public static bool Interact(HogarthMovement boy)
    {
        if (!current || !current.Near() || current.rig.Hogarth != boy.gameObject) return Busy;
        current.StartCoroutine(current.Cross(boy));
        return true;
    }

    IEnumerator Cross(HogarthMovement boy)
    {
        loading = true;
        try
        {
            if (exit)
            {
                exit = null;
                boy.PlaceAtDoor(outside, facing);
                Physics.SyncTransforms();
                rig.ChildOrbit.DoorAngles = angles;
                yield return SceneManager.UnloadSceneAsync(room);
                yield break;
            }
            var entry=NearestDoor();
            room=entry==home?House:Diner;
            if (!Application.CanStreamedLevelBeLoaded(room)) yield break;
            yield return SceneManager.LoadSceneAsync(room, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName(room);
            if (!scene.isLoaded) yield break;
            var root = scene.GetRootGameObjects()[0].transform;
            if (!boy || !NearAfterLoad(entry) || !root.Find("Exit"))
            {
                yield return SceneManager.UnloadSceneAsync(scene);
                yield break;
            }
            outside = boy.transform.position;
            facing = boy.transform.rotation;
            angles = rig.ChildOrbit.DoorAngles;
            root.position = new Vector3(outside.x,350,outside.z);
            exit = root.Find("Exit");
            if(room==Diner)root.gameObject.AddComponent<DinerGuests>().Populate();
            var annie=Resources.Load<GameObject>("MeshyCast/Annie");
            if(annie){
                var host=Instantiate(annie,root,false).transform;
                TownSpeaker.Bind(host,"Annie");
                host.localPosition=room==Diner?new Vector3(-3.17f,.005f,-.5f):new Vector3(-.32f,.02f,4.14f);
                host.localRotation=Quaternion.Euler(0,room==Diner?106:176,0);
            }
            var cc = boy.GetComponent<CharacterController>();
            float foot = boy.transform.TransformVector(cc.center - Vector3.up * cc.height * .5f).y;
            boy.PlaceAtDoor(root.position + new Vector3(0,.06f-foot,-3.3f), Quaternion.identity);
            rig.ChildOrbit.DoorAngles = new Vector2(0,9);
            Physics.SyncTransforms();
        }
        finally { loading = false; }
    }

    bool NearAfterLoad(Transform entry) => entry && rig && rig.IsHogarth &&
        Vector3.Distance(entry.position,rig.Hogarth.transform.position)<2.5f;

    void OnGUI()
    {
        if (Near()) GUI.Box(new Rect(Screen.width/2-115,Screen.height*.76f,230,32),
            exit ? "[E]   RETURN TO ROCKWELL" : NearestDoor()==home ? "[E]   ENTER HOGARTH'S HOUSE" : "[E]   ENTER ANNIE'S DINER");
    }
}
