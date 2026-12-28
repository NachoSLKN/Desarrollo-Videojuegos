using UnityEngine;
using UnityEngine.Rendering;

// Centreline sampled from the six wires on Central engineering 2 in station-relative metres.
public sealed class StationCurrent : MonoBehaviour
{
    static readonly float[] Y={5.1f,4.44f,3.8f,3.22f,2.71f,2.31f,2.02f,1.8f,1.71f,1.71f,1.79f,1.93f,2.1f};
    LineRenderer[] lines;
    public GameObject Backlights {get;set;}
    Material white;
    float nextIcon;
    int side;
    ForestChapter chapter;

    public static LineRenderer Line(Transform parent,Material paint,int count,float width)
    {
        var line=new GameObject("Live current").AddComponent<LineRenderer>();
        line.transform.SetParent(parent,false);
        line.sharedMaterial=paint;
        line.positionCount=count;
        line.startWidth=width;line.endWidth=width*.65f;
        line.shadowCastingMode=ShadowCastingMode.Off;
        line.enabled=false;
        return line;
    }

    public void Bind(Material blue)
    {
        white=new Material(blue){color=new Color(.88f,.97f,1)};
        lines=new LineRenderer[8];
        for(int i=0;i<8;i++)lines[i]=Line(transform,i%4==3?white:blue,i%4==3?11:35,i%4==3?.21f:.115f);
    }

    Vector3 Wire(int bank,int lane,float z)
    {
        int j=Mathf.Min(11,(int)z);
        float y=Mathf.Lerp(Y[j],Y[j+1],z-j);
        return transform.position+new Vector3((bank==0?-1:1)*(5.31f+lane*.52f+z*7/12),
            y+(bank==0?1.6f:0),z);
    }

    void LateUpdate()
    {
        var view=Camera.main;
        if(ForestChapter.Active&&!chapter)chapter=FindFirstObjectByType<ForestChapter>();
        bool on=view&&(view.transform.position-transform.position).sqrMagnitude<150*150 &&
            (!chapter||chapter.State is ForestChapter.Phase.Exploring or ForestChapter.Phase.Encounter);
        bool powered=!chapter || chapter.State is ForestChapter.Phase.Exploring or ForestChapter.Phase.Encounter;
        if(Backlights && Backlights.activeSelf!=powered)Backlights.SetActive(powered);
        foreach(var line in lines)line.enabled=on;
        if(!on)return;
        float tick=Mathf.Floor(Time.time*13);
        for(int bank=0;bank<2;bank++)
        {
            for(int lane=-1;lane<=1;lane++)
            {
                var line=lines[bank*4+lane+1];
                var start=transform.position+new Vector3(0,4.6f,-3.3f);
                for(int j=0;j<35;j++)
                {
                    float wave=Mathf.Sin(tick*2+j*4+lane*11);
                    var p=j<10?Vector3.Lerp(start,Wire(bank,lane,0),j*.1f):Wire(bank,lane,(j-10)*.5f);
                    if(j!=0&&j!=10&&j!=34)p.y+=wave*(j<10?.37f:.12f);
                    line.SetPosition(j,p);
                }
            }
            float z=Mathf.Repeat(Time.time*10+bank*6,10);
            for(int j=0;j<11;j++)lines[bank*4+3].SetPosition(j,Wire(bank,0,z+j*.2f));
        }
        if(Time.time>=nextIcon)
        {
            side=1-side;
            RockwellComicEffects.EyeBeam(Wire(side,0,1.25f)+Vector3.up*.92f);
            nextIcon=Time.time+1.15f;
        }
    }
    void OnDestroy(){if(white)Destroy(white);}
}
