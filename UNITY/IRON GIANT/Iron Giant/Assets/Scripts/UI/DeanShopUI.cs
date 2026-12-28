using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Armor = UpgradeManager.GiantVariant;

public class DeanShopUI : MonoBehaviour
{
    public enum Offer { Base, EyeLaser, LeftArm, RightArm, Legs, FullArmor, Flight, Cape, Explorer, Repair, BothArms, PlasmaLegs, MissileLegs }

    [SerializeField, Min(0)] private int leftArmPrice;
    [SerializeField, Min(0)] private int plasmaPrice;
    [SerializeField, Min(0)] private int legPrice;
    [SerializeField, Min(0)] private int eyeLaserPrice;
    [SerializeField, Min(0)] private int flightPrice;
    [SerializeField] private TMP_Text selectedUpgradeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button buyButton;
    private const string Destination = SeaPrologue.Scene;

    [SerializeField,Min(0)] private int capePrice, explorerPrice, repairPrice;
    private static float condition=1;
    public bool CanRepair => selected == Offer.Repair && buyButton.interactable;
    public static float ConsumeCondition()
    {
        float value=condition;
        condition=1;
        return value;
    }
    private Offer selected;
    private static string giantReturnScene;
    static Offer? pendingReveal;
    internal static UpgradeManager.GiantVariant ArrivalParts {get; private set;}
    internal static Offer? TakeReveal(){
        var value=pendingReveal;
        pendingReveal=null;
        return value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetVisit()
    {
        pendingReveal=null;
        ArrivalParts=UpgradeManager.GiantVariant.Normal;
        condition=1;
        giantReturnScene = null;
    }

    internal static bool ConsumeGiantReturn(string scene)
    {
        if (giantReturnScene != scene) return false;
        giantReturnScene = null;
        return true;
    }

    internal static void RecordEntrance()
    {
        var player=FindFirstObjectByType<RockwellPlayerRig>();
        ArrivalParts=player && player.Giant && player.Giant.TryGetComponent<IronGiantCannon>(out var cannon)
            ? cannon.Deployed : UpgradeManager.GiantVariant.Normal;
        var recovery=FindFirstObjectByType<RockwellReassembly>();
        condition=recovery && !recovery.BlocksWorldReset ? recovery.HealthFraction:1;
    }

    [SerializeField] private bool freeUpgrades = true;

    private void Awake()
    {
        selectedUpgradeText.textWrappingMode=TextWrappingModes.NoWrap;
        selectedUpgradeText.enableAutoSizing=true;
        selectedUpgradeText.fontSizeMax=Mathf.Max(22,selectedUpgradeText.fontSize);
        selectedUpgradeText.fontSizeMin=9;
        statusText.enableAutoSizing=true;
        statusText.fontSizeMax=Mathf.Max(16,statusText.fontSize);
        statusText.fontSizeMin=8;
        statusText.textWrappingMode=TextWrappingModes.Normal;
        if(!freeUpgrades)return;
        leftArmPrice=plasmaPrice=legPrice=eyeLaserPrice=flightPrice=0;
        capePrice=explorerPrice=repairPrice=0;
    }

    RenderTexture deanView;
    GameObject portraitStage;
    void OnDestroy(){
        if(portraitStage)Destroy(portraitStage);
        if(deanView){deanView.Release();Destroy(deanView);}
    }

    void ShowDean(){
        var slot=GameObject.Find("DeanPortrait");
        var prefab=Resources.Load<GameObject>("MeshyCast/Dean");
        if(!slot || !prefab)return;
        var panel=slot.GetComponent<RectTransform>();
        if(!panel)return;
        portraitStage=new GameObject("Dean - Junkyard");
        portraitStage.transform.position=new Vector3(0,200,0);
        var dean=Instantiate(prefab,portraitStage.transform,false);
        if(dean.TryGetComponent<Rigidbody>(out var displayBody))displayBody.detectCollisions=false;
        if(dean.TryGetComponent<CapsuleCollider>(out var displayShape))displayShape.enabled=false;
        dean.transform.localRotation=Quaternion.Euler(0,160,0);
        var cameraObject=new GameObject("Dean portrait camera");
        cameraObject.transform.SetParent(portraitStage.transform,false);
        cameraObject.transform.localPosition=new Vector3(0,1.31f,-3);
        var lens=cameraObject.AddComponent<Camera>();
        lens.orthographic=true;
        lens.orthographicSize=.68f;
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=Color.clear;
        lens.farClipPlane=5;
        deanView=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32);
        lens.targetTexture=deanView;
        var face=new GameObject("Animated Dean",typeof(RectTransform),typeof(RawImage));
        face.transform.SetParent(panel,false);
        var view=face.GetComponent<RawImage>();
        view.texture=deanView;
        view.raycastTarget=false;
        var fit=face.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=1;
        var old=slot.GetComponent<Graphic>();
        if(old)old.enabled=false;
    }

