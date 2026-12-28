using UnityEngine;
using System.Collections.Generic;

// One combined crown mesh per stand. Only recently broken trees need bodies.
public sealed class RockwellForest : MonoBehaviour
{
    public Mesh crown;
    public Vector4[] trees;
    public RockwellPlayerRig player;
    static readonly Queue<GameObject> falling = new();
    readonly Dictionary<Vector2Int,List<int>> cells = new();
    bool[] broken;
    Mesh working;
    Vector3[] vertices;
    MeshFilter filter;
    Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x/6),Mathf.FloorToInt(p.z/6));

    void Awake()
    {
        filter=GetComponent<MeshFilter>();
        broken=new bool[trees.Length];
        for(int i=0;i<trees.Length;i++)
        {
            var key=Cell(trees[i]);
            if(!cells.TryGetValue(key,out var list)) cells[key]=list=new();
            list.Add(i);
        }
    }

    void FixedUpdate()
    {
        if(!player || !player.Giant || player.IsHogarth || player.IsCinematic || !player.Giant.activeInHierarchy)return;
        Strike(player.Giant.transform.position);
    }

    public void Strike(Vector3 world)
    {
        Vector3 p=transform.InverseTransformPoint(world);
        if (filter.sharedMesh.bounds.SqrDistance(p)>100f) return;
        var cell=Cell(p);
        bool changed=false;
        for(int x=-1;x<=1;x++)
        for(int z=-1;z<=1;z++)
        {
            if(!cells.TryGetValue(cell+new Vector2Int(x,z),out var list))continue;
            foreach(int i in list)
            {
                if(broken[i])continue;
                Vector3 away=(Vector3)trees[i]-p;
                if(away.y < -trees[i].w || away.y>3)continue;
                away.y=0;
                if(away.sqrMagnitude>2.25f)continue;
                RemoveTree(i);
                changed=true;
                Fall(trees[i],away.normalized);
            }
        }
        if(changed)working.vertices=vertices;
    }

    void RemoveTree(int i)
    {
        if(!working)
        {
            working=filter.mesh;
            vertices=working.vertices;
        }
        int count=crown.vertexCount;
        for(int v=0;v<count;v++)vertices[i*count+v]=trees[i];
        broken[i]=true;
    }

    public void ClosestTree(Transform actor,Vector3 shoulder,ref float range,
        ref RockwellForest stand,ref int index)
    {
        var local=transform.InverseTransformPoint(actor.position);
        if(filter.sharedMesh.bounds.SqrDistance(local)>range*range)return;
        var cell=Cell(local);
        for(int x=-2;x<=2;x++)
        for(int z=-2;z<=2;z++)
        {
            if(!cells.TryGetValue(cell+new Vector2Int(x,z),out var list))continue;
            foreach(int i in list)
            {
                if(broken[i])continue;
                var center=transform.TransformPoint(trees[i])+Vector3.up*(trees[i].w*.5f);
                if(!GiantVehicleThrow.InReach(actor,shoulder,center,null,ref range))continue;
                stand=this;
                index=i;
            }
        }
    }

    public ThrowableVehicle Uproot(int i)
    {
        if(broken[i])return null;
        var trunk=CreateTree(trees[i]);
        RemoveTree(i);
        working.vertices=vertices;
        return ThrowableVehicle.LiftTree(trunk.transform,trunk.GetComponent<MeshRenderer>().bounds);
    }

    GameObject CreateTree(Vector4 tree)
    {
        var top=new GameObject("Snapped pine",typeof(MeshFilter),typeof(MeshRenderer));
        top.transform.position=transform.TransformPoint(tree);
        top.transform.localScale=Vector3.one*tree.w;
        top.GetComponent<MeshFilter>().sharedMesh=crown;
        var bark=GetComponent<MeshRenderer>().sharedMaterials;
        top.GetComponent<MeshRenderer>().sharedMaterial=bark.Length>1 && RockwellCoastalScenery.SnowDepth(tree.x,tree.z)>0?bark[1]:bark[0];
        return top;
    }

    void Fall(Vector4 tree,Vector3 away)
    {
        while(falling.Count>0 && (!falling.Peek() || falling.Count>=20))
        {
            var old=falling.Dequeue();
            if(old)Destroy(old);
        }
        var top=CreateTree(tree);
        falling.Enqueue(top);
        var shape=top.AddComponent<CapsuleCollider>();
        shape.radius=.115f;
        shape.height=.94f;
        shape.center=Vector3.up*.47f;
        var body=top.AddComponent<Rigidbody>();
        body.mass=2;
        body.linearVelocity=away*3+Vector3.up*1.1f;
        body.angularVelocity=Vector3.Cross(Vector3.up,away)*2.8f;
        Destroy(top,3.5f);
    }

    void OnDestroy(){if(working)Destroy(working);}
}
