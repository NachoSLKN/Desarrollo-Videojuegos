using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class ComicMenuPrototype : MonoBehaviour
{
    [SerializeField] private Texture2D coverArt, paperArt, forestArt, giantArt;
    [SerializeField] private Texture2D editorialArt;
    [SerializeField] private Texture2D[] archivePrints;
    [SerializeField] private Texture2D controlsArt;
    [SerializeField] private InputActionAsset gameplayBindings;
    [SerializeField] private TMP_FontAsset coverFont;
    [SerializeField] private AudioClip pageFlip, captionClick;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private string encounterScene;
    [SerializeField, Tooltip("Verified project website URL, including https://.")]
    private string projectWebsiteUrl = "https://nachoslkn.github.io/Desarrollo-Videojuegos/UNITY/IRON%20GIANT/";
    [SerializeField, Tooltip("Absolute itch.io URL. Leave empty to show Coming Soon.")]
    private string itchIoUrl = "https://mrxragnar.itch.io/the-iron-giant";

    private const float PageWidth = 1024f;
    private const float PageHeight = 1536f;
    private const string VolumeKey = "ComicMenu.MasterVolume";
    private const string QualityKey = "ComicMenu.Quality";
    private const string FullscreenKey = "ComicMenu.Fullscreen";

    private static readonly Color Ink = new Color32(33, 31, 28, 255);
    private static readonly Color Paper = new Color32(249, 230, 187, 255);
    private static readonly Color Orange = new Color32(233, 155, 83, 255);
    private static readonly Color Blue = new Color32(156, 183, 183, 255);
    private static readonly Color NightInk = new Color32(36, 44, 47, 255);
    private static readonly Rect TitlePrint = new(4, 4, 300, 223);
    private static readonly Rect PublisherPrint = new(320, 4, 178, 192);
    private static readonly Rect IssuePrint = new(510, 4, 171, 175);
    private static readonly Rect CodePrint = new(695, 4, 98, 125);
    private static readonly Rect FamilyPrint = new(4, 252, 447, 114);
    private static readonly Rect BarcodePrint = new(480, 250, 130, 224);
    private static readonly Rect MoonPrint = new(625, 250, 135, 137);

    private enum PageId { PickSlot, Cover, NewGame, Continue, Options, Controls, Exit, Album, Films, Print, Outfits }
    private enum MenuState { Opening, Reading, Turning, EnteringForest, ForestPreview, LeavingForest }

    private sealed class Page
    {
        public RectTransform Root;
        public CanvasGroup Group;
        public UnityEngine.UI.Button First;
    }

    private readonly Dictionary<PageId, Page> pages = new();
    private PageId current=PageId.Cover;
    int selectedSlot;
    TextMeshProUGUI slotNotice;
    private RectTransform viewport, book, forestPanel;
    [SerializeField] private Texture2D newGameArt;
    private Texture2D EntryArt => newGameArt ? newGameArt : forestArt;
    private RawImage zoomArt;
    private RectTransform zoomMessage, zoomCaption;
    private TextMeshProUGUI exitNotice;
    private AudioSource sound;
    private EventSystem events;
    private MenuState state = MenuState.Opening;
    private InputSystemUIInputModule input;
    private GameObject coverSelection;
    private ScrollRect controlsScroll;
    private Vector2 fittedViewportSize;
    private CanvasGroup coverMasthead, coverPublication, coverCaptions;

    private void Awake()
    {
        var cameraObject = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
        cameraObject.transform.SetParent(transform, false);
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 0;
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;

        var canvasObject = new GameObject("ComicViewport", typeof(RectTransform),
            typeof(Canvas), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        viewport = (RectTransform)canvasObject.transform;

        book = Box("Book", viewport, 0, 0, PageWidth, PageHeight);
        book.anchorMin = book.anchorMax = book.pivot = new Vector2(.5f, .5f);
        book.anchoredPosition = Vector2.zero;
        book.gameObject.AddComponent<RectMask2D>();

        var inputObject = new GameObject("ComicInput", typeof(EventSystem), typeof(InputSystemUIInputModule));
        inputObject.transform.SetParent(transform, false);
        events = inputObject.GetComponent<EventSystem>();
        input = inputObject.GetComponent<InputSystemUIInputModule>();
        input.deselectOnBackgroundClick = false;

        RestoreSettings();
        PlayMenuMusic();
        CreateCover();
        CreateEncounter();
        CreateSaves(false);
        CreateSaves(true);
        CreateOptions();
        CreateOutfits();
        CreateControls();
        Collections();
        CreateExit();
        foreach (var pair in pages)
        {
            bool visible = pair.Key == PageId.Cover;
            pair.Value.Root.gameObject.SetActive(visible);
            SetInteraction(pair.Value, false);
        }
        Canvas.ForceUpdateCanvases();
        Fit();
    }

    private void PlayMenuMusic()
    {
        if (menuMusic == null)
            return;

        var music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.clip = menuMusic;
        music.loop = true;
        music.volume = .45f;
        music.Play();
    }

    private IEnumerator Start()
    {
        var cover = pages[PageId.Cover];
        yield return ComicMenuMotion.RevealCover(cover.Group, coverMasthead, coverPublication, coverCaptions);
        state = MenuState.Reading;
        SetInteraction(cover, true);
        events.SetSelectedGameObject(cover.First.gameObject);
        if(StoryArchive.TakeReturn())Navigate(PageId.Films);
    }

    private void Update()
    {
        Fit();

        if (state == MenuState.Reading && current == PageId.Controls && Keyboard.current is { } keyboard)
        {
            if (keyboard.pageDownKey.wasPressedThisFrame) controlsScroll.verticalNormalizedPosition -= .36f;
            if (keyboard.pageUpKey.wasPressedThisFrame) controlsScroll.verticalNormalizedPosition += .36f;
            controlsScroll.verticalNormalizedPosition = Mathf.Clamp01(controlsScroll.verticalNormalizedPosition);
        }
        if (input.cancel?.action?.WasPressedThisFrame() != true)
            return;
        if (state == MenuState.ForestPreview)
            StartCoroutine(ReturnFromForest());
        else if (state == MenuState.Reading && current != PageId.Cover)
            Navigate(current == PageId.Print ? PageId.Album : current is PageId.Controls or PageId.Album or PageId.Films or PageId.Outfits ? PageId.Options : PageId.Cover);
    }

    private void Fit(bool force = false)
    {
        Vector2 size = viewport.rect.size;
        if (size.x <= 0 || size.y <= 0 || (!force && size == fittedViewportSize))
            return;
        fittedViewportSize = size;
        float scale = Mathf.Min((size.x - 16) / PageWidth, (size.y - 16) / PageHeight);
        scale = Mathf.Max(.001f, scale);
        book.localScale = new Vector3(scale, scale, 1);
        if (state == MenuState.ForestPreview)
        {
            ComicMenuMotion.LayoutZoom(viewport, forestPanel, zoomArt, pages[PageId.NewGame].Group, 1);
            zoomCaption.localScale = Vector3.one * Mathf.Min(1, size.x / 760, size.y / 480);
        }
    }

    private Page CreatePage(PageId id)
    {
        var root = Box(id.ToString(), book, 0, 0, PageWidth, PageHeight);
        var page = new Page { Root = root, Group = root.gameObject.AddComponent<CanvasGroup>() };
        pages.Add(id, page);
        InkFill(Fill("PaperStock", root), Paper);
        Art(root, id == PageId.Cover ? coverArt : paperArt, 0, 0, PageWidth, PageHeight);
        if (id != PageId.Cover)
        {
            var furniture = Box("InteriorInk", root, 0, 0, PageWidth, PageHeight);
            InkFill(Box("Spine", furniture, 0, 0, 13, PageHeight), Ink);
            InkFill(Box("SpineRule", furniture, 21, 0, 3, PageHeight), Orange);
            InkFill(Box("TopRule", furniture, 58, 66, 908, 5), Ink);
            InkFill(Box("BottomRule", furniture, 58, 1460, 908, 5), Ink);
            InkFill(Box("BottomFineRule", furniture, 58, 1473, 908, 2), Ink);
        }
        return page;
    }

    private void CreateCover()
    {
        Page page = CreatePage(PageId.Cover);
        InkFill(Box("MastheadField", page.Root, 49, 18, 951, 181), NightInk);
        var masthead = Box("Masthead", page.Root, 0, 0, PageWidth, 199);
        coverMasthead = masthead.gameObject.AddComponent<CanvasGroup>();
        coverMasthead.blocksRaycasts = false;
        var publication = Box("PublicationMarks", masthead, 0, 0, PageWidth, 199);
        coverPublication = publication.gameObject.AddComponent<CanvasGroup>();
        EditorialPrint(publication, "PublisherMark", PublisherPrint, 72, 53, 105);
        EditorialPrint(publication, "SuperTeamMasthead", FamilyPrint, 192, 84, 179);
        EditorialPrint(publication, "IssueAndPrice", IssuePrint, 762, 62, 100);
        EditorialPrint(publication, "ComicsCodeSeal", CodePrint, 889, 60, 85);
        EditorialPrint(masthead, "IllustratedTitle", TitlePrint, 397, 12, 251);
        InkFill(Box("PublisherRule", publication, 380, 52, 2, 114), Blue);
        InkFill(Box("IssueRule", publication, 720, 52, 2, 114), Blue);
        InkFill(Box("MastheadRule", masthead, 49, 199, 951, 4), Paper);
        InkFill(Box("MastheadHairline", masthead, 49, 207, 951, 2), Ink);

        var captions = Box("InteractiveCaptions", page.Root, 0, 0, PageWidth, PageHeight);
        coverCaptions = captions.gameObject.AddComponent<CanvasGroup>();

        var newGame = Caption(page, "NEW GAME", 75, 216, 452, 69,
            () => Navigate(PageId.PickSlot), Orange, .9f, coverCaption: true);
        var continueGame = Caption(page, "CONTINUE", 550, 216, 393, 67,
            () => Navigate(PageId.Continue), Paper, -.8f, coverCaption: true);
        var options = Caption(page, "OPTIONS", 102, 291, 426, 61,
            () => Navigate(PageId.Options), Blue, -.8f, coverCaption: true);
        var exit = Caption(page, "EXIT", 550, 291, 356, 61,
            () => Navigate(PageId.Exit), Paper, 1.1f, coverCaption: true);
        newGame.transform.SetParent(captions, false);
        continueGame.transform.SetParent(captions, false);
        options.transform.SetParent(captions, false);
        exit.transform.SetParent(captions, false);
        MapCaption(newGame, right: continueGame, down: options);
        MapCaption(continueGame, left: newGame, down: exit);
        MapCaption(options, right: exit, up: newGame);
        MapCaption(exit, left: options, up: continueGame);
    }

    private void EditorialPrint(RectTransform parent, string name, Rect source, float x, float y, float width)
    {
        if (editorialArt == null)
            return;

        var stamp = Box(name, parent, x, y, width, width * source.height / source.width)
            .gameObject.AddComponent<RawImage>();
        stamp.texture = editorialArt;
        stamp.uvRect = new Rect(source.x / editorialArt.width, 1 - source.yMax / editorialArt.height,
            source.width / editorialArt.width, source.height / editorialArt.height);
        stamp.raycastTarget = false;
    }

    private static void MapCaption(UnityEngine.UI.Button caption, Selectable left = null,
        Selectable right = null, Selectable up = null, Selectable down = null)
    {
        caption.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = left,
            selectOnRight = right,
            selectOnUp = up,
            selectOnDown = down
        };
    }

    private void CreateEncounter()
    {
        Page page = CreatePage(PageId.NewGame);
        Heading(page, "PROLOGUE  /  ROCKWELL COAST", "THE ENCOUNTER");
        Panel(page.Root, 58, 274, 908, 514, Ink);
        forestPanel = Art(page.Root, EntryArt, 64, 280, 896, 502);
        InkFill(Box("ForestCaptionShadow", page.Root, 87, 320, 425, 67), Ink);
        Panel(page.Root, 80, 313, 425, 67, Ink);
        Label(page.Root, "ROCKWELL, MAINE • 1957", 88, 317, 409, 57, 28, Paper);
        slotNotice=Label(page.Root,"",58,1250,908,76,32,Ink,TextAlignmentOptions.Left);
        var enter = Caption(page, "SET SAIL", 433, 682, 504, 79,
            EntryArt != null ? EnterForest : null, Orange, coverCaption: true,
            panelHitArea: new Rect(64, 280, 896, 502));
        Panel(page.Root, 58, 831, 414, 415, Blue);
        Panel(page.Root, 487, 831, 479, 415, NightInk);
        EditorialPrint(page.Root, "MoonOverWoods", MoonPrint, 545, 853, 106);
        Art(page.Root, giantArt, 495, 851, 463, 385, contain: true);
        InkFill(Box("NarrationRule", page.Root, 92, 946, 320, 3), Ink);
        Label(page.Root, "DEEP IN THE WOODS", 92, 873, 341, 69, 32, Ink, TextAlignmentOptions.Left);
        Label(page.Root, "Hogarth follows a sound through the trees.", 92, 972, 333, 189, 41, Ink,
            TextAlignmentOptions.Left);
        var back = Back(page);
        MapCaption(enter, down: back);
        MapCaption(back, up: EntryArt != null ? enter : null);
    }

    void CreateSaves(bool fresh)
    {
        Page page=CreatePage(fresh?PageId.PickSlot:PageId.Continue);
        Heading(page,fresh?"CHOOSE A SAVE SLOT":"SAVED GAMES",fresh?"NEW GAME":"CONTINUE");
        for(int i=0;i<3;i++)
        {
            int id=i+1;
            var chapter=GameSlots.Read(id);
            bool used=chapter!=GameSlots.Chapter.Empty;
            float y=287+306*i;
            Panel(page.Root,58,y,908,270,Paper);
            Panel(page.Root,66,y+8,246,254,NightInk);
            if(archivePrints!=null && i<archivePrints.Length)
                Art(page.Root,archivePrints[i],72,y+14,234,242);
            InkFill(Box("SlotDivider",page.Root,326,y+21,3,226),Ink);
            Label(page.Root,$"SLOT {id}",354,y+10,565,56,39,Ink,TextAlignmentOptions.Left);
            string title=chapter switch
            {
                GameSlots.Chapter.Atlantic=>"PROLOGUE / ATLANTIC",
                GameSlots.Chapter.Forest=>"CH. 1 / FOREST",
                GameSlots.Chapter.Rescue=>"CH. 1 / POWER STATION",
                GameSlots.Chapter.Chase=>"CH. 1 / CHASE",
                GameSlots.Chapter.Rockwell=>"CH. 2 / ROCKWELL",
                _=>"EMPTY SLOT"
            };
            Label(page.Root,title,354,y+66,588,50,33,Ink,TextAlignmentOptions.Left);
            Label(page.Root,GameSlots.Details(id),354,y+119,588,45,28,NightInk,TextAlignmentOptions.Left);
            Action select=null;
            if(fresh) select=()=>{
                selectedSlot=id;
                slotNotice.text=used?$"SET SAIL WILL REPLACE SLOT {id}":$"SAVING TO SLOT {id}";
                Navigate(PageId.NewGame);
            };
            else if(used) select=()=>GameSlots.Open(id,false);
            Caption(page,fresh?(used?"REPLACE":"SELECT"):"CONTINUE",354,y+182,362,63,select,used?Orange:Blue);
        }
        Back(page);
    }

    readonly List<Texture2D> prints = new();
    RawImage enlargement;
    string selectedPrint;
    void OnDestroy(){foreach(var image in prints)if(image)Destroy(image);}
    void Collections()
    {
        var album=CreatePage(PageId.Album);
        var cinema=CreatePage(PageId.Films);
        var detail=CreatePage(PageId.Print);
        Heading(album,"THE ROCKWELL ARCHIVE","PHOTO ALBUM");
        Heading(cinema,"THE ROCKWELL ARCHIVE","CINEMATICS");
        Heading(detail,"CONTACT SHEET","DARKROOM");
        Panel(detail.Root,54,340,918,520,Ink);
        enlargement=Box("Original",detail.Root,61,347,904,506).gameObject.AddComponent<RawImage>();
        void Frame(float zoom){
            StoryArchive.Edit(selectedPrint,zoom);
            float w=1/zoom;
            enlargement.uvRect=new Rect((1-w)/2,(1-w)/2,w,w);
        }
        Caption(detail,"ZOOM",65,950,410,83,()=>Frame(Mathf.Min(1.8f,StoryArchive.Zoom(selectedPrint)+.2f)),Orange);
        Caption(detail,"RESET",515,950,420,83,()=>Frame(1),Blue);
        Arrow(detail,65,1350,()=>Navigate(PageId.Album));
        int row=0;
        foreach(var entry in StoryArchive.Entries)
        {
            float y=256+row++*154;
            int stage=StoryArchive.Stage(entry.id);
            var image=StoryArchive.Read(entry.id);
            if(image)prints.Add(image);
            foreach(var sheet in new[]{album,cinema})
            {
                Panel(sheet.Root,58,y,900,150,NightInk);
                Label(sheet.Root,entry.title,487,y+1,440,43,33,Paper);
                Label(sheet.Root,entry.description,487,y+40,440,54,23,Paper);
                if(image)Art(sheet.Root,image,124,y+4,252,142,true);
                else Label(sheet.Root,"#0"+row,124,y+4,252,142,100,Orange);
            }
            if(stage==0 || (stage>=2&&!image))Label(album.Root,stage==0?"LOCKED":"UNREADABLE",487,y+94,440,52,32,Orange);
            else{
                var action=Caption(album,stage==1?"DEVELOP":"VIEW",490,y+94,420,52,()=>{
                    if(StoryArchive.Stage(entry.id)==1){
                        StoryArchive.Mark(entry.id,2);
                        image=StoryArchive.Read(entry.id);
                        if(!image)return;
                        prints.Add(image);
                        Art(album.Root,image,124,y+4,252,142,true);
                        Art(cinema.Root,image,124,y+4,252,142,true);
                    }
                    selectedPrint=entry.id;
                    enlargement.texture=image;
                    Frame(StoryArchive.Zoom(selectedPrint));
                    StoryArchive.Mark(selectedPrint,3);
                    Navigate(PageId.Print);
                },Orange);
                action.onClick.AddListener(()=>action.GetComponentInChildren<TextMeshProUGUI>().text="VIEW");
            }
            if(StoryArchive.Open(entry))Caption(cinema,"REPLAY",490,y+94,420,52,()=>StoryArchive.Play(entry),Orange);
            else Label(cinema.Root,"LOCKED",487,y+94,440,52,32,Orange);
        }
        foreach(var sheet in new[]{album,cinema})
            Arrow(sheet,58,1350,()=>Navigate(PageId.Options));
    }


    private void CreateOutfits()
    {
        var page=CreatePage(PageId.Outfits);
        Heading(page,"CHARACTER CUSTOMIZATION","OUTFITS");
        Label(page.Root,"IRON GIANT   /   CAPE AND S",58,275,908,64,37,Ink);
        Label(page.Root,"HOGARTH   /   FOREST EXPLORER",58,345,908,64,37,Ink);
        Label(page.Root,"Blue jacket, pilot helmet, goggles, flashlight and toy rifle",58,414,908,88,28,Ink);
        for(int i=1;i<=3;i++)
        {
            int id=i;
            float y=530+260*(id-1);
            Panel(page.Root,58,y,908,235,NightInk);
            bool empty=GameSlots.Read(id)==GameSlots.Chapter.Empty;
            Label(page.Root,"SLOT "+id+(empty?"    /    EMPTY":"    /    GIANT                  HOGARTH"),82,y+12,860,78,32,Paper);
            if(empty)
            {
                Label(page.Root,"Start a game to choose outfits.",84,y+104,855,86,32,Paper);
                continue;
            }
            void Choice(UpgradeManager.Outfit item,float x,string name,Color color)
            {
                string Title()=>GameSlots.Dressed(id,item)?name:"CLASSIC";
                TextMeshProUGUI label=null;
                var button=Caption(page,Title(),x,y+100,405,94,()=>{
                    GameSlots.ToggleCostume(id,item);
                    label.text=Title();
                },color);
                label=button.GetComponentInChildren<TextMeshProUGUI>();
            }
            Choice(UpgradeManager.Outfit.Cape,84,"CAPE + S",Orange);
            Choice(UpgradeManager.Outfit.Explorer,530,"EXPLORER",Blue);
        }
        Arrow(page,58,1350,()=>Navigate(PageId.Options));
    }

    private void CreateOptions()
    {
        Page page = CreatePage(PageId.Options);
        Heading(page, "GAME SETTINGS", "OPTIONS");
        Panel(page.Root, 58, 282, 908, 310, Blue);
        Label(page.Root, "AUDIO", 92, 301, 800, 70, 52, Ink, TextAlignmentOptions.Left);
        InkFill(Box("AudioRule", page.Root, 92, 375, 833, 3), Ink);
        Label(page.Root, "Master volume", 92, 386, 475, 62, 39, Ink, TextAlignmentOptions.Left);
        var (volumeDown, volumeUp) = Stepper(page, 481, () => $"{Mathf.RoundToInt(AudioListener.volume * 100)}%", direction =>
        {
            AudioListener.volume = Mathf.Clamp01(AudioListener.volume + direction * .1f);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            PlayerPrefs.Save();
        });
        Panel(page.Root, 58, 631, 908, 667, Paper);
        Panel(page.Root, 762, 660, 167, 162, NightInk);
        Art(page.Root, giantArt, 769, 669, 153, 144, contain: true);
        Label(page.Root, "DISPLAY", 92, 652, 574, 80, 52, Ink, TextAlignmentOptions.Left);
        Label(page.Root, "Screen mode", 92, 759, 570, 63, 39, Ink, TextAlignmentOptions.Left);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        TextMeshProUGUI modeLabel = null;
        var modeButton = Caption(page, fullscreen ? "FULLSCREEN" : "WINDOWED", 100, 843, 555, 77, () =>
        {
            fullscreen = !fullscreen;
#if !UNITY_EDITOR
            Screen.fullScreen = fullscreen;
#endif
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            modeLabel.text = fullscreen ? "FULLSCREEN" : "WINDOWED";
        }, Orange, coverCaption: true);
        modeButton.gameObject.name = "ScreenMode";
        modeLabel = modeButton.GetComponentInChildren<TextMeshProUGUI>();
        Label(page.Root, "Quality", 92, 1002, 570, 63, 39, Ink, TextAlignmentOptions.Left);
        InkFill(Box("DisplayRule", page.Root, 92, 983, 833, 3), Ink);
        string[] qualityLevels = QualitySettings.names;
        bool canChangeQuality = qualityLevels.Length > 1;
        var (qualityDown, qualityUp) = Stepper(page, 1094, () => qualityLevels[QualitySettings.GetQualityLevel()], direction =>
        {
            int length = qualityLevels.Length;
            int index = (QualitySettings.GetQualityLevel() + direction + length) % length;
            QualitySettings.SetQualityLevel(index);
            PlayerPrefs.SetInt(QualityKey, index);
            PlayerPrefs.Save();
        }, canChangeQuality);
        var website = Caption(page, "VISIT PROJECT WEBSITE", 58, 1307, 404, 58,
            OpenProjectWebsite, Orange, coverCaption: true);
        var websiteLabel = website.GetComponentInChildren<TextMeshProUGUI>();
        websiteLabel.enableAutoSizing = true;
        websiteLabel.fontSizeMin = 20;
        websiteLabel.fontSizeMax = 36;
        bool itchAvailable = TryGetWebsite(itchIoUrl, out var itchUrl) &&
            (itchUrl.Host.Equals("itch.io", StringComparison.OrdinalIgnoreCase) ||
             itchUrl.Host.EndsWith(".itch.io", StringComparison.OrdinalIgnoreCase));
        var itch = Caption(page, "VISIT ITCH.IO", 488, 1307, 404, 58,
            itchAvailable ? () => Application.OpenURL(itchUrl.AbsoluteUri) : null, Blue, coverCaption: true);
        var itchLabel = itch.GetComponentInChildren<TextMeshProUGUI>();
        itchLabel.fontSizeMax = 36;
        if (!itchAvailable)
        {
            itchLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 35);
            itchLabel.fontSizeMax = 31;
            Label((RectTransform)itchLabel.rectTransform.parent, "COMING SOON", 52, 35, 326, 23, 19,
                Color.Lerp(Paper, Blue, .5f)).fontStyle = FontStyles.Bold | FontStyles.Italic;
        }

        var photos=Caption(page,"PHOTO ALBUM",58,1299,440,64,()=>Navigate(PageId.Album),Orange);
        var films=Caption(page,"CINEMATICS",540,1299,385,64,()=>Navigate(PageId.Films),Blue);
        var controls = Caption(page, "CONTROLS", 540, 1374, 385, 77,
            () => Navigate(PageId.Controls), Orange, coverCaption: true);
        var outfits=Caption(page,"OUTFITS",164,1374,334,77,()=>Navigate(PageId.Outfits),Orange);
        var back = Back(page, 1374);
        MapCaption(volumeDown, right: volumeUp, down: modeButton);
        MapCaption(volumeUp, left: volumeDown, down: modeButton);
        MapCaption(modeButton, up: volumeDown, down: canChangeQuality ? qualityDown : website);
        if (canChangeQuality)
        {
            MapCaption(qualityDown, right: qualityUp, up: modeButton, down: website);
            MapCaption(qualityUp, left: qualityDown, up: modeButton, down: itchAvailable ? itch : website);
        }
        MapCaption(website, right: itchAvailable ? itch : null, up: canChangeQuality ? qualityDown : modeButton,
            down: photos);
        if (itchAvailable)
            MapCaption(itch, left: website, up: canChangeQuality ? qualityUp : modeButton, down: films);
        MapCaption(photos,right:films,up:website,down:outfits);
        MapCaption(films,left:photos,up:itchAvailable?itch:website,down:controls);
        MapCaption(controls, left: outfits, up: films);
        MapCaption(outfits,left:back,right:controls,up:photos);
        MapCaption(back, right: outfits, up: photos);
    }

    private void CreateControls()
    {
        Page page = CreatePage(PageId.Controls);
        Heading(page, "OPTIONS", "CONTROLS");
        float top = 282;
        if (controlsArt)
        {
            Panel(page.Root, 58, top, 908, 205, NightInk);
            Art(page.Root, controlsArt, 67, top + 8, 890, 189, contain: true);
            top = 501;
        }
        Panel(page.Root, 58, top, 908, 1310 - top, Blue);
        var viewport = Box("Controls viewport", page.Root, 71, top + 15, 882, 1277 - top);
        var hitArea = viewport.gameObject.AddComponent<Image>();
        hitArea.color = new Color(0, 0, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        controlsScroll = viewport.gameObject.AddComponent<ScrollRect>();
        controlsScroll.viewport = viewport;
        controlsScroll.horizontal = false;
        controlsScroll.movementType = ScrollRect.MovementType.Clamped;
        controlsScroll.scrollSensitivity = 68;
        var body = Box("Bindings", viewport, 0, 0, 882, 1);
        controlsScroll.content = body;
        float y = 16;
        foreach (var section in GameControls.Sections(gameplayBindings))
        {
            var lines = section.Split('\n');
            float height = 68 + (lines.Length - 1) * 47;
            Panel(body, 11, y, 860, height, Paper);
            Panel(body,11,y,860,55,NightInk);
            Label(body, lines[0], 32, y + 3, 818, 48, 35, Orange, TextAlignmentOptions.Left);
            for (int i = 1; i < lines.Length; i++)
                Label(body, lines[i], 32, y + 55 + (i - 1) * 47, 812, 46, 31, Ink, TextAlignmentOptions.Left);
            y += height + 13;
        }
        body.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, y);
        Label(page.Root, "MOUSE WHEEL  /  PAGE UP & DOWN", 59, 1314, 907, 45, 28, Ink);
        Arrow(page,58,1374,()=>Navigate(PageId.Options));
    }

    private void OpenProjectWebsite()
    {
        if (!TryGetWebsite(projectWebsiteUrl, out var url))
        {
            Debug.LogWarning("Set a valid Project Website Url on the comic menu in the Inspector.", this);
            return;
        }

        Application.OpenURL(url.AbsoluteUri);
    }

    private static bool TryGetWebsite(string value, out Uri url) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out url) &&
        (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp);

    private void CreateExit()
    {
        Page page = CreatePage(PageId.Exit);
        Heading(page, "CLOSE THE COMIC?", "THE END?");
        Panel(page.Root, 58, 284, 908, 936, Ink);
        Art(page.Root, forestArt, 65, 291, 894, 921);
        Art(page.Root, giantArt, 206, 347, 613, 540, contain: true);
        InkFill(Box("ExitInkBand", page.Root, 65, 1026, 894, 186), NightInk);
        InkFill(Box("ExitFineRule", page.Root, 65, 1026, 894, 4), Paper);
        var cancel = Caption(page, "NO, RETURN", 137, 1060, 751, 89, () => Navigate(PageId.Cover),
            Orange, -1, coverCaption: true);
        var confirm = Caption(page, "YES, EXIT", 307, 1320, 410, 88, ConfirmExit, Paper, coverCaption: true);
        MapCaption(cancel, down: confirm);
        MapCaption(confirm, up: cancel);
        exitNotice = Label(page.Root, "", 72, 1223, 880, 80, 33, Ink);
    }

    private static void RestoreSettings()
    {
        if (PlayerPrefs.HasKey(VolumeKey))
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey));
        if (PlayerPrefs.HasKey(QualityKey))
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(QualityKey), 0, QualitySettings.names.Length - 1));
#if !UNITY_EDITOR
        if (PlayerPrefs.HasKey(FullscreenKey))
            Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) != 0;
