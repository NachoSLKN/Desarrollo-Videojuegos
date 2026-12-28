using UnityEngine;
using UnityEngine.InputSystem;

public class JunkyardEntrance : MonoBehaviour
{
    [SerializeField] string junkyardSceneName = "DeanJunkyard";
    RockwellPlayerRig rig;
    Transform dean;
    RockwellReassembly recovery;
    bool nearby, talking, isLoading;

    void Start()
    {
        if(TryGetComponent<Collider>(out var oldGate)) oldGate.enabled=false;
        dean=transform.parent.Find("Dean");
        rig=FindFirstObjectByType<RockwellPlayerRig>();
        recovery=FindFirstObjectByType<RockwellReassembly>();
    }

    bool CanTalk()
    {
        if(!dean || !dean.gameObject.activeInHierarchy || !rig || rig.IsCinematic ||
           isLoading || SceneTransition.IsLoading || Time.timeScale<=0 || SeaPrologue.Active ||
           ForestChapter.Active || AnnieDiner.Busy || AnnieDiner.Inside || StoryArchive.Replay!=null ||
           (recovery && recovery.BlocksWorldReset)) return false;
        var player=rig.IsHogarth?rig.Hogarth:rig.Giant;
        if(!player || !player.activeInHierarchy || !(rig.IsHogarth?
            player.GetComponent<HogarthMovement>().HasControl:player.GetComponent<IronGiantMovement>().HasControl))return false;
        Vector3 delta=player.transform.position-dean.position;
        float range=rig.IsHogarth?3.3f:10f;
        return Mathf.Abs(delta.y)<range && delta.x*delta.x+delta.z*delta.z<=range*range;
    }

    void Update()
    {
        nearby=CanTalk();
        if(!nearby){talking=false;return;}
        var k=Keyboard.current;
        var pad=Gamepad.current;
        if(talking && (k?.nKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true))
        {talking=false;return;}
        if(k?.jKey.wasPressedThisFrame!=true && pad?.dpad.right.wasPressedThisFrame!=true)return;
        if(!talking){talking=true;return;}
        talking=false;
        if(!Application.CanStreamedLevelBeLoaded(junkyardSceneName)){
            Debug.LogError("Missing scene "+junkyardSceneName,this);return;
        }
        DeanShopUI.RecordEntrance();
        isLoading=SceneTransition.TryLoad(junkyardSceneName);
    }

    void OnGUI()
    {
        if(!nearby || isLoading || Time.timeScale<=0)return;
        float width=Mathf.Min(Screen.width-16,560);
        var style=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/48,13,22)};
        GUI.Box(new Rect((Screen.width-width)/2,Screen.height*.75f,width,76),
            talking?"Dean: Want to come into the workshop?\n[J / D-pad right] Enter     [N / D-pad left] Stay outside":
            "[J / D-pad right] Talk to Dean",style);
    }
}
