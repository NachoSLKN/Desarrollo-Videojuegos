using UnityEngine;

public sealed class DeanUpgradePreview : MonoBehaviour
{
    [SerializeField] private GameObject normal;
    [SerializeField] private GameObject war;
    [SerializeField] private GameObject armorModel;
    [SerializeField, Min(0f)] private float degreesPerSecond = 18f;

    private void Awake()
    {
        var style=GiantAppearance.Shared;
        var a=GiantAppearance.Geometry(normal.transform);
        var b=GiantAppearance.Geometry(war.transform);
        if(a.size.y>.1f && b.size.y>.1f)
        {
            // The turntable uses its own framing. Match its base figure exactly.
            war.transform.localScale*=a.size.y*normal.transform.lossyScale.y/(b.size.y*war.transform.lossyScale.y);
            war.transform.position+=normal.transform.TransformPoint(a.center)-war.transform.TransformPoint(b.center);
        }
        style.Finish(normal.transform);
        style.Finish(war.transform);
    }

    public void Show(bool showWar)
    {
        normal.SetActive(!showWar);
        war.SetActive(showWar);
    }

    public void ShowVariant(UpgradeManager.GiantVariant variant)
    {
        Show(variant != UpgradeManager.GiantVariant.Normal);
        IronGiantCannon.ShowArmor(war.transform, armorModel, variant, true);
    }

    private void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);
    }
}