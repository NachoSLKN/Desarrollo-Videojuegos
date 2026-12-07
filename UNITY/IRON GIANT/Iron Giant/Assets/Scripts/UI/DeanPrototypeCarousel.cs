using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(10)]
public sealed class DeanPrototypeCarousel : MonoBehaviour
{
    [SerializeField] private TMP_Text selection;
    [SerializeField] private TMP_Text counter;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Button equip;
    [SerializeField] private Button select;
    [SerializeField] private DeanUpgradePreview preview;

    public int Index { get; private set; }

    private void Start() => Show(UpgradeManager.Instance != null &&
        UpgradeManager.Instance.CurrentVariant == UpgradeManager.GiantVariant.LeftArmWar ? 1 : 0);

    public void Previous() => Show(1 - Index);
    public void Next() => Show(1 - Index);

    private void Show(int index)
    {
        Index = index;
        bool war = index == 1;
        counter.text = war ? "2 / 2" : "1 / 2";
        status.text = string.Empty;
        if (war)
        {
            select.onClick.Invoke();
            if (UpgradeManager.Instance != null && UpgradeManager.Instance.LeftArmPurchased)
                selection.text = "BRAZO IZQUIERDO WAR";
        }
        else
        {
            selection.text = "GIGANTE · CONFIGURACIÓN NORMAL";
            equip.interactable = false;
        }

        preview.Show(war);
    }
}