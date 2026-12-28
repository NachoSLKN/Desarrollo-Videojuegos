using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Draw footprints in the same UV space as the ridge, without rendering the town.
public sealed class SnowTracks : MonoBehaviour
{
    public RenderTexture courseTexture;
    static SnowTracks active;
    const int Capacity=256;
    struct Print { public Matrix4x4 pose; public float expires; }
    readonly Print[] prints=new Print[Capacity];
    readonly Dictionary<Transform,Vector3> last=new();
    int cursor;
    Material ground,stamp;
    RenderTexture map;
    CommandBuffer buffer;
    Mesh quad;
    bool dirty;
    float next;
    MaterialPropertyBlock block;

    Material original;
    void OnEnable()
    {
        var surface=GetComponent<Renderer>();
        original=surface.sharedMaterial;
        map=new RenderTexture(courseTexture.descriptor){name="Rockwell snow impressions",wrapMode=TextureWrapMode.Clamp};
        map.Create();
        ground=new Material(original);
        surface.sharedMaterial=ground;
        ground.SetTexture("_DeformationRenderTexture",map);
        ground.SetVector("_GrowDirection",Vector3.up);
        ground.SetFloat("_Height",.12f);
        stamp=new Material(Resources.Load<Shader>("SnowPrint"));
        block=new MaterialPropertyBlock();
        buffer=new CommandBuffer{name="Snow sole marks"};
        quad=new Mesh();
        quad.vertices=new[]{new Vector3(-1,-1),new Vector3(1,-1),new Vector3(1,1),new Vector3(-1,1)};
        quad.triangles=new[]{0,1,2,0,2,3};
        dirty=true;
        active=this;
    }

    public static void Step(Vector3 point,Vector3 forward,float radius)
    {
        if(!active)return;
        Vector3 p=point-active.transform.position;
        if(p.x< -494 || p.z>397.5f || RockwellCoastalScenery.SnowDepth(p.x,p.z)<=0)return;
        var center=new Vector3((p.x+494)/440,(p.z-108)/289.5f,0);
        var turn=Quaternion.Euler(0,0,-Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg);
        var pose=Matrix4x4.Translate(center)*Matrix4x4.Scale(new Vector3(1f/440,1f/289.5f,1))*Matrix4x4.Rotate(turn)*Matrix4x4.Scale(new Vector3(radius,radius*1.65f,1));
        active.prints[active.cursor]=new Print{pose=pose,expires=Time.time+25};
        active.cursor=(active.cursor+1)%Capacity;
        active.dirty=true;
    }

    public static void Walk(Transform actor,float radius)
    {
        if(!active || !actor)return;
        var p=actor.position;
        var q=p-active.transform.position;
        if(RockwellCoastalScenery.SnowDepth(q.x,q.z)<=0)return;
        if(active.last.TryGetValue(actor,out var old)&&(p-old).sqrMagnitude<radius*radius*5)return;
        var t=Terrain.activeTerrain;
        if(!t||Mathf.Abs(p.y-t.SampleHeight(p)-t.transform.position.y)>.75f)return;
        active.last[actor]=p;
        Step(p+actor.right*((active.cursor%2==0?1:-1)*radius*.65f),actor.forward,radius);
    }

    void LateUpdate()
    {
        if(!dirty||Time.time<next)return;
        next=Time.time+.1f;
        buffer.Clear();
        buffer.SetRenderTarget(map);
        buffer.ClearRenderTarget(false,true,Color.black);
        dirty=false;
        foreach(var print in prints)
        {
            float life=print.expires-Time.time;
            if(life<=0)continue;
            dirty=true;
            block.SetFloat("_Weight",Mathf.Clamp01(life/8));
            buffer.DrawMesh(quad,print.pose,stamp,0,0,block);
        }
        Graphics.ExecuteCommandBuffer(buffer);
    }
    void OnDisable()
    {
        if(active==this)active=null;
        if(TryGetComponent<Renderer>(out var surface) && surface.sharedMaterial==ground)surface.sharedMaterial=original;
        buffer?.Release();
        buffer=null;
        Destroy(map);Destroy(ground);Destroy(stamp);Destroy(quad);
    }
}
