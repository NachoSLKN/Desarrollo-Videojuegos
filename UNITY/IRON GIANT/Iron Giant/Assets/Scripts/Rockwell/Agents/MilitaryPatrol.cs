using UnityEngine;

[RequireComponent(typeof(StreetMotor),typeof(StreetSense))]
public sealed class MilitaryPatrol : MonoBehaviour, IEyeBeamDamageReceiver
{
    public enum Phase { Patrol, Investigate, Pursue, Reposition, Engage, Retreat, Disabled, Suspicious, Alert }
    public Phase State => state;
    [SerializeField] Phase state;
    [SerializeField] float health, selectedScore;
    public LineRenderer pulse;
    StreetSense senses;
    StreetMotor motor;
    int index;
    float ready, lastHit=-100, endPulse, nextSignal, alertUntil;
    StreetProfile Profile => senses.profile;
    void Start()
    {
        senses=GetComponent<StreetSense>();
        motor=GetComponent<StreetMotor>();
        health=Profile.durability;
        Patrol();
    }

    void Patrol()
    {
        state=Phase.Patrol;
        motor.Go(Profile.stops[index]);
    }

    void Update()
    {
        if(pulse.enabled && Time.time>=endPulse) pulse.enabled=false;
        if(state==Phase.Disabled || !senses.Sample()) return;
        selectedScore=0;
        if(senses.Visible && (senses.Threat || senses.Remembered))
        {
            if(state==Phase.Patrol || state==Phase.Investigate || state==Phase.Suspicious)
            {
                state=Phase.Alert;
                alertUntil=Time.time+Profile.delay;
            }
            if(state==Phase.Alert && Time.time<alertUntil)
            {
                motor.Face(senses.Target.position);
                return;
            }
            Decide();
            return;
        }
        if(senses.Remembered || senses.Heard)
        {
            if(state==Phase.Patrol && senses.WarningOnly)
            {
                state=Phase.Suspicious;
                alertUntil=Time.time+Profile.delay;
            }
            if(state==Phase.Suspicious && Time.time<alertUntil)
            {
                motor.Face(senses.Point);
                return;
            }
            state=Phase.Investigate;
            motor.Go(motor.LocalZ+senses.Point.z-transform.position.z);
            if(motor.Arrived || motor.Blocked) motor.Face(senses.Point);
            return;
        }
        if(state!=Phase.Patrol) Patrol();
        else if(motor.Arrived || motor.Blocked)
        {
            index=(index+1)%Profile.stops.Length;
            Patrol();
        }
    }

    void Decide()
    {
        float normalized=senses.Distance/Mathf.Max(1,Profile.range);
        float ideal=Profile.preferredRange;
        bool hit=Time.time-lastHit<1.6f;
        bool low=health<=Profile.durability*Profile.retreatAt;
        selectedScore=-1;
        void Consider(Phase action,float score)
        {
            if(score>selectedScore){state=action;selectedScore=score;}
        }
        Consider(Phase.Pursue,normalized>1?.84f:.15f);
        Consider(Phase.Reposition,motor.Blocked || normalized<ideal*.48f?.92f:.12f);
        Consider(Phase.Engage,normalized<=1?.85f-.25f*Mathf.Abs(normalized-ideal):0);
        Consider(Phase.Retreat,low?1:hit && normalized<ideal?.95f:0);
        var point=senses.Target.position;
        float dz=point.z-transform.position.z;
        switch(state)
        {
            case Phase.Retreat: motor.Evade(point);break;
            case Phase.Pursue: motor.Go(motor.LocalZ+dz,1.35f);break;
            case Phase.Reposition: motor.Go(motor.LocalZ-Mathf.Sign(dz)*3,1.25f);break;
            case Phase.Engage:
                motor.Face(point);
                if(Time.time<ready || !senses.ClearTo(senses.Target)) return;
                ready=Time.time+Profile.cooldown;
                pulse.SetPosition(0,transform.position+Vector3.up*1.35f);
                pulse.SetPosition(1,point+Vector3.up*1.25f);
                pulse.enabled=true;
                endPulse=Time.time+.12f;
                senses.Health.TakeDamage(Profile.impact);
                StreetSignals.Emit(this,StreetSignals.Kind.Shot,transform.position);
                break;
        }
    }

    public void TakeBeamDamage(float damage,Vector3 hitPoint,Vector3 beamDirection)
    {
        if(!senses || damage<=0 || state==Phase.Disabled) return;
        health=Mathf.Max(0,health-damage);
        lastHit=Time.time;
        if(Time.time>=nextSignal)
        {
            nextSignal=Time.time+.75f;
            StreetSignals.Emit(this,StreetSignals.Kind.Hit,transform.position);
        }
        if(health>0) return;
        state=Phase.Disabled;
        motor.Face(transform.position);
        pulse.enabled=false;
        GetComponent<Collider>().enabled=false;
        GetComponent<LockOnTarget>().enabled=false;
        senses.enabled=false;
        transform.rotation*=Quaternion.Euler(0,0,85);
    }
}
