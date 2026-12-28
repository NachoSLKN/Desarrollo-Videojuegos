using System;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public class UpgradeManager : MonoBehaviour
{
    [Flags]
    public enum GiantVariant { Normal = 0, LeftArmWar = 1, RightArm = 2, Legs = 4, FullArmor = LeftArmWar | RightArm | Legs }

    public static UpgradeManager Instance { get; private set; }
    public GiantVariant Purchased { get; private set; }
    public GiantVariant CurrentVariant { get; private set; }
    public bool EyeLaserUnlocked { get; private set; }
    public bool FlightUnlocked => (Purchased & GiantVariant.Legs) != 0;

    // Only the active editor sandbox can override equipment. Shop ownership and Save stay unchanged.
#if UNITY_EDITOR
    static RockwellPlayerRig sandbox;
    static GiantVariant? trial;
    internal static void BeginTrial(RockwellPlayerRig player){
        if(sandbox!=player)trial=null;
        sandbox=player;
    }
    internal static bool TestingGear => sandbox && sandbox.isActiveAndEnabled && Application.isPlaying;
    internal static void Preview(GiantVariant parts){if(TestingGear)trial=parts & GiantVariant.FullArmor;}
    public static GiantVariant Equipped => TestingGear && trial.HasValue ? trial.Value :
        Instance ? Instance.CurrentVariant : GiantVariant.Normal;
#else
    internal static bool TestingGear=>false;
    public static GiantVariant Equipped => Instance ? Instance.CurrentVariant : GiantVariant.Normal;
#endif
    public static bool CanFireEyeLaser => TestingGear || (Instance && Instance.EyeLaserUnlocked);
    public static bool CanFly => TestingGear || (Instance && Instance.FlightUnlocked);
    public static bool HasArmor(GiantVariant part) => (Equipped & part) == part;

    public enum Outfit { Cape=1, Explorer=2 }
    public int Owned {get; private set;}
    public int Worn {get; private set;}
    public bool Owns(Outfit item)=>(Owned & (int)item)!=0;
    public bool Wearing(Outfit item)=>(Worn & (int)item)!=0;
    static string Key=>GameSlots.Wallet;
    public void SetOutfit(Outfit item,bool equip)
    {
        if(!Owns(item))return;
        if(item==Outfit.Explorer && !StoryArchive.Testing && StoryArchive.Replay==null)
            PlayerPrefs.SetInt(Key+"styled",1);
        Worn=equip? Worn | (int)item : Worn & ~(int)item;
        Save();
    }
    public bool Order(Outfit item,int cost,CurrencyManager wallet)
    {
        if(Owns(item))return false;
        if(cost>0 && (!wallet || !wallet.TrySpendScrap(cost)))return false;
        Owned |= (int)item;
        Save();
        return true;
    }
    void Save()
    {
        if(StoryArchive.Replay!=null || StoryArchive.Testing)return;
        PlayerPrefs.SetInt(Key+"owned",Owned);
        PlayerPrefs.SetInt(Key+"worn",Worn);
        PlayerPrefs.SetInt(Key+"armor",(int)Purchased);
        PlayerPrefs.SetInt(Key+"equipped",(int)CurrentVariant);
        PlayerPrefs.SetInt(Key+"flight",FlightUnlocked?1:0);
        PlayerPrefs.SetInt(Key+"eyes",EyeLaserUnlocked?1:0);
        PlayerPrefs.Save();
    }
    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Reload();
    }

    // Awake does not run again after an Editor assembly reload. Restore the
    // existing inventory before any modular renderer asks for its variant.
    private void OnEnable()
    {
        if(!Instance)Instance=this;
    }

    public void Reload()
    {
        Owned=PlayerPrefs.GetInt(Key+"owned") & 3;
        Worn=PlayerPrefs.GetInt(Key+"worn") & Owned;
        Purchased=(GiantVariant)PlayerPrefs.GetInt(Key+"armor") & GiantVariant.FullArmor;
        CurrentVariant=(GiantVariant)PlayerPrefs.GetInt(Key+"equipped") & Purchased;
        // Preserve existing flight purchases without automatically changing the selected suit.
        if(PlayerPrefs.GetInt(Key+"flight")==1)Purchased |= GiantVariant.Legs;
        EyeLaserUnlocked=PlayerPrefs.GetInt(Key+"eyes")==1;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void UnlockEyeLaser() {EyeLaserUnlocked=true;Save();}
    public void UnlockFlight() => UnlockAndEquip(CurrentVariant | GiantVariant.Legs);

    public void UnlockAndEquip(GiantVariant parts)
    {
        Purchased |= parts;
        CurrentVariant = parts;
        Save();
    }
}