#endif
    }

    private (UnityEngine.UI.Button decrease, UnityEngine.UI.Button increase) Stepper(
        Page page, float y, Func<string> value, Action<int> change, bool adjustable = true)
    {
        Panel(page.Root, 99, y, 789, 73, Ink);
        var label = Label(page.Root, value(), 210, y + 3, 566, 67, 37, Paper);
        var decrease = Caption(page, "‹", 103, y + 4, 101, 65,
            adjustable ? () => { change(-1); label.text = value(); } : null, Orange);
        var increase = Caption(page, "›", 783, y + 4, 101, 65,
            adjustable ? () => { change(1); label.text = value(); } : null, Orange);
        return (decrease, increase);
    }

    private void ConfirmExit()
    {
#if UNITY_EDITOR
        exitNotice.text = "Exit confirmed • Unity Editor preview";
#else
        Application.Quit();
#endif
    }

    private UnityEngine.UI.Button Back(Page page, float y = 1351) =>
        Arrow(page,58,y,()=>Navigate(PageId.Cover));

    UnityEngine.UI.Button Arrow(Page page,float x,float y,Action action,float size=82)
    {
        var root=Box("Back",page.Root,x,y,size,size);
        var tile=ControlTile.Make(root,ControlTile.Key.Left,Vector2.zero,size).GetComponent<ControlTile>();
        tile.raycastTarget=true;
        var button=tile.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic=tile;
        var tint=button.colors;
        tint.highlightedColor=tint.selectedColor=Orange;
        tint.pressedColor=Blue;
        button.colors=tint;
        button.onClick.AddListener(()=>{if(captionClick)sound.PlayOneShot(captionClick);action();});
        page.First??=button;
        return button;
    }

    private void Heading(Page page, string kicker, string title)
    {
        Label(page.Root, kicker, 58, 95, 908, 54, 33, Ink, TextAlignmentOptions.Left).characterSpacing = 3;
        var headline = Label(page.Root, title, 58, 148, 908, 106, 92, Ink, TextAlignmentOptions.Left);
        headline.fontStyle = FontStyles.Bold | FontStyles.Italic;
        if (coverFont != null)
        {
            headline.font = coverFont;
            headline.fontStyle = FontStyles.Normal;
        }
        headline.textWrappingMode = TextWrappingModes.NoWrap;
        EditorialPrint(page.Root, "IssueColophon", BarcodePrint, 917, 1354, 43);
    }

    private void Navigate(PageId destination)
    {
        if (state != MenuState.Reading || current == destination)
            return;
        if (current == PageId.Cover)
            coverSelection = events.currentSelectedGameObject;
        if (destination == PageId.Exit)
            exitNotice.text = string.Empty;
        StartCoroutine(TurnTo(destination));
    }

    private IEnumerator TurnTo(PageId destination)
    {
        state = MenuState.Turning;
        var outgoing = pages[current];
        var incoming = pages[destination];
        SetInteraction(outgoing, false);
        SetInteraction(incoming, false);
        events.SetSelectedGameObject(null);
        if (pageFlip != null)
            sound.PlayOneShot(pageFlip);
        yield return ComicMenuMotion.Turn(outgoing.Root, incoming.Root, destination == PageId.Cover, Paper);
        current = destination;
        SetInteraction(incoming, true);
        events.SetSelectedGameObject(destination == PageId.Cover && coverSelection != null
            ? coverSelection : incoming.First.gameObject);
        state = MenuState.Reading;
    }

    private void EnterForest()
    {
        if (state == MenuState.Reading && current == PageId.NewGame && EntryArt != null)
            StartCoroutine(ZoomIntoForest());
    }

    private IEnumerator ZoomIntoForest()
    {
        state = MenuState.EnteringForest;
        var page = pages[PageId.NewGame];
        SetInteraction(page, false);
        events.SetSelectedGameObject(null);
        Canvas.ForceUpdateCanvases();
        zoomArt = Art(viewport, EntryArt, 0, 0, 0, 0).GetComponent<RawImage>();
        var image = zoomArt.rectTransform;
        image.anchorMin = image.anchorMax = image.pivot = new Vector2(.5f, .5f);
        ComicMenuMotion.LayoutZoom(viewport, forestPanel, zoomArt, page.Group, 0);
        yield return ComicMenuMotion.Zoom(viewport, forestPanel, zoomArt, page.Group, false);

        if (GameSlots.Open(selectedSlot,true)) yield break;

        zoomMessage = Fill("EncounterPrototype", viewport);
        var caption = zoomCaption = Box("ChapterStatus", zoomMessage, 0, 0, 700, 160);
        caption.anchorMin = caption.anchorMax = new Vector2(.5f, .08f);
        caption.pivot = new Vector2(.5f, 0);
        caption.anchoredPosition = Vector2.zero;
        Panel(caption, 0, 0, 700, 160, Paper);
        Label(caption, "CHAPTER ONE • FOREST PREVIEW", 18, 12, 664, 49, 28, Ink);
        string status = string.IsNullOrWhiteSpace(encounterScene)
            ? "Chapter 1 gameplay is unavailable."
            : "Chapter 1 could not be opened.";
        Label(caption, status, 18, 56, 664, 40, 23, Ink);
        var preview = new Page { Root = caption };
        var back = Arrow(preview,322,101,()=>StartCoroutine(ReturnFromForest()),55);
        state = MenuState.ForestPreview;
        Fit(force: true);
        events.SetSelectedGameObject(back.gameObject);
    }

    private IEnumerator ReturnFromForest()
    {
        if (state != MenuState.ForestPreview)
            yield break;
        state = MenuState.LeavingForest;
        var message = zoomMessage;
        zoomMessage = null;
        message.gameObject.SetActive(false);
        Destroy(message.gameObject);
        events.SetSelectedGameObject(null);
        var page = pages[PageId.NewGame];
        yield return ComicMenuMotion.Zoom(viewport, forestPanel, zoomArt, page.Group, true);
        zoomArt.gameObject.SetActive(false);
        Destroy(zoomArt.gameObject);
        SetInteraction(page, true);
        events.SetSelectedGameObject(page.First.gameObject);
        state = MenuState.Reading;
    }

    private static void SetInteraction(Page page, bool active)
    {
        page.Group.interactable = active;
        page.Group.blocksRaycasts = active;
    }

    private UnityEngine.UI.Button Caption(Page page, string text, float x, float y, float width, float height,
        Action action, Color color, float tilt = 0, bool coverCaption = false, Rect? panelHitArea = null)
    {
        var root = Box(text, page.Root, x, y, width, height);
        root.localRotation = Quaternion.Euler(0, 0, tilt);
        InkFill(Box("InkShadow", root, 7, 8, width, height), Ink);
        var print = coverCaption ? Box("CaptionInk", root, 0, 0, width, height) : root;
        var border = InkFill(Box("Outline", print, 0, 0, width, height), Ink);
        var face = InkFill(Box("PrintedCaption", print, 4, 4, width - 8, height - 8), color);
        // A disabled Selectable still exposes ISelectHandler to the input module.
        // Let clicks pass through so empty slots cannot clear keyboard focus.
        var hitArea = coverCaption ? InkFill(root, Color.clear) : border;
        hitArea.raycastTarget = action != null;
        if (panelHitArea is Rect panel && action != null)
            InkFill(Box("PanelHitArea", root, panel.x - x, panel.y - y, panel.width, panel.height),
                Color.clear).raycastTarget = true;
        float leftInset = coverCaption ? 52 : 9;
        float rightInset = coverCaption ? 26 : 9;
        var label = Label(print, text, leftInset, 0, width - leftInset - rightInset, height,
            Mathf.Min(coverCaption ? 55 : 42, height * .67f), Ink);
        label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        UnityEngine.UI.Image focusMark = null;
        if (coverCaption)
        {
            label.characterSpacing = 2;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var diamond = Box("FocusMark", print, 24, height * .5f - 9, 13, 13);
            diamond.localRotation = Quaternion.Euler(0, 0, 45);
            focusMark = InkFill(diamond, Color.clear);
        }
        var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hitArea;
        button.transition = Selectable.Transition.None;
        button.interactable = action != null;
        if (action == null)
            button.navigation = new Navigation { mode = Navigation.Mode.None };

        var feedback = root.gameObject.AddComponent<ComicCaptionFeedback>();
        feedback.Configure(events, button, border, face, label, color, Ink, Paper, Orange, Blue,
            coverCaption ? print : null, focusMark);

        if (action != null)
        {
            page.First ??= button;
            button.onClick.AddListener(() =>
            {
                if (captionClick != null)
                    sound.PlayOneShot(captionClick);
                action();
            });
        }
        return button;
    }

    internal static RectTransform Box(string name, RectTransform parent, float x, float y, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static RectTransform Fill(string name, RectTransform parent)
    {
        var rect = Box(name, parent, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static UnityEngine.UI.Image InkFill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Panel(RectTransform parent, float x, float y, float width, float height, Color color)
    {
        var root = Box("InkPanel", parent, x, y, width, height);
        InkFill(root, Ink);
        InkFill(Box("Print", root, 5, 5, width - 10, height - 10), color);
    }

    private static RectTransform Art(RectTransform parent, Texture2D texture, float x, float y,
        float width, float height, bool contain = false)
    {
        if (contain && texture != null)
        {
            float scale = Mathf.Min(width / texture.width, height / texture.height);
            float fittedWidth = texture.width * scale;
            float fittedHeight = texture.height * scale;
            x += (width - fittedWidth) * .5f;
            y += (height - fittedHeight) * .5f;
            width = fittedWidth;
            height = fittedHeight;
        }
        var rect = Box(texture != null ? texture.name : "Artwork", parent, x, y, width, height);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.enabled = texture != null;
        image.raycastTarget = false;
        ComicMenuMotion.CropToFill(image, rect.sizeDelta);
        return rect;
    }

    private static TextMeshProUGUI Label(RectTransform parent, string text, float x, float y,
        float width, float height, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var label = Box("Lettering", parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.fontSize = size;
        label.fontSizeMax = size;
        label.fontSizeMin = size * .52f;
        label.enableAutoSizing = true;
        label.fontStyle = FontStyles.Bold;
        label.alignment = align;
        label.raycastTarget = false;
        return label;
    }
}