    private void Start(){ShowDean();Select(Offer.Base);}
    public void SelectLeftArmUpgrade() => Select(Offer.LeftArm);
    public void ConfirmPreview() => BuySelectedUpgrade();

    public static Armor PartsFor(Offer offer) => offer switch
    {
        Offer.LeftArm => Armor.LeftArmWar,
        Offer.RightArm => Armor.RightArm,
        Offer.Legs => Armor.Legs,
        Offer.BothArms => Armor.LeftArmWar | Armor.RightArm,
        Offer.PlasmaLegs => Armor.LeftArmWar | Armor.Legs,
        Offer.MissileLegs => Armor.RightArm | Armor.Legs,
        Offer.FullArmor => Armor.FullArmor,
        _ => Armor.Normal
    };

    public void Select(Offer offer)
    {
        if(offer==Offer.Flight)offer=Offer.Legs;
        selected = offer;
        if(offer is Offer.Cape or Offer.Explorer or Offer.Repair)
        {
            var inventory=UpgradeManager.Instance;
            var wallet=CurrencyManager.Instance;
            buyButton.interactable=inventory!=null;
            string description;
            if(offer==Offer.Repair){
                selectedUpgradeText.text="REPARACIÓN DEL GIGANTE";
                description=condition>=1?"SIN DAÑOS":$"REPARAR · {repairPrice}";
                buyButton.interactable=condition<1;
            }else{
                selectedUpgradeText.text=offer==Offer.Cape?"GIGANTE SUPERHÉROE":"HOGARTH EXPLORADOR";
                description=!inventory || !inventory.Owns(Item)?$"ADQUIRIR · {OutfitPrice}":
                    inventory.Wearing(Item)?"QUITAR":"EQUIPAR";
            }
            statusText.text=$"{description}   /   TORNILLOS { (wallet ? wallet.Scrap : 0) }";
            return;
        }
        string label = offer switch
        {
            Offer.EyeLaser => "LÁSER OCULAR",
            Offer.LeftArm => "BRAZO IZQUIERDO DE PLASMA",
            Offer.RightArm => "BRAZO DERECHO DE MISILES",
            Offer.Legs => "PIERNAS + VUELO",
            Offer.BothArms => "AMBOS BRAZOS",
            Offer.PlasmaLegs => "PLASMA Y PIERNAS",
            Offer.MissileLegs => "MISILES Y PIERNAS",
            Offer.FullArmor => "MODO COMBATE TOTAL",
            Offer.Flight => "VUELO",
            _ => "GIGANTE BASE"
        };
        int price = GetPrice();
        selectedUpgradeText.text =  $"{label}  /  {price} SCREWS";
        buyButton.interactable = !AbilityUnlocked();
        string balance = CurrencyManager.Instance ? $"TORNILLOS: {CurrencyManager.Instance.Scrap}" : string.Empty;
        string hint = offer switch
        {
            Offer.EyeLaser => "LASER   /   RMB + LMB",
            Offer.LeftArm => "Q DESPLEGAR   DER + IZQ PLASMA",
            Offer.RightArm => "DER + IZQ MISIL",
            Offer.Legs => "F VUELO  /  MAYOR VELOCIDAD",
            Offer.BothArms => "RMB + LMB ALTERNATE",
            Offer.PlasmaLegs => "DER + IZQ PLASMA   F VUELO",
            Offer.MissileLegs => "DER + IZQ MISIL   F VUELO",
            Offer.FullArmor => "Q TRANSFORMAR   Y CA\u00d1\u00d3N   F VUELO",
            Offer.Flight => "F ACTIVAR VUELO",
            _ => string.Empty
        };
        statusText.text = $"{balance}   {hint}".Trim();
    }

