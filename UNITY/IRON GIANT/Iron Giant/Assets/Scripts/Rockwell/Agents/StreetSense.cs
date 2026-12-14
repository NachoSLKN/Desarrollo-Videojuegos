using UnityEngine;
using static StreetSignals;

public sealed class StreetSense : MonoBehaviour
{
    public StreetProfile profile;
    public bool military;
    [SerializeField] Transform visibleTarget;
    [SerializeField] Vector3 lastSeen, incident;
    [SerializeField] bool visible, movingThreat;
    [SerializeField] string lastPush;
    [SerializeField] float distance;
    [SerializeField] bool debugView;
    float seenUntil, heardUntil, dangerUntil, nextScan, nextReport;
    RockwellPlayerRig rig;
    RockwellReassembly recovery;

    public bool Visible => visible;
    public bool Threat => movingThreat || Time.time<dangerUntil;
    public bool Remembered => Time.time<seenUntil;
    public bool Heard => Time.time<heardUntil;
    public Vector3 Incident => incident;
    public bool WarningOnly => Heard && !Threat;
    public Vector3 Point => Remembered ? lastSeen : incident;
    public float Distance => distance;
    public Transform Target => visibleTarget;
    public RockwellReassembly Health => recovery;
    public bool Suspended => !rig || rig.IsCinematic || !recovery || recovery.BlocksWorldReset;
    public void Bind(RockwellPlayerRig player,RockwellReassembly health)
    {
        rig=player;
        recovery=health;
        nextScan=Time.time+Random.value*profile.interval;
    }

    void OnEnable() => Raised+=Hear;
    void OnDisable() => Raised-=Hear;

    void Hear(Component source,Kind kind,Vector3 point)
    {
        if(!source || source.gameObject.scene!=gameObject.scene || !profile || Suspended) return;
        bool report=kind==Kind.Report || kind==Kind.Witness;
        if(source==this || (report && (source.transform.position-transform.position).sqrMagnitude>profile.hearing*profile.hearing)) return;
        if(!report && (point-transform.position).sqrMagnitude>profile.hearing*profile.hearing) return;
        // A relayed warning must not overwrite a more recent, direct observation.
        if(report && Time.time<dangerUntil) return;
        incident=point;
        lastPush=kind+" / "+source.name;
        heardUntil=Time.time+profile.memory;
        if(kind!=Kind.Report && kind!=Kind.Witness)
        {
            dangerUntil=heardUntil;
            if(!military && Time.time>=nextReport)
            {
                nextReport=Time.time+4;
                Emit(this,Kind.Witness,point);
            }
        }
        nextScan=Time.time;
    }

    public bool Sample()
    {
        if(Suspended || Time.timeScale<=0 || Time.time<nextScan) return false;
        nextScan=Time.time+profile.interval;
        var giant=rig.Giant;
        visible=false;
        visibleTarget=null;
        movingThreat=false;
        distance=float.PositiveInfinity;
        if(!giant || !giant.activeInHierarchy) return true;
        Vector3 delta=giant.transform.position-transform.position;
        if(delta.sqrMagnitude>profile.sight*profile.sight) return true;
        if(Vector3.Angle(transform.forward,Vector3.ProjectOnPlane(delta,Vector3.up))>profile.field*.5f) return true;
        if(!ClearTo(giant.transform)) return true;
        visible=true;
        visibleTarget=giant.transform;
        distance=delta.magnitude;
        lastSeen=visibleTarget.position;
        movingThreat=rig.IsWar;
        if(Threat || military && Remembered)
        {
            seenUntil=Time.time+profile.memory;
            if(military && Time.time>=nextReport)
            {
                nextReport=Time.time+4;
                Emit(this,Kind.Report,lastSeen);
            }
        }
        return true;
    }

    public bool ClearTo(Transform target)
    {
        var eye=transform.position+Vector3.up*1.35f;
        return !Physics.Linecast(eye,target.position+Vector3.up*1.25f,out var hit,profile.layers,QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(target);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if(!debugView || !profile) return;
        Gizmos.color=visible?Color.red:Color.cyan;
        Gizmos.DrawWireSphere(transform.position,profile.sight);
        Gizmos.color=Color.yellow;
        Gizmos.DrawWireSphere(transform.position,profile.hearing);
        if(Heard) Gizmos.DrawLine(transform.position,incident);
        if(military)
        {
            Gizmos.color=Color.red;
            Gizmos.DrawWireSphere(transform.position,profile.range);
        }
        string state=TryGetComponent<MilitaryPatrol>(out var patrol) ? patrol.State.ToString() :
            TryGetComponent<CivilianRoutine>(out var civilian) ? civilian.State.ToString() : "";
        UnityEditor.Handles.Label(transform.position+Vector3.up*2.15f, name+" · "+state);
        foreach(int sign in new[]{-1,1})
            Gizmos.DrawRay(transform.position,Quaternion.Euler(0,sign*profile.field*.5f,0)*transform.forward*profile.sight);
        Gizmos.DrawWireSphere(lastSeen,.45f);
        if(visibleTarget) Gizmos.DrawLine(transform.position,visibleTarget.position);
    }
#endif
}
