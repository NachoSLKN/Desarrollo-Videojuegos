using UnityEngine;
using UnityEngine.UI;

internal sealed class CabKeypad
{
    readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    readonly Quaternion rotation;
    readonly Vector3 normal;
    readonly Image screen;
    readonly Text feedback;
    public readonly Text Objective;
    readonly BoxCollider[] buttons = new BoxCollider[10];
    readonly Vector3[] rest = new Vector3[10];
    int active=-1;
    float release;
    public Color ScreenColor => screen.color;

    public CabKeypad()
    {
        Vector3 Key(string id) => GameObject.Find("PANEL DE CONTROL."+id).GetComponent<Renderer>().bounds.center;
        Vector3 top=Key("001");
        Vector3 up=(top-Key("018")).normalized;
        Vector3 right=(Key("010")-Key("011")).normalized;
        normal=Vector3.Cross(up,right).normalized;
        if(normal.y<0)normal=-normal;
        rotation=Quaternion.LookRotation(-normal,up);
        // Locate the display above the number pad using the console surface.
        var panel=GameObject.Find("PANEL DE CONTROL");
        // 81-720_cab screen on the upper bevel, relative to key 2.
        var slope=(up*.994f+normal*.065f).normalized;
        var face=Vector3.Cross(slope,right).normalized;
        var point=top+right*.008f+up*.241f+normal*.004f;
        var root=CanvasAt("Indicador de acceso",panel.transform,point,
            Quaternion.LookRotation(-face,slope),130,66);
        screen=root.gameObject.AddComponent<Image>();
        screen.raycastTarget=false;
        feedback=Caption(root,28);
        var guide=CanvasAt("Servicio",panel.transform,point-right*.29f+Vector3.up*.14f,
            Quaternion.identity,415,50);
        guide.gameObject.AddComponent<Image>().color=new Color(.01f,.04f,.08f,.94f);
        Objective=Caption(guide,21);
        Show("",false,false);
    }

    RectTransform CanvasAt(string name,Transform parent,Vector3 pos,Quaternion rot,float w,float h)
    {
        var canvas=new GameObject(name,typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        var rect=(RectTransform)canvas.transform;
        rect.sizeDelta=new Vector2(w,h);
        rect.SetPositionAndRotation(pos,rot);
        rect.localScale=Vector3.one*.001f;
        rect.SetParent(parent,true);
        return rect;
    }

    Text Caption(RectTransform root,int size)
    {
        var text=new GameObject("Leyenda",typeof(Text)).GetComponent<Text>();
        text.rectTransform.SetParent(root,false);
        text.rectTransform.anchorMin=Vector2.zero;
        text.rectTransform.anchorMax=Vector2.one;
        text.rectTransform.sizeDelta=Vector2.zero;
        text.font=font;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;
        text.raycastTarget=false;text.color=Color.white;
        text.horizontalOverflow=HorizontalWrapMode.Overflow;
        text.verticalOverflow=VerticalWrapMode.Overflow;
        return text;
    }

    public void Label(BoxCollider key,string id)
    {
        bool numeric=int.TryParse(id,out int digit);
        if(id=="Palanca")return;
        if(numeric){buttons[digit]=key;rest[digit]=key.transform.localPosition;}
        var center=key.GetComponent<Renderer>().bounds.center;
        if(key.Raycast(new Ray(center+normal*.05f,-normal),out var hit,.1f))center=hit.point;
        else center+=normal*.011f;
        var root=CanvasAt(id,key.transform,center+normal*.001f,rotation,60,60);
        root.localScale*=.3f;
        Caption(root,numeric?46:id=="Aceptar"?32:15).text=id=="Aceptar"?"OK":id.ToUpperInvariant();
    }

    public void Press(string label)
    {
        if(!int.TryParse(label,out int key))return;
        Reset();
        active=key;
        buttons[key].transform.position-=normal*.0025f;
        release=Time.time+.13f;
    }

    void Reset(){
        if(active>=0)buttons[active].transform.localPosition=rest[active];
        active=-1;
    }

    public void Show(string digits,bool wrong,bool correct)
    {
        if(active>=0 && Time.time>=release)Reset();
        screen.color=wrong?new Color(.85f,.025f,.02f):correct?new Color(.02f,.62f,.15f):new Color(.025f,.07f,.1f);
        feedback.text=wrong?"ERROR":correct?"OK":digits.Length==0?"----":digits;
    }
}
