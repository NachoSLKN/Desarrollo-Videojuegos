using UnityEngine;

// A transparent optical overlay. The world underneath stays live.
public sealed class CombatVisor : MonoBehaviour
{
    internal float intensity;
    Texture2D sight;
    static Texture2D Build(){
        const int n=512;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int u=Mathf.Abs(x-256),v=Mathf.Abs(y-256);
            float r=Mathf.Sqrt(u*u+v*v);
            Color c=Color.clear;
            if(r<86)c=new Color(.32f,1,.28f,.47f);
            if(r<32)c=new Color(.18f,.15f,.67f,.55f);
            if(Mathf.Abs(r-30)<3 || Mathf.Abs(r-84)<3 || r>86 && (u<3 || v<3) ||
                r>64 && r<100 && (u<5 || v<5) || u<4 && v<4 ||
                u<13 && v>96 && v%26<7 || v<12 && u>100 && u%40<5)
                c=new Color(.04f,.05f,.04f,.91f);
            if(Mathf.Abs(r-37)<2)c=Color.green;
            pixels[y*n+x]=c;
        }
        var image=new Texture2D(n,n,TextureFormat.RGBA32,false);
        image.SetPixels32(pixels);image.Apply(false,true);return image;
    }
    void OnGUI(){
        if(intensity<=0 || Event.current.type!=EventType.Repaint || Time.timeScale<=0)return;
        if(!sight)sight=Build();
        var original=GUI.color;
        float w=Screen.width,h=Screen.height;
        void Bar(float x,float y,float a,float b,Color c){
            c.a*=intensity;GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,a,b),Texture2D.whiteTexture);
        }
        var ink=new Color(.085f,.018f,.03f,.91f);
        Bar(0,0,w,h,new Color(.89f,.008f,.025f,.44f));
        for(int s=0;s<2;s++){
            float x=s==0?0:w*.84f;
            Bar(x,0,w*.16f,h,new Color(.17f,0,.02f,.39f));
            Bar(s==0?w*.155f:w*.84f,0,w*.005f,h,ink);
            Bar(0,s==0?0:h*.96f,w,h*.04f,ink);
            Bar(w*.22f,s==0?h*.27f:h*.72f,w*.56f,h*.01f,ink);
            Bar(0,h*.49f,w*.5f-h*.16f,h*.02f,ink);
            Bar(w*.5f+h*.16f,h*.49f,w*.5f-h*.16f,h*.02f,ink);
            for(int j=0;j<21;j++){
                float len=w*(j%5==0?.09f:.048f);
                Bar(x+.08f*w-len*.5f,h*(.18f+.032f*j),len,h*.009f,j%5==0?Color.cyan:new Color(.46f,.85f,.18f,.7f));
            }
        }
        GUI.color=new Color(1,1,1,intensity);
        GUI.DrawTexture(new Rect((w-h)/2,0,h,h),sight);
        GUI.color=original;
    }
    void OnDestroy(){if(sight)Destroy(sight);}
}