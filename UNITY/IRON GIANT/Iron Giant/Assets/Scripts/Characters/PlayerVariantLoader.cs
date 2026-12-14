using UnityEngine;

[DefaultExecutionOrder(-10)]
public class PlayerVariantLoader : MonoBehaviour
{
    [SerializeField] private GameObject normalPlayer;
    [SerializeField] private GameObject warPlayer;

    internal static void MatchBaseRig(Transform original, Transform upgraded)
    {
        upgraded.SetPositionAndRotation(original.position, original.rotation);
        upgraded.localScale = original.localScale;
        var style=GiantAppearance.Shared;
        style.Dress(original);
        style.Dress(upgraded);
    }

    private void Start()
    {
        bool war =
            UpgradeManager.Instance != null &&
            UpgradeManager.Equipped != UpgradeManager.GiantVariant.Normal;

        MatchBaseRig(normalPlayer.transform, warPlayer.transform);
        normalPlayer.SetActive(!war);
        warPlayer.SetActive(war);

        if (war)
            foreach (var switcher in FindObjectsByType<CharacterSwitcher>(FindObjectsSortMode.None))
                switcher.BindGiantVariant(normalPlayer, warPlayer);
    }
}