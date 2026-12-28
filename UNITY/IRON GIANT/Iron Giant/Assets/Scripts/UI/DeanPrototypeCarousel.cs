using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class DeanPrototypeCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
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
    [SerializeField] private RawImage screen;
    private Button repair;

    public void OnBeginDrag(PointerEventData e)
    {
        preview.Dragging = screen && e.button == PointerEventData.InputButton.Left &&
            e.pointerPressRaycast.gameObject == screen.gameObject;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!preview.Dragging) return;
        float width = screen.rectTransform.rect.width * screen.canvas.scaleFactor;
        preview.RotateBy(e.delta.x / Mathf.Max(1,width));
    }

    public void OnEndDrag(PointerEventData e) => preview.Dragging = false;
    private void OnDisable() { if (preview) preview.Dragging = false; }

    private Button CreateRepairButton()
    {
        var root = new GameObject("Repair button",typeof(RectTransform),typeof(Image),typeof(Button));
        root.transform.SetParent(counter.transform.parent,false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(.59f,.185f);
        rect.anchorMax = new Vector2(.657f,.236f);
        rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        var image = root.GetComponent<Image>();
        var border = root.AddComponent<Outline>();
        border.effectColor = new Color(.15f,.12f,.1f);
        border.effectDistance = new Vector2(2,-2);
        var button = root.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(1,.57f,.19f);
        colors.highlightedColor = new Color(1,.8f,.39f);
        colors.pressedColor = new Color(.82f,.38f,.12f);
        colors.disabledColor = new Color(.67f,.64f,.55f);
        button.colors = colors;
        var text = Instantiate(counter,rect,false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = text.rectTransform.anchoredPosition = Vector2.zero;
        text.text = "REPARAR";
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 6;
        text.fontSizeMax = 24;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        button.onClick.AddListener(shop.BuySelectedUpgrade);
        return button;
    }

    private void Start()
    {
        shop = FindFirstObjectByType<DeanShopUI>();
        if (screen) screen.raycastTarget = true;
        counter.enableAutoSizing=true;
        counter.fontSizeMin=8;
        counter.fontSizeMax=Mathf.Max(16,counter.fontSize);
        repair = CreateRepairButton();
        Show(0);
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current?.digit9Key.wasPressedThisFrame == true)
            Show(System.Array.IndexOf(Offers,DeanShopUI.Offer.FullArmor));
    }

    public void Previous() => Show((Index + OptionCount - 1) % OptionCount);
    public void Next() => Show((Index + 1) % OptionCount);

    private void Show(int index)
    {
        Index = index;
        var offer = Offers[index];
        var parts = DeanShopUI.PartsFor(offer);
        if (offer != DeanShopUI.Offer.Base && parts == UpgradeManager.GiantVariant.Normal) parts = UpgradeManager.Equipped;
        bool repairing = offer == DeanShopUI.Offer.Repair;
        counter.gameObject.SetActive(!repairing);
        repair.gameObject.SetActive(repairing);
        counter.text = index<9 ? $"MEJORAS {index+1}/9  [9] COMBATE" : $"TRAJES {index-8}/2";
        shop.Select(offer);
        repair.interactable = repairing && shop.CanRepair;
        preview.ShowOffer(offer,parts);
    }
}
