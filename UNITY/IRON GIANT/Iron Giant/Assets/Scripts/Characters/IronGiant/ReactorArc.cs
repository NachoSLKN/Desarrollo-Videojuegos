using UnityEngine;

public sealed class ReactorArc : MonoBehaviour
{
    LineRenderer[] bolts;
    Material lightBlue;
    float radius;
    bool flying;
    float redraw;
    public void Build(float size,bool flight){
        flying=flight;radius=size;
        lightBlue=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.38f,2.4f,5.2f)};
        bolts=new LineRenderer[flight?6:4];
        for(int i=0;i<bolts.Length;i++){
            var o=new GameObject("Arc"){layer=gameObject.layer};
            o.transform.SetParent(transform,false);
            var line=bolts[i]=o.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.positionCount=13;line.sharedMaterial=lightBlue;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;line.numCornerVertices=2;
        }
        Pulse(1);
    }
    void Update(){if(flying)Pulse(1);}
    public void Pulse(float strength){
        if(Time.time<redraw)return;
        redraw=Time.time+.045f;
        for(int i=0;i<bolts.Length;i++){
            var line=bolts[i];
            line.enabled=strength>.03f;
            float a=Time.time*3+i*6.283f/bolts.Length;
            Vector3 axis=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            Vector3 end=flying?new Vector3(axis.x,-.4f-i*.24f,axis.y):axis;
            line.startWidth=(flying?.14f:.08f)*strength;line.endWidth=.008f;
            for(int j=0;j<=12;j++){
                float t=j/12f;
                float seed=i*17+j*31+Time.time*91;
                Vector3 jitter=new Vector3(Mathf.Sin(seed),Mathf.Cos(seed*2.7f),Mathf.Sin(seed*.39f));
                line.SetPosition(j,radius*(end*t+jitter*(.14f*Mathf.Sin(t*Mathf.PI))));
            }
        }
    }
    void OnDestroy(){if(lightBlue)Destroy(lightBlue);}
}