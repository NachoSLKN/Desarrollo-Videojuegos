using UnityEngine;
using UnityEngine.UI;

// Mesh outlines crop the supplied PNG without a second texture or the paper between keys.
public sealed class ControlTile : MaskableGraphic
{
    public enum Key { Move, Arrows, Left, E, Escape, Shift, Space, Triangle, Right }
    Key key;
    public override Texture mainTexture=>ComicType.Shared.keys;

    public static GameObject Make(RectTransform parent,Key key,Vector2 offset,float height)
    {
        var go=new GameObject(key+" prompt",typeof(RectTransform),typeof(CanvasRenderer));
        var tile=go.AddComponent<ControlTile>();
        tile.key=key;
        tile.raycastTarget=false;
        var r=tile.rectTransform;
        r.SetParent(parent,false);
        r.anchoredPosition=offset;
        float ratio=key switch {Key.Move or Key.Arrows=>1.56f,Key.Escape=>1.32f,Key.Shift=>2.34f,Key.Space=>3.86f,_=>1};
        r.sizeDelta=new Vector2(height*ratio,height);
        return go;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r=rectTransform.rect;
        void Cap(float x,float y,float w,float h,float left,float top,float width,float height)
        {
            int start=vh.currentVertCount;
            void V(float a,float b)
            {
                var point=new Vector2(r.xMin+(left+a*width)*r.width,r.yMax-(top+b*height)*r.height);
                vh.AddVert(point,Color.white,new Vector2((x+a*w)/1774f,1-(y+b*h)/887f));
            }
            V(.5f,.5f);
            V(.19f,.02f);V(.82f,.02f);V(.935f,.13f);V(.99f,.81f);
            V(.92f,.965f);V(.08f,.965f);V(.01f,.83f);V(.065f,.16f);
            for(int i=0;i<8;i++)vh.AddTriangle(start,start+i+1,start+(i+1)%8+1);
        }
        switch(key)
        {
            case Key.Move:
                Cap(204,11,220,192,.30f,0,.39f,.53f);
                Cap(43,177,197,196,0,.46f,.35f,.54f);
                Cap(228,177,194,196,.33f,.46f,.34f,.54f);
                Cap(410,177,193,196,.65f,.46f,.35f,.54f);break;
            case Key.Arrows:
                Cap(1320,17,206,182,.31f,0,.38f,.52f);
                Cap(1151,180,197,192,0,.46f,.35f,.54f);
                Cap(1337,180,181,192,.33f,.46f,.34f,.54f);
                Cap(1510,180,205,192,.65f,.46f,.35f,.54f);break;
            case Key.Right: Cap(1510,180,205,192,0,0,1,1);break;
            case Key.Left: Cap(1151,180,197,192,0,0,1,1);break;
            case Key.E: Cap(645,14,198,187,0,0,1,1);break;
            case Key.Escape: Cap(891,396,214,162,0,0,1,1);break;
            case Key.Shift: Cap(12,392,389,167,0,0,1,1);break;
            case Key.Space: Cap(1120,390,643,170,0,0,1,1);break;
            case Key.Triangle: Cap(14,619,202,206,0,0,1,1);break;
        }
    }
}
