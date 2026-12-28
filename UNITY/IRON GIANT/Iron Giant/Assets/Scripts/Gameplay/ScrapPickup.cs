using UnityEngine;

public class ScrapPickup : MonoBehaviour
{
    [SerializeField] private int scrapValue = 10;

    private bool collected;

    private void Awake()
    {
        if (TryGetComponent<Rigidbody>(out _)) return;
        Rigidbody triggerBody = gameObject.AddComponent<Rigidbody>();
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player") || !CurrencyManager.Instance)
            return;

        collected = true;
        other.GetComponentInParent<HogarthMovement>()?.PlayPickup();
        CurrencyManager.Instance.AddScrap(scrapValue);
        if (other.GetComponentInParent<IronGiantMovement>())
            RockwellComicEffects.Scrap(transform.position + Vector3.up * 1.1f);
        Destroy(gameObject);
    }
}
