using TMPro;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class DeanPrototypeCarousel : MonoBehaviour
{
    [SerializeField] private TMP_Text counter;
    [SerializeField] private DeanUpgradePreview preview;
    // Keep the old serialized Flight enum value but omit the duplicate purchase.
    static readonly DeanShopUI.Offer[] Offers={
        DeanShopUI.Offer.Base,DeanShopUI.Offer.EyeLaser,DeanShopUI.Offer.LeftArm,
        DeanShopUI.Offer.RightArm,DeanShopUI.Offer.Legs,DeanShopUI.Offer.BothArms,
        DeanShopUI.Offer.PlasmaLegs,DeanShopUI.Offer.MissileLegs,DeanShopUI.Offer.FullArmor,
        DeanShopUI.Offer.Cape,DeanShopUI.Offer.Explorer,DeanShopUI.Offer.Repair
    };
    private static int OptionCount => Offers.Length;

    public int Index { get; private set; }
    private DeanShopUI shop;

    private void Start()
    {
        shop = FindFirstObjectByType<DeanShopUI>();
        Show(0);
    }

    public void Previous() => Show((Index + OptionCount - 1) % OptionCount);
    public void Next() => Show((Index + 1) % OptionCount);

    private void Show(int index)
    {
        Index = index;
        var offer = Offers[index];
        var parts = DeanShopUI.PartsFor(offer);
        if (offer != DeanShopUI.Offer.Base && parts == UpgradeManager.GiantVariant.Normal) parts = UpgradeManager.Equipped;
        counter.text = index<9 ? $"MEJORAS {index+1}/9" : index<11 ? $"TRAJES {index-8}/2" : "REPARAR";
        shop.Select(offer);
        preview.ShowVariant(parts);
    }
}
