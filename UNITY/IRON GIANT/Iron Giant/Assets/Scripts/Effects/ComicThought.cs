using System.Collections.Generic;
using UnityEngine;

// A reusable world-space bubble per human. The actors remain the owners of their states.
[DefaultExecutionOrder(950)]
[DisallowMultipleComponent]
public sealed class ComicThought : MonoBehaviour
{
    public enum Symbol { Quiet, Idea, Question, Warning, Run, Safe, Focus, Stars, Steps, Climb }
    public Symbol Current { get; private set; }
    static readonly Dictionary<Symbol,Sprite> art = new();
    static int users;
    SpriteRenderer bubble;
    CivilianRoutine civilian;
    MilitaryPatrol patrol;
    HogarthMovement boy;
    RockwellPlayerRig rig;
    ForestChapter forest;
    ForestSky sky;
    CharacterOutfits outfits;
    Collider body;
    float began, nextChange;
    bool lampWasOn;
    Symbol last;
    const float Duration = 2.25f;

    public void Bind(RockwellPlayerRig player)
    {
        rig = player;
        civilian = GetComponent<CivilianRoutine>();
        patrol = GetComponent<MilitaryPatrol>();
        boy = GetComponent<HogarthMovement>();
        outfits = GetComponent<CharacterOutfits>();
        body = GetComponent<Collider>();
    }

    public void BindForest(ForestChapter chapter, ForestSky backdrop)
    {
        forest = chapter;
        sky = backdrop;
    }

    void Awake()
    {
        users++;
        bubble = new GameObject("Comic reaction").AddComponent<SpriteRenderer>();
        bubble.transform.SetParent(transform,false);
        bubble.sortingOrder = 90;
        bubble.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bubble.enabled = false;
    }

    Symbol Read()
    {
        if (civilian) return civilian.State switch
        {
            CivilianRoutine.Phase.Observe or CivilianRoutine.Phase.Investigate => Symbol.Idea,
            CivilianRoutine.Phase.Alert => Symbol.Warning,
            CivilianRoutine.Phase.Flee => Symbol.Run,
            CivilianRoutine.Phase.Shelter => Symbol.Safe,
            CivilianRoutine.Phase.Browse => Symbol.Question,
            CivilianRoutine.Phase.Return => Symbol.Steps,
            _ => Symbol.Quiet
        };
        if (patrol) return patrol.State switch
        {
            MilitaryPatrol.Phase.Suspicious or MilitaryPatrol.Phase.Investigate => Symbol.Question,
            MilitaryPatrol.Phase.Alert => Symbol.Warning,
            MilitaryPatrol.Phase.Engage => Symbol.Focus,
            MilitaryPatrol.Phase.Pursue or MilitaryPatrol.Phase.Reposition => Symbol.Steps,
            MilitaryPatrol.Phase.Retreat => Symbol.Run,
            MilitaryPatrol.Phase.Disabled => Symbol.Stars,
            _ => Symbol.Quiet
        };
        if (forest) return forest.State switch
        {
            ForestChapter.Phase.Exploring => Symbol.Idea,
            ForestChapter.Phase.Encounter => Symbol.Warning,
            ForestChapter.Phase.Chasing => Symbol.Run,
            ForestChapter.Phase.Failed => Symbol.Stars,
            _ => Symbol.Quiet
        };
        if (boy)
        {
            if (boy.IsAttached || boy.IsOnLedge) return Symbol.Climb;
            bool lightOn = outfits && outfits.Lamp && outfits.Lamp.enabled;
            if (lightOn != lampWasOn)
            {
                lampWasOn = lightOn;
                return lightOn ? Symbol.Idea : Symbol.Quiet;
            }
        }
        return Symbol.Quiet;
    }

