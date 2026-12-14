using UnityEngine;
using UnityEngine.UI;

public sealed class PartBadge : MaskableGraphic
{
    bool highlighted,station;
    public void Show(bool selected,bool target)
    {
        if(selected==highlighted&&target==station)return;
        highlighted=selected;station=target;
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float unit=rectTransform.rect.width/48;
        Color32 ink=new(26,24,31,255),paper=new(255,235,194,255),orange=new(255,145,59,255);
        void Point(float x,float y,Color32 tint)=>vh.AddVert(new Vector3(x,y)*unit,tint,Vector2.zero);
        void Burst(int n,float outer,float inner,Color32 tint)
        {
            int k=vh.currentVertCount;
            Point(0,0,tint);
            for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n;
                float r=i%2==0?outer:inner;
                Point(r*Mathf.Sin(a),r*Mathf.Cos(a),tint);
            }
            for(int i=0;i<n;i++)vh.AddTriangle(k,k+1+i,k+1+(i+1)%n);
        }
        Point(-11,-9,ink);Point(11,-9,ink);Point(0,-29,ink);vh.AddTriangle(0,1,2);
        Burst(20,24,15,ink);
        Burst(20,19,12,station?new Color32(149,197,195,255):highlighted?orange:paper);
        Burst(6,10,10,ink);
        if(station)
        {
            void Bar(float x,float y)
            {
                int k=vh.currentVertCount;
                Point(-x,y,paper);Point(x,y,paper);Point(x,-y,paper);Point(-x,-y,paper);
                vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
            }
            Bar(6,2);Bar(2,6);
        }
        else Burst(12,4,4,highlighted?paper:orange);
    }
}
