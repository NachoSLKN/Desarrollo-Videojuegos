using UnityEngine;

// Position-based cloth. Coordinates are in the actor frame, not the rotating spine frame.
[RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class FlightCape : MonoBehaviour
{
    const int W=11, H=17, Count=W*H;
    const float Step=1f/60f;
    [Range(.85f,.995f)] public float damping=.965f;
    [Range(2,10)] public int passes=6;
    public float flightWind=27f;
    readonly Vector3[] now=new Vector3[Count], old=new Vector3[Count], vertices=new Vector3[Count];
    Transform actor;
    Animator animator;
    Mesh cloth;
    float accumulator;
    float hem, segment;
    Vector3 previous, velocity;
    Quaternion previousRotation;
    static readonly int Flying=Animator.StringToHash("IsFlying");

    Vector3 Pin(int x)
    {
        float u=2f*x/(W-1)-1;
        var shoulder=actor.InverseTransformPoint(transform.TransformPoint(new Vector3(.52f*u,.32f,-.41f)));
        // Drape the collar over the shoulder plates and let the cloth fall behind them.
        return shoulder+new Vector3(0,.27f-.08f*u*u,.15f+.05f*u*u);
    }

    void Awake()
    {
        var player=GetComponentInParent<IronGiantMovement>();
        actor=player ? player.transform : GetComponentInParent<CharacterOutfits>().transform;
        animator=actor.GetComponentInChildren<Animator>();
        hem=GiantAppearance.Geometry(actor).min.y+.15f;
        segment=Mathf.Clamp((Pin(W/2).y-hem)/(H-1),.13f,.16f);
        cloth=new Mesh {name="Mantle cloth"};
        cloth.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh=cloth;
        int[] faces=new int[(W-1)*(H-1)*6];
        int n=0;
        for(int y=0;y<H-1;y++)
        for(int x=0;x<W-1;x++)
        {
            int k=y*W+x;
            faces[n++]=k;faces[n++]=k+1;faces[n++]=k+W;
            faces[n++]=k+1;faces[n++]=k+W+1;faces[n++]=k+W;
        }
        cloth.vertices=vertices;
        cloth.triangles=faces;
    }

    void OnEnable() => ResetCloth();

    void ResetCloth()
    {
        accumulator=0;
        previous=actor.position;
        previousRotation=actor.rotation;
        velocity=Vector3.zero;
        for(int x=0;x<W;x++)
        {
            var top=Pin(x);
            for(int y=0;y<H;y++)
                now[y*W+x]=old[y*W+x]=top+new Vector3((x-5)*.003f,-segment,-.01f)*y;
        }
    }

    void Link(int a,int b,float length,float stiffness=1)
    {
        Vector3 delta=now[b]-now[a];
        float d=delta.magnitude;
        if(d<.00001f) return;
        var error=delta*((d-length)*stiffness/d);
        if(a<W) now[b]-=error;
        else { now[a]+=error*.5f; now[b]-=error*.5f; }
    }

    void Simulate(Vector3 force)
    {
        for(int k=W;k<Count;k++)
        {
            var current=now[k];
            now[k]+=(current-old[k])*damping+force*(Step*Step);
            old[k]=current;
        }
        for(int pass=0;pass<passes;pass++)
        for(int y=1;y<H;y++)
        {
            float width=.104f+.003f*y;
            for(int x=0;x<W;x++)
            {
                int k=y*W+x;
                Link(k-W,k,segment);
                if(x>0)
                {
                    Link(k-1,k,width);
                    float diagonal=Mathf.Sqrt(width*width+segment*segment);
                    Link(k-W-1,k,diagonal,.55f);
                    Link(k-W,k-1,diagonal,.55f);
                }
                if(y>1) Link(k-2*W,k,2*segment,.18f);
                if(x>1) Link(k-2,k,2*width,.12f);
                // One-sided body and foot clearance. No forces enter character physics.
                now[k].z=Mathf.Min(now[k].z,-.47f);
                now[k].y=Mathf.Clamp(now[k].y,hem,Mathf.Max(hem,now[x].y+.04f));
            }
        }
    }

    void LateUpdate()
    {
        float dt=Time.deltaTime;
        if(dt<=0) return;
        if((actor.position-previous).sqrMagnitude>9 || dt>.15f) ResetCloth();
        var speed=(actor.position-previous)/dt;
        var acceleration=Vector3.ClampMagnitude((speed-velocity)/dt,35);
        var turn=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(actor.rotation)*previousRotation,.38f);
        velocity=speed;
        previous=actor.position;
        previousRotation=actor.rotation;
        bool flying=animator && animator.runtimeAnimatorController && animator.GetBool(Flying);
        Vector3 force=actor.InverseTransformDirection(Physics.gravity-acceleration*.55f-speed*.42f);
        force.z-=flying?flightWind:1.55f;
        force.x+=Mathf.Sin(Time.time*3)*.65f;
        for(int x=0;x<W;x++) now[x]=old[x]=Pin(x);
        for(int k=W;k<Count;k++){now[k]=turn*now[k];old[k]=turn*old[k];}
        accumulator=Mathf.Min(accumulator+dt,Step*5);
        while(accumulator>=Step){Simulate(force);accumulator-=Step;}
        for(int i=0;i<Count;i++) vertices[i]=transform.InverseTransformPoint(actor.TransformPoint(now[i]));
        cloth.vertices=vertices;
        cloth.RecalculateNormals();
        cloth.RecalculateBounds();
    }

    void OnDestroy(){if(cloth) Destroy(cloth);}
}
