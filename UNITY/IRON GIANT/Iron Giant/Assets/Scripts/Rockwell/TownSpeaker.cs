using UnityEngine;
using System.Collections.Generic;

public sealed class TownSpeaker : MonoBehaviour
{
    internal static readonly List<TownSpeaker> All=new();
    public string id;
    public Transform door;
    public BoxCollider booth;
    public float next;
    CivilianRoutine routine;
    StreetSense sense;
    public static TownSpeaker Bind(Transform root,string name){
        var s=root.gameObject.AddComponent<TownSpeaker>();s.id=name;
        s.routine=root.GetComponent<CivilianRoutine>();s.sense=root.GetComponent<StreetSense>();
        return s;
    }
    void OnEnable(){if(!All.Contains(this))All.Add(this);}
    void OnDisable()=>All.Remove(this);
    public Vector3 Point=>booth?booth.bounds.center+Vector3.right*.46f:transform.position+Vector3.up*1.1f;
    public bool Available=>Time.time>=next && (!sense || (routine && routine.enabled && routine.State==CivilianRoutine.Phase.Browse && !sense.Suspended && !sense.Threat && !sense.Heard));
    public string Line=>id switch{
        "Annie"=>"Sit down a minute, honey. I saved you the last slice of pie.",
        "Mechanic"=>"A whole engine went missing. Whoever took it left the oil.",
        "Teacher"=>"Your science project is due Friday, Hogarth. It needs to fit through the door.",
        "Reporter"=>"Everybody heard that noise. Funny how nobody saw a thing.",
        "Schoolboy"=>"Race you to the corner! You have to give me a head start.",
        "Veteran"=>"I used to count ships from the headland. Never saw one walk ashore.",
        "Mustache"=>"I ordered two eggs. That fellow at the counter ordered twelve.",
        "Suspenders"=>"Watch the tide down by the pier. Those planks get mighty slick.",
        "Clerk"=>"We sold out of bolts again. Even the rusty ones.",
        "RedHat"=>"My hat blew clear across the harbor yesterday!",
        "Blonde"=>"I drew a picture of that big fellow. I had to tape two pages together.",
        "Glasses"=>"I checked twice. Those tracks are footprints.",
        "Waitress"=>"Two shakes and a cherry soda. Think you can carry the straws?",
        "Teen"=>"The jukebox ate my last nickel. Know any good tricks?",
        "Raincoat"=>"When the gulls head inland, I take my washing in.",
        "Detective"=>"Keep your eyes open, kid. Something bent that fence from the inside.",
        "Burgundy"=>"Can you hear the train from your house too?",
        "Lumberjack"=>"Those pines are fifty years old. Something stepped right over them.",
        _=>"Nice evening for a walk, isn't it?"
    };
}