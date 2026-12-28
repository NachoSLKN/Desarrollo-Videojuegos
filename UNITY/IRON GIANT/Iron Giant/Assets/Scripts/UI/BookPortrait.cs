using UnityEngine;
using UnityEngine.UI;

// Paired silhouette edges in the original 228 x 316 illustration.
// Sample only the inked head, leaving the paper outside the mesh.
public sealed class BookPortrait : RawImage
{
    static readonly Vector3[] Rows={
        new(32,109,126),new(34,99,136),new(39,85,149),new(46,72,161),
        new(55,61,171),new(67,51,181),new(82,44,189),new(98,40,194),
        new(106,37,197),new(137,38,196),new(141,32,201),new(149,30,205),
        new(159,29,206),new(172,31,204),new(182,36,199),new(186,40,195),
        new(230,41,194),new(240,42,192),new(249,54,180),new(256,67,167),
        new(258,68,167),new(291,68,166),new(297,80,155),new(302,96,140),
        new(304,108,127)
    };
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        Rect rect=GetPixelAdjustedRect();
        float scale=Mathf.Min(rect.height/272,rect.width/177);
        foreach(var row in Rows){
            int n=vh.currentVertCount;
            void Edge(float x){
                var p=rect.center+new Vector2(x-117.5f,168-row.x)*scale;
                vh.AddVert(p,color,new Vector2(x/228f,1-row.x/316f));
            }
            Edge(row.y);Edge(row.z);
            if(n==0)continue;
            vh.AddTriangle(n-2,n-1,n);
            vh.AddTriangle(n,n-1,n+1);
        }
    }
}