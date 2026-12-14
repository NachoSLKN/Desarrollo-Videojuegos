using UnityEngine;
using UnityEngine.UI;
using TMPro;

// A story beat belongs to the departing chapter, never to a generic load.
public sealed class ComicTimeCard : MonoBehaviour
{
    static readonly Color32 Ink=new(22,18,33,255), Paper=new(255,235,194,255), Orange=new(247,112,38,255);
    RectTransform panel;
    CanvasGroup opacity;
    float elapsed;
    public static GameObject Show(string place,string caption)
    {
        var root=new GameObject("Elapsed story time",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        var canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=31000;
        var scaler=root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);
        scaler.matchWidthOrHeight=0;
        var background=Box(root.transform,"Halftone",0,0,0,0);
        background.anchorMin=Vector2.zero;
        background.anchorMax=Vector2.one;
        var card=background.gameObject.AddComponent<ComicTimeCard>();
        var art=background.gameObject.AddComponent<RawImage>();
        art.raycastTarget=false;
        art.texture=card.Print();
        card.opacity=root.GetComponent<CanvasGroup>();
        card.opacity.alpha=0;
        card.panel=Box(root.transform,"Caption",0,0,1240,260);
        void Plate(float x,float y,float w,float h,Color color){
            var image=Box(card.panel,"Ink",x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;
        }
        void Text(string line,float y,float size,Color color){
            var label=Box(card.panel,"Lettering",0,y,1140,size*1.35f).gameObject.AddComponent<TextMeshProUGUI>();
            label.text=line;
            label.fontSize=size;
            ComicType.Apply(label);
            label.alignment=TextAlignmentOptions.Center;
            label.enableAutoSizing=true;
            label.fontSizeMax=size;label.fontSizeMin=size*.55f;
            label.color=color;label.raycastTarget=false;
        }
        Plate(17,-22,1250,267,Ink);
        Plate(0,0,1240,260,Ink);
        Plate(0,0,1218,238,Paper);
        Plate(0,78,1218,82,Ink);
        Text(place,81,44,Orange);
        Text(caption,-38,94,Ink);
        return root;
    }
    static RectTransform Box(Transform parent,string label,float x,float y,float w,float h)
    {
        var t=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
        t.SetParent(parent,false);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);
        return t;
    }
    void Update()
    {
        elapsed+=Time.unscaledDeltaTime;
        opacity.alpha=Mathf.Clamp01(elapsed*6);
        float t=Mathf.Clamp01(elapsed/.43f)-1;
        panel.localScale=Vector3.one*(1+2.7f*t*t*t+1.7f*t*t);
        panel.localRotation=Quaternion.Euler(0,0,3-7*t*t);
    }
    Texture2D texture;
    Texture2D Print()
    {
        const int w=800,h=450;
        texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var pixels=new Color32[w*h];
        var red=new Color32(205,61,32,255);
        var dot=new Color32(99,34,32,255);
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++){
            float u=x-w/2f, v=y-h/2f;
            float radius=.9f+3.1f*Mathf.Abs(v)/(h*.5f);
            float dx=(x+(y/13%2)*6)%13-6,dy=y%13-6;
            bool ray=Mathf.Sin(Mathf.Atan2(v,u)*27)>0;
            pixels[x+y*w]=dx*dx+dy*dy<radius*radius ? dot : ray?red:Orange;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return texture;
    }
    void OnDestroy(){if(texture)Destroy(texture);}
}
