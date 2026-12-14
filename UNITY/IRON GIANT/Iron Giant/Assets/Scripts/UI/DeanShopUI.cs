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
    public static float ConsumeCondition()
    {
        float value=condition;
        condition=1;
        return value;
    }
    private Offer selected;
    private static string giantReturnScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetVisit()
    {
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
        var recovery=FindFirstObjectByType<RockwellReassembly>();
        condition=recovery && !recovery.BlocksWorldReset ? recovery.HealthFraction:1;
    }

    [SerializeField] private bool freeUpgrades = true;

    private void Awake()
    {
        if(!freeUpgrades)return;
        leftArmPrice=plasmaPrice=legPrice=eyeLaserPrice=flightPrice=0;
        capePrice=explorerPrice=repairPrice=0;
    }

    private void Start() => Select(Offer.Base);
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
            Offer.FullArmor => "AMBOS BRAZOS Y PIERNAS",
            Offer.Flight => "VUELO",
            _ => "GIGANTE BASE"
        };
        int price = GetPrice();
        selectedUpgradeText.text =  $"{label}  /  {price} SCREWS";
        buyButton.interactable = !AbilityUnlocked();
        string balance = CurrencyManager.Instance ? $"TORNILLOS: {CurrencyManager.Instance.Scrap}" : string.Empty;
        string hint = offer switch
        {
            Offer.EyeLaser => "V   /   DERECHO SIN BRAZOS",
            Offer.LeftArm => "Q DESPLEGAR   DER + IZQ PLASMA",
            Offer.RightArm => "DER + IZQ MISIL",
            Offer.Legs => "F VUELO  /  MAYOR VELOCIDAD",
            Offer.BothArms => "RMB + LMB ALTERNATE",
            Offer.PlasmaLegs => "DER + IZQ PLASMA   F VUELO",
            Offer.MissileLegs => "DER + IZQ MISIL   F VUELO",
            Offer.FullArmor => "RMB + LMB ALTERNATE   F VUELO",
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
            ReturnToGameplay();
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

    }

    private bool LeaveWorkshop()
    {
        if (!SceneTransition.TryLoad(Destination)) return false;
        giantReturnScene = Destination;
        buyButton.interactable = false;
        return true;
    }

    public void ReturnToGameplay() => LeaveWorkshop();
}
