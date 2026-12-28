using UnityEngine;

public sealed class AtlanticStorm : MonoBehaviour
{
    Mesh ocean,rain;
    Vector3[] points;
    Renderer coastWater;
    Material water,streak;
    Camera view;
    Vector3 center;
    float time;
    readonly Vector3[] drops=new Vector3[2700];
    readonly Vector3[] seed=new Vector3[900];
    readonly Color midnight=new Color(.074f,.112f,.165f);
    public float Wave(Vector3 p)=>.49f*Mathf.Sin(p.x*.62f+p.z*.34f-time*2.52f)
        +.23f*Mathf.Sin(p.z*1.27f-p.x*.47f-time*3.48f)+.09f*Mathf.Cos(p.x*2.6f+time*4.1f);

    public void Build(Camera cam,Vector3 start)
    {
        view=cam;
        view.clearFlags=CameraClearFlags.SolidColor;
        view.farClipPlane=125;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.029f;
        center=start;
        var old=GameObject.Find("Atlantic water");
        if(old){coastWater=old.GetComponent<Renderer>();coastWater.enabled=false;}
        water=CourseSea.Preset(false,true);
        ocean=new Mesh{name="Atlantic swells"};
        const int n=128;
        points=new Vector3[(n+1)*(n+1)];
        var tris=new int[n*n*6];
        int k=0;
        for(int z=0;z<=n;z++)
        for(int x=0;x<=n;x++)
        {
            int i=z*(n+1)+x;
            points[i]=new Vector3(x-n/2,0,z-n/2)*1.72f;
            if(x==n || z==n)continue;
            tris[k++]=i;tris[k++]=i+n+1;tris[k++]=i+1;
            tris[k++]=i+1;tris[k++]=i+n+1;tris[k++]=i+n+2;
        }
        ocean.MarkDynamic();
        ocean.vertices=points;ocean.triangles=tris;
        ocean.uv=System.Array.ConvertAll(points,p=>new Vector2(p.x,p.z)*.04f);
        ocean.RecalculateNormals();ocean.RecalculateTangents();
        ocean.bounds=new Bounds(Vector3.zero,new Vector3(222,5,222));
        rain=new Mesh{name="Wind-driven rain"};
        var rng=new System.Random(87);
        int[] order=new int[drops.Length];
        for(int i=0;i<order.Length;i++)order[i]=i;
        for(int i=0;i<seed.Length;i++)seed[i]=new Vector3((float)rng.NextDouble()*28-14,(float)rng.NextDouble()*20,(float)rng.NextDouble()*20+2);
        rain.vertices=drops;rain.triangles=order;
        streak=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        streak.SetFloat("_Cull",0);
        streak.color=new Color(.35f,.45f,.55f);
        Surface("Wind-driven rain",rain,streak,Vector3.zero);
        Surface("Storm waves",ocean,water,center);
    }

    void Surface(string title,Mesh mesh,Material material,Vector3 position)
    {
        var o=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
        o.transform.SetParent(transform,false);
        o.transform.position=position;
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=o.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        if(!SeaPrologue.Paused)time+=Time.deltaTime;
        float gust=.38f+.13f*Mathf.Sin(time*1.7f)+.05f*Mathf.Sin(time*3.1f);
        float lightning=Mathf.Pow(Mathf.Max(0,Mathf.Cos((time-1.6f)*.82f)),140);
        lightning=Mathf.Max(lightning,.52f*Mathf.Pow(Mathf.Max(0,Mathf.Cos((time-1.87f)*.82f)),550));
        view.backgroundColor=RenderSettings.fogColor=Color.Lerp(midnight,new Color(.36f,.42f,.52f),lightning);
        for(int i=0;i<points.Length;i++)points[i].y=Wave(center+points[i]);
        ocean.vertices=points;
        ocean.RecalculateNormals();
        for(int i=0;i<seed.Length;i++)
        {
            var p=seed[i];
            p.y=Mathf.Repeat(p.y-time*(19+i%7),20)-10;
            p.x+=p.y*gust;
            Vector3 a=view.transform.TransformPoint(p);
            drops[i*3]=a;
            drops[i*3+1]=a+(view.transform.right*gust+view.transform.up)*(.38f+.06f*(i%4));
            drops[i*3+2]=a+view.transform.right*.019f;
        }
        rain.vertices=drops;
        rain.bounds=new Bounds(view.transform.position,Vector3.one*80);
    }

    void OnDestroy(){if(coastWater)coastWater.enabled=true;Destroy(ocean);Destroy(rain);Destroy(water);Destroy(streak);}
}
