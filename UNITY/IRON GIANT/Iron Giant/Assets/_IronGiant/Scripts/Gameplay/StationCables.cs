using UnityEngine;

public sealed class StationCables : MonoBehaviour
{
    const int Samples=110;
    readonly LineRenderer[] lines=new LineRenderer[3];
    readonly Vector3[][] points=new Vector3[3][];
    Transform chest;
    Vector3 terminal;
    float height,drop=-1;
    Material insulation,current;
    LineRenderer[] pulses;

    public void Bind(Animator animator,Vector3 socket,float scale)
    {
        height=scale;
        terminal=socket;
        chest=animator.isHuman?animator.GetBoneTransform(HumanBodyBones.Chest):null;
        insulation=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        current=new Material(insulation){color=new Color(.64f,.91f,1)};
        pulses=new LineRenderer[lines.Length];
        insulation.color=new Color(.054f,.047f,.066f);
        for(int i=0;i<lines.Length;i++)
        {
            var cable=new GameObject("Downed power cable").AddComponent<LineRenderer>();
            cable.transform.SetParent(transform,false);
            cable.useWorldSpace=true;
            cable.positionCount=Samples;
            cable.startWidth=cable.endWidth=.16f+i*.022f;
            cable.numCornerVertices=2;
            cable.sharedMaterial=insulation;
            pulses[i]=StationCurrent.Line(transform,current,24,.24f);
            pulses[i].enabled=true;
            points[i]=new Vector3[Samples];
            lines[i]=cable;
        }
    }

    public Vector3 Wrap()
    {
        Vector3 center=chest?chest.position:transform.position+Vector3.up*height*.66f;
        for(int i=0;i<lines.Length;i++)
        {
            var socket=terminal+Vector3.right*(2.6f*i);
            var positions=points[i];
            for(int j=0;j<Samples;j++)
            {
                float t=Mathf.Clamp01((j-16f)/(Samples-33));
                float a=t*Mathf.PI*2+i*.28f;
                Vector3 loop=center+transform.rotation*new Vector3(Mathf.Sin(a)*height*.216f,
                    (i-1)*height*.096f+(t-.5f)*height*.075f+Mathf.Sin(a+.7f*i)*.56f,
                    Mathf.Cos(a)*height*.127f);
                float blend=Mathf.Clamp01(Mathf.Min(j,Samples-1-j)/16f);
                positions[j]=Vector3.Lerp(socket,loop,blend)-Vector3.up*(2.5f*blend*(1-blend));
            }
            lines[i].SetPositions(positions);
            int start=(int)Mathf.Repeat(Time.time*58+i*34,Samples-24);
            for(int j=0;j<24;j++)
                pulses[i].SetPosition(j,positions[start+j]+Vector3.up*(.08f*Mathf.Sin(j*7+Time.time*26)));
        }
        return center+Vector3.up*.45f+transform.right*height*.20f;
    }

    public void Release()
    {
        if(drop>=0)return;
        drop=0;
        foreach(var pulse in pulses)pulse.enabled=false;
        foreach(var line in lines)line.transform.SetParent(null,true);
    }

    void Update()
    {
        if(drop<0 || drop>=.65f)return;
        drop+=Time.deltaTime;
        float t=Mathf.SmoothStep(0,1,drop/.65f);
        for(int i=0;i<lines.Length;i++)
        {
            var line=lines[i];
            for(int j=0;j<Samples;j++)
                line.SetPosition(j,Vector3.Lerp(points[i][j],terminal+Vector3.right*(2.6f*i),t)-Vector3.up*(3*t*(1-t)));
            if(drop>=.65f)Destroy(line.gameObject);
        }
    }
    void OnDestroy(){if(insulation)Destroy(insulation);if(current)Destroy(current);}
}
