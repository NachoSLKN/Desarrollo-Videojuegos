using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class ChapterPresentation : MonoBehaviour
{
    [SerializeField] private ForestChapter forest;
    [SerializeField] private RockwellPlayerRig rockwell;
    [SerializeField] private RockwellDayNight dayNight;
    [SerializeField] private Texture2D hogarthPortrait, giantPortrait;

    private RawImage portrait;
    private BookPortrait bookPortrait;
    private BookGiantSkin bookSkin;
    public Canvas Overlay { get; private set; }
    private bool rockwellPaused;
    private float previousScale;
    private bool Paused => forest ? forest.Paused : rockwellPaused;

    public void BindForest(ForestChapter chapter)
    {
        forest=chapter;
        rockwell=null;
    }

    private void Awake()
    {
        var overlay = new GameObject("Character portrait", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        Overlay = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        portrait = new GameObject("Portrait").AddComponent<RawImage>();
        portrait.transform.SetParent(overlay.transform, false);
        RectTransform tile = portrait.rectTransform;
        tile.anchorMin = tile.anchorMax = tile.pivot = new Vector2(0, 1);
        tile.sizeDelta = new Vector2(106, 106);
        tile.anchoredPosition = new Vector2(20, -20);
        portrait.raycastTarget = false;
        portrait.texture = hogarthPortrait;
        bookPortrait=new GameObject("Book Giant portrait",typeof(RectTransform)).AddComponent<BookPortrait>();
        bookPortrait.transform.SetParent(overlay.transform,false);
        var icon=bookPortrait.rectTransform;
        icon.anchorMin=icon.anchorMax=icon.pivot=tile.pivot;
        icon.anchoredPosition=tile.anchoredPosition;
        icon.sizeDelta=tile.sizeDelta;
        bookPortrait.raycastTarget=false;
        bookPortrait.texture=Resources.Load<Texture2D>("BookGiantPortrait");
        bookPortrait.enabled=false;
    }

    private void Update()
    {
        if (!LoadoutWheel.BlocksPause && rockwell && !rockwell.IsCinematic && !SeaPrologue.Active && (!dayNight || !dayNight.IsTransitioning) &&
            GameControls.PausePressed && (!rockwellPaused || !panel.Back()))
            SetPaused(!rockwellPaused);
    }

    private void LateUpdate()
    {
        PartnerUI();
        portrait.texture = !rockwell || rockwell.IsHogarth ? hogarthPortrait : giantPortrait;
        if(rockwell && rockwell.Giant && !bookSkin)bookSkin=rockwell.Giant.GetComponent<BookGiantSkin>();
        bool useBook=bookPortrait.texture && rockwell && !rockwell.IsHogarth && bookSkin && bookSkin.Wearing;
        bookPortrait.enabled=!Paused && useBook;
        portrait.enabled = !Paused && !useBook && portrait.texture;
    }

    private void SetPaused(bool pause)
    {
        if (forest)
        {
            forest.SetPaused(pause);
            return;
        }
        if (rockwellPaused == pause) return;
        rockwellPaused = pause;
        if (pause)
        {
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            if (rockwell.IsHogarth || rockwell.Giant)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
        else
        {
            Time.timeScale = previousScale;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
    }

    readonly ComicPause panel=new();
    private void OnGUI()
    {
        if(rockwellPaused)panel.Draw(SetPaused);
    }

    private void OnDisable()
    {
        if(balloon)balloon.gameObject.SetActive(false);
        if (rockwellPaused) SetPaused(false);
    }
}

// Instanced by each live chapter. The game retains its own camera and pause state.
internal sealed class ComicPause
{
    enum Tab { Home, Options, Controls, Outfits, Exit }
    Tab page;
    int section;
    string[][] guide;
    GUIStyle type;
    static readonly Color Ink=new Color32(33,38,43,255);
    static readonly Color Paper=new Color32(250,231,191,255);
    static readonly Color Orange=new Color32(237,151,73,255);
    static readonly Color Blue=new Color32(159,185,185,255);

    public bool Back()
    {
        if(page==Tab.Home)return false;
        page=Tab.Home;
        return true;
    }

    static void Fill(Rect area,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(area,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Print(Rect box,string value,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
    {
        type.fontSize=size;
        type.alignment=anchor;
        type.normal.textColor=color;
        while(size>14 && type.CalcSize(new GUIContent(value)).x>box.width-10)type.fontSize=--size;
        GUI.Label(box,value,type);
    }

    bool Button(float x,float y,float width,string label,Color face)
    {
        Rect box=new Rect(x,y,width,58);
        bool over=box.Contains(Event.current.mousePosition);
        Fill(new Rect(x-3,y-3,width+11,70),Ink);
        Fill(box,over?Orange:face);
        Print(box,label,27,Ink);
        return GUI.Button(box,GUIContent.none,GUIStyle.none);
    }

    public void Draw(System.Action<bool> pause,ForestChapter forest=null)
    {
        if(guide==null)
        {
            var entries=GameControls.Sections(null);
            guide=System.Array.ConvertAll(entries,s=>s.Split('\n'));
            section=SeaPrologue.Active?0:forest?2:3;
        }
        type??=new GUIStyle{font=ComicType.Shared.letters};
        var matrix=GUI.matrix;
        var tint=GUI.color;
        var depth=GUI.depth;
        GUI.depth=-100;
        try
        {
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.045f,.055f,.08f,.73f));
            float scale=Mathf.Min(Screen.width/980f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-900*scale)/2,(Screen.height-610*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            Fill(new Rect(-6,-6,924,634),Ink);
            Fill(new Rect(0,0,900,610),Paper);
            Fill(new Rect(0,0,900,98),Ink);
            Fill(new Rect(0,0,15,98),Orange);
            Print(new Rect(36,8,610,78),page==Tab.Home?"PAUSED":page.ToString().ToUpperInvariant(),48,Paper,TextAnchor.MiddleLeft);
            Print(new Rect(649,10,224,74),SeaPrologue.Active?"ATLANTIC":forest?"THE WOODS":"ROCKWELL",24,Orange);
            if(page!=Tab.Home && Button(40,515,205,"<  BACK",Blue)){Back();return;}
            switch(page)
            {
                case Tab.Home:
                    if(Button(42,142,810,"RESUME",Orange))pause(false);
                    if(Button(42,236,390,"OPTIONS",Blue))page=Tab.Options;
                    if(Button(462,236,390,"CONTROLS",Blue))page=Tab.Controls;
                    if(Button(42,330,810,"OUTFITS",Blue))page=Tab.Outfits;
                    if(Button(42,463,810,"RETURN TO COVER",Paper))page=Tab.Exit;
                    Print(new Rect(50,542,800,48),"ESC   /   RESUME",19,Ink);
                    break;
                case Tab.Options:
                    Print(new Rect(48,154,345,60),"MASTER VOLUME",29,Ink,TextAnchor.MiddleLeft);
                    int delta=Button(420,154,82,"-",Blue)?-1:0;
                    if(Button(770,154,82,"+",Blue))delta=1;
                    if(delta!=0){
                        AudioListener.volume=Mathf.Clamp01(AudioListener.volume+.1f*delta);
                        PlayerPrefs.SetFloat("ComicMenu.MasterVolume",AudioListener.volume);
                        PlayerPrefs.Save();
                    }
                    Print(new Rect(512,154,247,60),Mathf.RoundToInt(AudioListener.volume*100)+"%",30,Ink);
                    Print(new Rect(48,268,345,60),"DISPLAY",29,Ink,TextAnchor.MiddleLeft);
                    if(Button(420,268,432,Screen.fullScreen?"FULLSCREEN":"WINDOWED",Blue)){
                        bool full=!Screen.fullScreen;
                        Screen.fullScreen=full;
                        PlayerPrefs.SetInt("ComicMenu.Fullscreen",full?1:0);
                        PlayerPrefs.Save();
                    }
                    var levels=QualitySettings.names;
                    int level=QualitySettings.GetQualityLevel();
                    Print(new Rect(48,382,345,60),"QUALITY",29,Ink,TextAnchor.MiddleLeft);
                    if(Button(420,382,432,levels[level].ToUpperInvariant(),Blue)){
                        level=(level+1)%levels.Length;
                        QualitySettings.SetQualityLevel(level);
                        PlayerPrefs.SetInt("ComicMenu.Quality",level);
                        PlayerPrefs.Save();
                    }
                    break;
                case Tab.Controls:
                    if(Button(42,122,85,"<",Orange))section=(section+guide.Length-1)%guide.Length;
                    if(Button(765,122,85,">",Orange))section=(section+1)%guide.Length;
                    var lines=guide[section];
                    Print(new Rect(137,122,610,58),lines[0],32,Ink);
                    float dy=294f/(lines.Length-1);
                    for(int i=1;i<lines.Length;i++)
                    {
                        float y=202+(i-1)*dy;
                        if(i%2==1)Fill(new Rect(42,y,812,dy),Blue);
                        int cut=lines[i].IndexOf("     ",System.StringComparison.Ordinal);
                        if(cut<0)Print(new Rect(46,y,800,dy),lines[i],23,Ink);
                        else{
                            Print(new Rect(50,y,282,dy),lines[i].Substring(0,cut),23,Ink);
                            Print(new Rect(350,y,495,dy),lines[i].Substring(cut+5),23,Ink,TextAnchor.MiddleLeft);
                        }
                    }
                    Print(new Rect(670,515,180,60),$"{section+1}  /  {guide.Length}",25,Ink);
                    break;
                case Tab.Outfits:
                    var inventory=UpgradeManager.Instance;
                    if(!inventory){Print(new Rect(55,210,790,85),"AVAILABLE IN ROCKWELL",28,Ink);break;}
                    bool cape=inventory.Wearing(UpgradeManager.Outfit.Cape);
                    bool explorer=forest?forest.WearsExplorer:inventory.Wearing(UpgradeManager.Outfit.Explorer);
                    Print(new Rect(45,133,810,58),"IRON GIANT",28,Ink);
                    if(Button(45,195,808,cape?"CAPE + S":"CLASSIC",Blue))Equip(UpgradeManager.Outfit.Cape,!cape,forest);
                    Print(new Rect(45,294,810,58),"HOGARTH",28,Ink);
                    if(Button(45,356,808,explorer?"FOREST EXPLORER":"CLASSIC",Blue))Equip(UpgradeManager.Outfit.Explorer,!explorer,forest);
                    Print(new Rect(45,436,808,48),"SELECT AN OUTFIT TO SWITCH",20,Ink);
                    break;
                case Tab.Exit:
                    Print(new Rect(45,200,810,65),"RETURN TO THE COMIC COVER?",33,Ink);
                    Print(new Rect(45,274,810,54),"PROGRESS RESUMES AT THE LAST CHECKPOINT.",22,Ink);
                    if(Button(390,515,460,"RETURN TO COVER",Orange) && SceneTransition.TryLoad("ComicMenuPrototype"))pause(false);
                    break;
            }
        }
        finally{GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;}
    }

    static void Equip(UpgradeManager.Outfit item,bool wear,ForestChapter forest)
    {
        var inventory=UpgradeManager.Instance;
        if(!inventory.Owns(item))inventory.Order(item,0,CurrencyManager.Instance);
        inventory.SetOutfit(item,wear);
        if(forest)forest.Dress(item,wear);
        var rig=Object.FindFirstObjectByType<RockwellPlayerRig>();
        if(rig)rig.Dress(item,wear);
    }
}

