using UnityEngine;
using System.Collections.Generic;

// Three staggered rows along the far shoulder. Only present during the side-view chapter.
public sealed class RoadPines : MonoBehaviour
{
    readonly List<Vector3> vertices=new();
    readonly List<int> indices=new();
    readonly List<Color> colors=new();
    Mesh grove;
    Material bark;
    public void Plant(Vector3[] road)
    {
        var random=new System.Random(1957);
        float Pick(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        Color[] tones={new Color32(32,56,59,255),new Color32(56,81,78,255),new Color32(96,111,97,255)};
        for(int row=0;row<3;row++)
        for(int i=1;i<road.Length-4;i+=random.Next(2,5))
        {
            Vector3 axis=Vector3.ProjectOnPlane(road[i+1]-road[i-1],Vector3.up).normalized;
            Vector3 far=Quaternion.AngleAxis(-90,Vector3.up)*axis;
            Vector3 root=road[i]+far*(5.6f+row*4.2f+Pick(0,2.1f));
            float height=Pick(5.5f,11.5f)+row*2.7f;
            root.y-=1.1f;
            float radius=height*Pick(.13f,.23f);
            Color tint=tones[row]*Pick(.78f,1.22f);
            Cone(root,.19f,height*.90f,new Color32(54,44,40,255),i);
            for(int tier=0;tier<5;tier++)
            {
                float u=tier*.2f;
                Cone(root+Vector3.up*height*(.26f+.64f*u),radius*(1-.79f*u),
                    height*(.38f-.18f*u),tint*(.82f+tier*.08f),i+tier);
            }
            for(int j=0;j<3;j++)
                Cone(root+axis*Pick(-2,2)-far*.65f,Pick(.4f,1.4f),Pick(1.35f,2.5f),tint*1.25f,i+j);
        }
        grove=new Mesh {name="Central road forest",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        grove.SetVertices(vertices);grove.SetColors(colors);grove.SetTriangles(indices,0);grove.RecalculateNormals();
        vertices.Clear();indices.Clear();colors.Clear();
        bark=new Material(GiantAppearance.Shared.metal.shader);
        bark.SetFloat("_PineBands",1);
        bark.SetFloat("_StrokeWidth",.012f);
        bark.SetFloat("_SurfaceCull",2);
        gameObject.AddComponent<MeshFilter>().sharedMesh=grove;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=bark;
    }
    void Cone(Vector3 basePoint,float radius,float height,Color tint,int seed)
    {
        int start=vertices.Count;
        vertices.Add(basePoint+Vector3.up*height);
        colors.Add(tint*1.2f);
        for(int i=0;i<10;i++)
        {
            float a=seed+i*Mathf.PI/5;
            vertices.Add(basePoint+new Vector3(Mathf.Cos(a)*radius,i%2*height*.11f,Mathf.Sin(a)*radius));
            colors.Add(tint*(.76f+.16f*Mathf.Cos(a)+.11f*(i%2)));
            indices.Add(start);indices.Add(start+1+(i+1)%10);indices.Add(start+i+1);
        }
    }
    [Min(1)] public float debrisSeconds=12;
    [System.Serializable]
    sealed class Trunk
    {
        public Transform pivot,stump;
        public float at,age=-1;
        public Vector3 roll;
    }
    List<Trunk> trunks=new();
    readonly List<Mesh> stems=new();

    public void Foreground(Vector3[] path,float[] metres,Terrain terrain)
    {
        // Replace nearby static forest batches only for this chapter.
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if(r.name.StartsWith("West pines ") || r.name.StartsWith("Pines "))r.enabled=false;
        var rng=new System.Random(271);
        for(int i=14;i<path.Length-24;i+=rng.Next(12,21))
        {
            Vector3 axis=Vector3.ProjectOnPlane(path[i+1]-path[i-1],Vector3.up).normalized;
            Vector3 front=Quaternion.AngleAxis(90,Vector3.up)*axis;
            Vector3 root=path[i]+front*3.35f;
            root.y=terrain.SampleHeight(root)+terrain.transform.position.y;
            float h=2.8f+(float)rng.NextDouble()*2.2f;
            var tree=new GameObject("Breakable pine",typeof(MeshFilter),typeof(MeshRenderer));
            tree.transform.SetParent(transform,false);
            tree.transform.position=root+Vector3.up*.39f;
            Cone(Vector3.down*.14f,.22f,h,new Color32(62,41,34,255),i);
            for(int j=0;j<4;j++)Cone(Vector3.up*h*(.21f+j*.16f),h*(.27f-j*.045f),h*.39f,new Color32(26,52,49,255),i+j);
            var mesh=new Mesh{name="Foreground fir"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            vertices.Clear();colors.Clear();indices.Clear();
            tree.GetComponent<MeshFilter>().sharedMesh=mesh;
            tree.GetComponent<MeshRenderer>().sharedMaterial=bark;
            stems.Add(mesh);
            trunks.Add(new Trunk{pivot=tree.transform,at=metres[i],roll=Vector3.Cross(Vector3.up,front-axis*.7f).normalized});
        }
    }

    public void Pass(float boy,float giant,bool chase)
    {
        foreach(var tree in trunks)
        {
            float gap=Mathf.Abs(tree.at-boy);
            if(!tree.pivot)continue;
            if(!chase&&tree.age<0)
            {
                tree.pivot.gameObject.SetActive(gap>1.45f);
                continue;
            }
            if(tree.age<0 && Mathf.Abs(giant-tree.at)<=2.35f)Break(tree);
            if(tree.age>debrisSeconds)
            {
                var mesh=tree.pivot.GetComponent<MeshFilter>().sharedMesh;
                stems.Remove(mesh);Destroy(mesh);
                Destroy(tree.pivot.gameObject);tree.pivot=null;
                continue;
            }
            if(tree.age>=0)
            {
                tree.pivot.gameObject.SetActive(true);
                tree.age+=Time.deltaTime;
                float t=Mathf.Clamp01(tree.age/.62f);
                tree.pivot.localRotation=Quaternion.AngleAxis(93*t*t,tree.roll);
            }
            else tree.pivot.gameObject.SetActive(gap>1.65f);
        }
    }

    public void Impact(Vector3 foot)
    {
        foreach(var tree in trunks)
            if(tree.pivot && tree.age<0 && (tree.pivot.position-foot).sqrMagnitude<9)Break(tree);
    }

    void Break(Trunk tree)
    {
        tree.age=0;
        var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        o.name="Splintered stump";
        var collider=o.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        tree.stump=o.transform;
        tree.stump.SetParent(transform,false);
        tree.stump.position=tree.pivot.position-Vector3.up*.24f;
        tree.stump.localScale=new Vector3(.49f,.31f,.49f);
        o.GetComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("RockwellMoss");
        GroundTracks.Snap(tree.pivot.position);
        for(int i=0;i<5;i++)
        {
            var chip=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var box=chip.GetComponent<Collider>();box.enabled=false;Destroy(box);
            chip.transform.position=tree.pivot.position;
            chip.transform.localScale=new Vector3(.055f,.19f,.065f);
            chip.GetComponent<MeshRenderer>().sharedMaterial=o.GetComponent<MeshRenderer>().sharedMaterial;
            var body=chip.AddComponent<Rigidbody>();
            body.linearVelocity=new Vector3(Mathf.Sin(i*5)*2,2+i*.45f,Mathf.Cos(i*5));
            body.angularVelocity=tree.roll*11;
            Destroy(chip,.53f);
        }
    }

    public void ResetTrees()
    {
        // A retry restores visibility only. Broken stumps belong to the chapter.
        foreach(var tree in trunks)if(tree.pivot&&tree.age<0)tree.pivot.gameObject.SetActive(true);
    }

    void OnDestroy()
    {
        foreach(var mesh in stems)Destroy(mesh);
        if(grove)Destroy(grove);
        if(bark)Destroy(bark);
    }
}