    private bool AbilityUnlocked() =>
        (selected == Offer.EyeLaser && UpgradeManager.CanFireEyeLaser) ||
        (selected == Offer.Flight && UpgradeManager.CanFly);

    private int GetPrice()
    {
        if (selected == Offer.EyeLaser) return UpgradeManager.CanFireEyeLaser ? 0 : eyeLaserPrice;
        if (selected == Offer.Flight) return UpgradeManager.CanFly ? 0 : flightPrice;
        Armor owned = UpgradeManager.Instance ? UpgradeManager.Instance.Purchased : Armor.Normal;
        Armor missing = PartsFor(selected) & ~owned;
        return ((missing & Armor.LeftArmWar) != 0 ? leftArmPrice : 0) +
            ((missing & Armor.RightArm) != 0 ? plasmaPrice : 0) +
            ((missing & Armor.Legs) != 0 ? legPrice : 0);
    }

    private UpgradeManager.Outfit Item=>selected==Offer.Cape?UpgradeManager.Outfit.Cape:UpgradeManager.Outfit.Explorer;
    private int OutfitPrice=>selected==Offer.Cape?capePrice:explorerPrice;

    public void BuySelectedUpgrade()
    {
        if (AbilityUnlocked() || !SceneTransition.CanLoad(Destination)) return;
        UpgradeManager upgrades = UpgradeManager.Instance;
        CurrencyManager wallet = CurrencyManager.Instance;
        if (!upgrades) { statusText.text = "TALLER NO DISPONIBLE"; return; }

        if(selected is Offer.Cape or Offer.Explorer){
            if(upgrades.Owns(Item))upgrades.SetOutfit(Item,!upgrades.Wearing(Item));
            else if(upgrades.Order(Item,OutfitPrice,wallet))upgrades.SetOutfit(Item,true);
            else {statusText.text="NOT ENOUGH SCREWS";return;}
            if(LeaveWorkshop() && upgrades.Wearing(Item))pendingReveal=selected;
            return;
        }
        if(selected==Offer.Repair){
            if(condition>=1)return;
            if(repairPrice>0 && (!wallet || !wallet.TrySpendScrap(repairPrice))){statusText.text="FALTAN TORNILLOS";return;}
            condition=1;
            ReturnToGameplay();
            return;
        }
        int price = GetPrice();
        if (price > 0 && (!wallet || wallet.Scrap < price))
        {
            statusText.text = "NO TIENES SUFICIENTES TORNILLOS";
            return;
        }

        if (!LeaveWorkshop()) return;
        if (price > 0) wallet.TrySpendScrap(price);

        if (selected == Offer.EyeLaser) upgrades.UnlockEyeLaser();
        else if (selected == Offer.Flight) upgrades.UnlockFlight();
        else upgrades.UnlockAndEquip(PartsFor(selected));
        if(selected!=Offer.Base)pendingReveal=selected;

    }

    private bool LeaveWorkshop()
    {
        if (!SceneTransition.TryLoad(Destination)) return false;
        pendingReveal=null;
        giantReturnScene = Destination;
        buyButton.interactable = false;
        return true;
    }

    public void ReturnToGameplay() => LeaveWorkshop();
}
