using UnityEngine;

[DefaultExecutionOrder(-10)]
public class PlayerVariantLoader : MonoBehaviour
{
    [SerializeField] private GameObject normalPlayer;
    [SerializeField] private GameObject warPlayer;

    private void Start()
    {
        bool war =
            UpgradeManager.Instance != null &&
            UpgradeManager.Instance.CurrentVariant ==
            UpgradeManager.GiantVariant.LeftArmWar;

        normalPlayer.SetActive(!war);
        warPlayer.SetActive(war);

        if (war)
            foreach (var switcher in FindObjectsByType<CharacterSwitcher>(FindObjectsSortMode.None))
                switcher.BindGiantVariant(normalPlayer, warPlayer);
    }
}