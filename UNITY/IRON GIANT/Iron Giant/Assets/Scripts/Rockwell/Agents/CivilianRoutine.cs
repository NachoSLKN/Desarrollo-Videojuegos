using UnityEngine;

[RequireComponent(typeof(StreetMotor),typeof(StreetSense))]
public sealed class CivilianRoutine : MonoBehaviour
{
    public enum Phase { Visit, Browse, Observe, Alert, Flee, Shelter, Return, Investigate }
    [SerializeField] Phase state;
    public Phase State => state;
    StreetSense senses;
    StreetMotor motor;
    int index;
    float until, nextLook;
    StreetProfile owned;
    public void Own(StreetProfile route)=>owned=route;
    void OnDestroy(){if(owned)Destroy(owned);}
    void Start()
    {
        senses=GetComponent<StreetSense>();
        motor=GetComponent<StreetMotor>();
        Visit();
    }
    void Visit()
    {
        state=Phase.Visit;
        motor.Go(senses.profile.stops[index]);
    }
    void Update()
    {
        if(!senses.Sample()) return;
        var profile=senses.profile;
        bool danger=senses.Threat || (senses.Heard && profile.fear>=profile.curiosity)
            || (senses.Visible && profile.fear>.7f && senses.Distance<10);
        if(!danger && senses.WarningOnly && profile.curiosity>.6f && Time.time>=nextLook &&
           (state==Phase.Visit || state==Phase.Browse))
        {
            state=Phase.Investigate;
            until=Time.time+3f;
            nextLook=until+profile.memory;
            float dz=senses.Incident.z-transform.position.z;
            motor.Go(motor.LocalZ+Mathf.Sign(dz)*Mathf.Clamp(Mathf.Abs(dz)-5f,0f,4f),.75f);
        }
        if(danger && state!=Phase.Flee && state!=Phase.Shelter && state!=Phase.Alert)
        {
            state=Phase.Alert;
            motor.Face(senses.Visible?senses.Target.position:senses.Point);
            until=Time.time+profile.delay;
        }
        if(!danger && state==Phase.Browse && TownInteraction.SpeakingTo(transform)){
            until=Time.time+.75f;
            return;
        }
        switch(state)
        {
            case Phase.Investigate:
                if(!senses.Heard || Time.time>=until) state=Phase.Return;
                else if(motor.Arrived || motor.Blocked) motor.Face(senses.Incident);
                break;
            case Phase.Alert:
                if(Time.time>=until)
                {
                    state=Phase.Flee;
                    motor.Evade(senses.Visible?senses.Target.position:senses.Point);
                }
                break;
            case Phase.Flee:
                if(motor.Arrived || motor.Blocked)
                {
                    state=Phase.Shelter;
                    until=Time.time+2;
                    motor.Face(senses.Point);
                }
                break;
            case Phase.Shelter:
                if(!danger && Time.time>=until) state=Phase.Return;
                break;
            case Phase.Return:
                Visit();
                break;
            case Phase.Observe:
                if(!senses.Visible || Time.time>=until) state=Phase.Return;
                else motor.Face(senses.Target.position);
                break;
            case Phase.Browse:
                if(Time.time>=until)
                {
                    index=(index+1)%profile.stops.Length;
                    Visit();
                }
                break;
            case Phase.Visit:
                if(motor.Arrived || motor.Blocked)
                {
                    state=Phase.Browse;
                    motor.Face(transform.position+transform.right);
                    until=Time.time+3+profile.curiosity+Mathf.Abs(GetInstanceID()%5)*.49f;
                }
                else if(senses.Visible && profile.curiosity>.6f && Time.time>nextLook)
                {
                    state=Phase.Observe;
                    motor.Face(senses.Target.position);
                    until=Time.time+3;
                    nextLook=until+8;
                }
                break;
        }
    }
}
