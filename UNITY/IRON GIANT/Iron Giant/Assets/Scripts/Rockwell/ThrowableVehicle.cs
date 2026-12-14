using UnityEngine;

public sealed class ThrowableVehicle : MonoBehaviour
{
    Rigidbody body;
    BoxCollider hull;
    Collider owner;
    bool launched;
    public bool Held {get; private set;}
    public float RecycleAt {get; private set;}
    public Vector3 Center=>hull.bounds.center;
    public bool Available=>body && body.isKinematic && !Held && hull.enabled;
    public void Bind(Rigidbody rigid,BoxCollider box){body=rigid;hull=box;}

    public void Grab(Collider actor)
    {
        Held=true;
        owner=actor;
        hull.enabled=false;
        body.interpolation=RigidbodyInterpolation.None;
    }
    public void Follow(Vector3 center,Quaternion rotation)
    {
        transform.rotation=rotation;
        transform.position+=center-transform.TransformPoint(hull.center);
    }
    public void Release(Vector3 velocity,bool thrown)
    {
        Held=false;
        hull.enabled=true;
        if(owner)Physics.IgnoreCollision(hull,owner,true);
        body.position=transform.position;
        body.rotation=transform.rotation;
        body.isKinematic=false;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity=velocity;
        body.angularVelocity=thrown?new Vector3(1.7f,2.4f,.8f):Vector3.zero;
        launched=thrown;
        RecycleAt=Time.time+(thrown?12:4);
    }
    void Update()
    {
        if(!Held && body && !body.isKinematic && RecycleAt>0 && Time.time>=RecycleAt &&
            !TryGetComponent<FracturableTarget>(out _) && name.StartsWith("Rockwell tank"))Destroy(gameObject);
    }
    void OnCollisionEnter(Collision hit)
    {
        if(!launched || hit.relativeVelocity.sqrMagnitude<64)return;
        launched=false;
        var point=hit.contactCount>0?hit.GetContact(0).point:transform.position;
        var direction=-hit.relativeVelocity.normalized;
        var other=hit.collider.GetComponentInParent<FracturableTarget>();
        if(other)other.TakeBeamDamage(150,point,direction);
        if(TryGetComponent<FracturableTarget>(out var damage))damage.TakeBeamDamage(10000,point,direction);
        else
        {
            StreetSignals.Emit(this,StreetSignals.Kind.Blast,point);
            if(TryGetComponent<FractureBurn>(out var burn))
            {
                burn.Ignite();
                gameObject.SetActive(false);
                Destroy(gameObject,burn.burnSeconds+3);
            }
        }
    }
    void OnDisable()
    {
        if(owner && hull)Physics.IgnoreCollision(hull,owner,false);
        owner=null;
        launched=Held=false;
        RecycleAt=0;
        if(hull)hull.enabled=true;
    }
}