    void LateUpdate()
    {
        if (Time.timeScale <= 0 || (rig && rig.IsCinematic) || (sky && sky.IsRunning))
        {
            bubble.enabled = false;
            return;
        }
        var state = Read();
        if (state != last)
        {
            last = state;
            bool urgent = state is Symbol.Warning or Symbol.Run or Symbol.Stars;
            if (state != Symbol.Quiet && (urgent || Time.time >= nextChange))
            {
                Current = state;
                began = Time.time;
                nextChange = began + .65f;
                if (!art.TryGetValue(state,out var sprite)) art[state] = sprite = Draw(state);
                bubble.sprite = sprite;
            }
        }
        float age = Time.time - began;
        if (Current == Symbol.Quiet || age >= Duration)
        {
            Current = Symbol.Quiet;
            bubble.enabled = false;
            return;
        }
        var camera = Camera.main;
        if (!camera) { bubble.enabled=false; return; }
        float top = body && body.enabled ? body.bounds.max.y :
            transform.position.y + (forest ? .84f : boy ? 1.65f : .65f);
        Vector3 anchor = transform.position;
        anchor.y = top + .12f;
        float depth = Vector3.Dot(anchor-camera.transform.position,camera.transform.forward);
        bubble.enabled = depth > .2f && depth < 32f;
        if (!bubble.enabled) return;
        float size = camera.orthographic ? camera.orthographicSize*.18f :
            Mathf.Clamp(depth*.095f,.46f,1.42f);
        float pop = Mathf.SmoothStep(0,1,age/.13f) * (1f+.14f*Mathf.Sin(Mathf.Clamp01(age/.32f)*Mathf.PI));
        // Bring the mark just clear of shallow awnings without drawing through walls.
        Vector3 lift = camera.transform.up*(age*.052f);
        bubble.transform.SetPositionAndRotation(anchor + lift - camera.transform.forward*Mathf.Min(.48f,depth*.1f),
            camera.transform.rotation);
        bubble.transform.localScale = Vector3.one*(size*pop/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x)));
        bubble.color = new Color(1,1,1,Mathf.Clamp01((Duration-age)/.38f));
    }

    void OnDestroy()
    {
        if (--users != 0) return;
        foreach (var sprite in art.Values)
        {
            Destroy(sprite.texture);
            Destroy(sprite);
        }
        art.Clear();
    }

    // Inked shapes avoid emoji fonts and remain legible on a small billboard.
    static Sprite Draw(Symbol state)
    {
        const int n=128;
        var pixels=new Color32[n*n];
        Color32 ink=new(33,28,40,255), paper=new(255,244,206,255), amber=new(255,186,34,255);
        Color32 red=new(206,55,34,255), blue=new(32,107,148,255);
        void Oval(int cx,int cy,int rx,int ry,Color32 color)
        {
            for(int y=Mathf.Max(0,cy-ry);y<=Mathf.Min(n-1,cy+ry);y++)
            for(int x=Mathf.Max(0,cx-rx);x<=Mathf.Min(n-1,cx+rx);x++)
                if((x-cx)*(x-cx)*ry*ry+(y-cy)*(y-cy)*rx*rx<=rx*rx*ry*ry) pixels[y*n+x]=color;
        }
        void Dot(int x,int y,int r,Color32 c)=>Oval(x,y,r,r,c);
        void Stroke(int x,int y,int u,int v,int r,Color32 c)
        {
            int count=Mathf.Max(1,Mathf.Max(Mathf.Abs(u-x),Mathf.Abs(v-y)));
            for(int i=0;i<=count;i++)Dot(x+(u-x)*i/count,y+(v-y)*i/count,r,c);
        }
        Oval(66,72,60,49,ink);
        Oval(64,75,59,48,ink);
        Oval(64,75,54,43,paper);
        Dot(43,23,11,ink);Dot(43,23,7,paper);Dot(54,7,6,ink);Dot(54,7,3,paper);
        for(int x=18;x<114;x+=8)
        for(int y=40;y<100;y+=8)
            if(pixels[y*n+x].r==255 && x-y>10) Dot(x,y,1,new Color32(213,168,109,255));
        switch(state)
        {
            case Symbol.Idea:
                for(int i=0;i<5;i++){
                    float a=i*Mathf.PI/4;
                    int x=Mathf.RoundToInt(Mathf.Cos(a)*8), y=Mathf.RoundToInt(Mathf.Sin(a)*8);
                    Stroke(64+3*x,78+3*y,64+4*x,78+4*y,2,ink);
                }
                Dot(64,79,22,ink);Dot(64,79,17,amber);Dot(57,86,5,paper);
                Stroke(58,57,70,57,5,ink);Stroke(60,47,68,47,3,ink);
                Stroke(59,76,64,65,2,ink);Stroke(69,76,64,65,2,ink);break;
            case Symbol.Question:
                Dot(64,88,20,ink);Dot(64,88,10,paper);
                Oval(50,77,11,9,paper);Stroke(76,80,63,69,5,ink);Stroke(63,69,63,64,5,ink);Dot(63,48,6,red);break;
            case Symbol.Warning:
                Stroke(61,74,68,103,10,ink);Stroke(61,74,68,103,6,red);Dot(57,51,10,ink);Dot(57,51,6,red);break;
            case Symbol.Safe:
                Stroke(39,73,56,55,8,ink);Stroke(56,55,91,96,8,ink);
                Stroke(39,73,56,55,4,blue);Stroke(56,55,91,96,4,blue);break;
            case Symbol.Focus:
                Dot(64,75,24,ink);Dot(64,75,18,paper);Dot(64,75,8,red);
                foreach(int d in new[]{-1,1}){Stroke(64+d*14,75,64+d*32,75,3,ink);Stroke(64,75+d*14,64,75+d*32,3,ink);}break;
            case Symbol.Stars:
                foreach(int x in new[]{36,64,92}){
                    int y=x==64?90:68;
                    for(int i=0;i<5;i++){
                        float a=i*Mathf.PI*.4f;
                        Stroke(x,y,x+Mathf.RoundToInt(13*Mathf.Sin(a)),y+Mathf.RoundToInt(13*Mathf.Cos(a)),4,ink);
                    }
                    Dot(x,y,6,amber);
                }break;
            case Symbol.Climb:
                Stroke(64,48,64,100,6,blue);Stroke(42,80,64,102,6,ink);Stroke(64,102,86,80,6,ink);break;
            default:
                foreach(int x in new[]{43,71}){
                    var color=state==Symbol.Run?red:blue;
                    Stroke(x,53,x+21,75,6,color);Stroke(x+21,75,x,97,6,color);
                }break;
        }
        var texture=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Thought "+state,wrapMode=TextureWrapMode.Clamp};
        texture.SetPixels32(pixels);texture.Apply(true,true);
        var icon=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,0),n,0,SpriteMeshType.FullRect);
        icon.name=state.ToString();
        return icon;
    }
}
