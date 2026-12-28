using UnityEngine;
using UnityEngine.SceneManagement;

// Each slot owns its workshop inventory, wallet and story checkpoint.
public sealed class GameSlots : MonoBehaviour
{
    public enum Chapter { Empty, Atlantic, Forest, Rescue, Chase, Rockwell }
    public static Chapter Current { get; private set; }
    static int slot;
    static float elapsed, pending;
    static GameSlots clock;
    [SerializeField] int playingSlot;
    [SerializeField] bool testSession;
    void OnEnable()
    {
        if(playingSlot==0 || clock)return;
        clock=this;
        slot=playingSlot;
#if UNITY_EDITOR
        StoryArchive.Testing=testSession;
#endif
        Current=Read(slot);
        elapsed=PlayerPrefs.GetFloat(Wallet+"time");
    }
    static string Prefix(int id) => (StoryArchive.Testing ? "IG.test.slots." : "IG.slots.v1.") + id + ".";
    public static bool HasStorySlot => slot!=0;
    public static string Wallet => slot==0 ? "IG.workshop.v1." : Prefix(slot);
    public static bool ForestExplorer => !PlayerPrefs.HasKey(Wallet+"styled") ||
        (PlayerPrefs.GetInt(Wallet+"worn") & (int)UpgradeManager.Outfit.Explorer)!=0;

    public static bool Dressed(int id, UpgradeManager.Outfit outfit) =>
        (PlayerPrefs.GetInt(Prefix(id)+"worn") & (int)outfit)!=0;

    public static void ToggleCostume(int id, UpgradeManager.Outfit outfit)
    {
        if(id<1 || id>3 || Read(id)==Chapter.Empty || StoryArchive.Replay!=null)return;
        string key=Prefix(id);
        int bit=(int)outfit;
        // The two zero-cost costumes are also available at Dean's.
        PlayerPrefs.SetInt(key+"owned", PlayerPrefs.GetInt(key+"owned") | bit);
        PlayerPrefs.SetInt(key+"worn", PlayerPrefs.GetInt(key+"worn") ^ bit);
        if(outfit==UpgradeManager.Outfit.Explorer)PlayerPrefs.SetInt(key+"styled",1);
        PlayerPrefs.Save();
    }

    public static Chapter Read(int id) => (Chapter)PlayerPrefs.GetInt(Prefix(id)+"chapter");
    public static string Details(int id)
    {
        int seconds=(int)PlayerPrefs.GetFloat(Prefix(id)+"time");
        int found=PlayerPrefs.GetInt(Prefix(id)+"collected");
        return $"TIME {seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}   /   SCREWS {found}";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        slot=0;
        Current=Chapter.Empty;
        elapsed=pending=0;
        clock=null;
    }

    public static bool Open(int id,bool fresh)
    {
        if(id<1 || id>3 || SceneTransition.IsLoading || StoryArchive.Replay!=null) return false;
        var chapter=fresh?Chapter.Atlantic:Read(id);
        bool launched=chapter switch
        {
            Chapter.Atlantic=>SeaPrologue.Begin(),
            Chapter.Forest or Chapter.Rescue or Chapter.Chase=>ForestChapter.Begin(),
            Chapter.Rockwell=>SceneTransition.TryLoad(SeaPrologue.Scene),
            _=>false
        };
        if(!launched)return false;
        slot=id;
        if(fresh)
            foreach(string field in new[]{"owned","worn","styled","armor","equipped","flight","eyes","scrap","collected","time","railScrews"})
                PlayerPrefs.DeleteKey(Wallet+field);
        elapsed=PlayerPrefs.GetFloat(Wallet+"time");
        if(!clock)
        {
            clock=new GameObject("Story playtime").AddComponent<GameSlots>();
            DontDestroyOnLoad(clock.gameObject);
        }
        clock.playingSlot=slot;
        clock.testSession=StoryArchive.Testing;
        if(!UpgradeManager.Instance)new GameObject("Workshop inventory").AddComponent<UpgradeManager>();
        else UpgradeManager.Instance.Reload();
        if(CurrencyManager.Instance) CurrencyManager.Instance.Reload();
        Checkpoint(chapter);
        return true;
    }

    public static void Checkpoint(Chapter next)
    {
        if(slot==0 || StoryArchive.Replay!=null) return;
        Current=next;
        PlayerPrefs.SetInt(Wallet+"chapter",(int)next);
        Flush();
    }

    public static void Collected(int amount)
    {
        if(slot==0 || StoryArchive.Replay!=null) return;
        PlayerPrefs.SetInt(Wallet+"collected",PlayerPrefs.GetInt(Wallet+"collected")+amount);
        Flush();
    }

    static void Flush()
    {
        if(slot==0)return;
        PlayerPrefs.SetFloat(Wallet+"time",elapsed);
        PlayerPrefs.Save();
        pending=0;
    }

    void Update()
    {
        if(slot==0 || StoryArchive.Replay!=null)return;
        var scene=SceneManager.GetActiveScene().name;
        if(scene=="ComicMenuPrototype")
        {
            Flush();
            playingSlot=slot=0;
            Current=Chapter.Empty;
            return;
        }
        if(SceneTransition.IsLoading || scene!=SeaPrologue.Scene || Time.timeScale<=0 ||
           SeaPrologue.Paused || !Application.isFocused) return;
        elapsed+=Time.unscaledDeltaTime;
        pending+=Time.unscaledDeltaTime;
        if(pending>=5) Flush();
    }

    void OnApplicationPause(bool paused){if(paused)Flush();}
    void OnApplicationFocus(bool focused){if(!focused)Flush();}
    void OnApplicationQuit()=>Flush();
    void OnDisable()=>Flush();
}
