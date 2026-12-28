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
    public bool Available=>!Consumed && body && body.isKinematic && !Held && hull.enabled;
    bool tank, tree;

    public static ThrowableVehicle LiftTree(Transform wood, Bounds bounds)
    {
        // Use the same length axis as carried vehicles while the trunk starts upright.
        var root=new GameObject("Uprooted tree");
        root.transform.SetPositionAndRotation(bounds.center,Quaternion.Euler(-90,0,0));
        foreach(var collider in wood.GetComponentsInChildren<Collider>())collider.enabled=false;
        wood.SetParent(root.transform,true);
        var rigid=root.AddComponent<Rigidbody>();
        rigid.isKinematic=true;
        rigid.mass=120;
        var box=root.AddComponent<BoxCollider>();
        box.size=new Vector3(bounds.size.x*.65f,bounds.size.z*.65f,bounds.size.y);
        var item=root.AddComponent<ThrowableVehicle>();
        item.Bind(rigid,box);
        item.tree=true;
        return item;
    }
    int bites;
    Vector3 intactScale;
    readonly System.Collections.Generic.List<Renderer> removed=new();
    public bool Consumed {get; private set;}
    public int BitesLeft=>(tank?4:3)-bites;

    public void Bind(Rigidbody rigid,BoxCollider box,bool isTank=false)
    {
        body=rigid;
        hull=box;
        tank=isTank;
        intactScale=transform.localScale;
    }

    public bool Bite()
    {
        if(!Held || Consumed)return false;
        bites++;
        if(BitesLeft==0)
        {
            Held=false;
            Consumed=true;
            if(tank || tree)Destroy(gameObject);
            else gameObject.SetActive(false);
            return true;
        }

        // Remove fittings at the bitten end and crumple the remaining bodywork.
        Crumple(transform,hull.center,hull.size,BitesLeft/(tank?4f:3f),intactScale,removed);
        return false;
    }

    internal static void Crumple(Transform root,Vector3 centre,Vector3 size,float remaining,Vector3 original,
        System.Collections.Generic.List<Renderer> hidden=null)
    {
        float edge=centre.z+size.z*(remaining-.5f);
        foreach(var part in root.GetComponentsInChildren<Renderer>(true))
        {
            if(part.forceRenderingOff || part is ParticleSystemRenderer)continue;
            var bounds=part.localBounds;
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            for(int i=0;i<8;i++)
            {
                Vector3 corner=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z);
                float z=root.InverseTransformPoint(part.transform.TransformPoint(corner)).z;
                min=Mathf.Min(min,z);
                max=Mathf.Max(max,z);
            }
            if(min>edge || (max-min<size.z*.54f && (min+max)*.5f>edge))
            {
                hidden?.Add(part);
                part.forceRenderingOff=true;
            }
        }
        root.localScale=Vector3.Scale(original,new Vector3(.65f+.35f*remaining,.52f+.48f*remaining,remaining));
    }

    public void ResetBites()
    {
        if(bites>0)transform.localScale=intactScale;
        foreach(var part in removed)if(part)part.forceRenderingOff=false;
        removed.Clear();
        bites=0;
        Consumed=false;
    }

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
            (tank || tree))Destroy(gameObject);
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
