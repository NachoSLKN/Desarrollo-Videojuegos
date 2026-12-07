using UnityEngine;

public sealed class DeanUpgradePreview : MonoBehaviour
{
    [SerializeField] private GameObject normal;
    [SerializeField] private GameObject war;
    [SerializeField, Min(0f)] private float degreesPerSecond = 18f;

    public void Show(bool showWar)
    {
        normal.SetActive(!showWar);
        war.SetActive(showWar);
    }

    private void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);
    }
}