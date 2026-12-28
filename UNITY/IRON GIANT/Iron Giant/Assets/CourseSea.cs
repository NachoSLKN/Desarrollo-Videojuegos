using UnityEngine;

// The same course graph samples scene depth and scrolling foam on all three grids.
public sealed class CourseSea : MonoBehaviour
{
    public static Material Preset(bool lake,bool storm)
    {
        var m=new Material(Resources.Load<Material>("CourseWater"));
        m.SetFloat("_DepthFade",lake?3:7);
        m.SetFloat("_RefractionStrength",.018f);
        m.SetFloat("_Smoothnes",.12f);
        m.SetFloat("_NormalStrength",storm?.42f:.12f);
        m.SetFloat("_WaveAmplitude",storm?0:lake?.025f:.09f);
        m.SetFloat("_WaveSpeed",lake?.09f:.32f);
        m.SetFloat("_FoamDepth",lake?.33f:1.24f);
        m.SetVector("_FoamSpeed",Vector4.one*(lake?.032f:.19f));
        m.SetColor("_DeepColor",storm?new Color(.035f,.07f,.13f,.98f):new Color(.09f,.19f,.25f,.96f));
        m.SetColor("_ShallowColor",storm?new Color(.19f,.29f,.37f,.94f):lake?new Color(.42f,.63f,.56f,.76f):new Color(.57f,.78f,.79f,.84f));
        m.SetColor("_FoamColor",storm?new Color(.53f,.62f,.69f):Color.white);
        if (lake)
        {
            m.SetColor("_DeepColor",new Color(.018f,.105f,.205f,.98f));
            m.SetColor("_ShallowColor",new Color(.075f,.69f,.72f,.91f));
            m.SetColor("_FoamColor",new Color(.92f,1f,.91f,1));
            m.SetFloat("_FoamDepth",.84f);
            m.SetFloat("_FoamCutoff",1.14f);
            m.SetFloat("_DepthFade",1.8f);
            m.SetFloat("_NormalStrength",.065f);
            m.SetFloat("_WaveAmplitude",.048f);
            m.SetFloat("_WaveSpeed",.16f);
            m.SetFloat("_RefractionStrength",.006f);
            m.SetFloat("_Smoothnes",.055f);
        }
        return m;
    }

    public static Mesh Grid(float width,float depth,int cols,int rows)
    {
        var p=new Vector3[(cols+1)*(rows+1)];
        var t=new int[cols*rows*6];
        int k=0;
        for(int z=0;z<=rows;z++)
        for(int x=0;x<=cols;x++)
        {
            int i=z*(cols+1)+x;
            p[i]=new Vector3(width*((float)x/cols-.5f),0,depth*((float)z/rows-.5f));
            if(x==cols||z==rows)continue;
            t[k++]=i;t[k++]=i+cols+1;t[k++]=i+1;
            t[k++]=i+1;t[k++]=i+cols+1;t[k++]=i+cols+2;
        }
        var mesh=new Mesh{name="Course water grid",vertices=p,triangles=t};
        mesh.uv=System.Array.ConvertAll(p,v=>new Vector2(v.x,v.z)*.04f);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        return mesh;
    }

    LineRenderer[] surf;
    Material ink,foam;
    Vector3 origin;
    Renderer sea;
    public void Breakers(Vector3 level)
    {
        origin=level;
        sea=GetComponent<Renderer>();
        surf=new LineRenderer[4];
        ink=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.065f,.09f,.12f),renderQueue=3010};
        ink.SetFloat("_Cull",0);
        foam=new Material(ink){color=new Color(1,.97f,.88f),renderQueue=3011};
        for(int i=0;i<surf.Length;i++)
        {
            var line=surf[i]=new GameObject("Surf").AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.transform.rotation=Quaternion.LookRotation(Vector3.up);
            line.alignment=LineAlignment.TransformZ;
            line.positionCount=321;
            line.textureMode=LineTextureMode.Tile;
            line.sharedMaterial=i%2==0?ink:foam;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void LateUpdate()
    {
        for(int i=0;i<surf.Length;i++)
        {
            var line=surf[i];
            line.enabled=sea.enabled;
            if(!sea.enabled)continue;
            float t=Mathf.Repeat(Time.time*.21f+i/2*.5f,1);
            line.widthMultiplier=(i%2==0?.52f:.39f)*Mathf.Sin(t*Mathf.PI);
            for(int j=0;j<321;j++)
            {
                float z=(j-160)*.65f;
                float x=RockwellCoastalScenery.Shore(z)+Mathf.Lerp(6,1.63f,t)+.25f*Mathf.Sin(z*.94f+Time.time*2);
                line.SetPosition(j,origin+new Vector3(x,.107f+i%2*.01f,z));
            }
        }
    }
    void OnDestroy(){Destroy(ink);Destroy(foam);}
}
