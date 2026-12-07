using UnityEngine;

/// <summary>Swaps intact geometry for a baked fracture when the existing beam depletes its health.</summary>
[DisallowMultipleComponent]
public sealed class FracturableTarget : MonoBehaviour, IEyeBeamDamageReceiver
{
    [SerializeField] private GameObject fragments;
    [SerializeField] private DestructionManager destructionManager;
    [SerializeField] private ComicImpactBurst comicImpact;
    [SerializeField, Min(.01f)] private float health = .65f;
    [SerializeField, Min(1)] private int maxFragments = 24;
    [SerializeField, Min(0f)] private float force = 4.5f;
    [SerializeField, Min(.1f)] private float radius = 5f;
    [SerializeField, Min(0f)] private float upward = .7f;
    [SerializeField, Min(0f)] private float spread = 1.1f;
    [SerializeField, Min(.1f)] private float lifetime = 4f;

    [SerializeField, Min(0f)] private float gravityScale = 1f;
    [SerializeField, Min(0f)] private float captionLift = 1.05f;
    [SerializeField, Min(0f)] private float captionTowardBeam = .55f;

    private float remainingHealth;
    public bool IsBroken { get; private set; }

    private void Awake() => remainingHealth = health;

    public void TakeBeamDamage(float damage, Vector3 hitPoint, Vector3 beamDirection)
    {
        if (IsBroken || damage <= 0f || !fragments || !destructionManager) return;
        remainingHealth -= damage;
        if (remainingHealth > 0f) return;

        IsBroken = true;
        gameObject.SetActive(false);
        destructionManager.Release(fragments, transform, hitPoint, beamDirection, maxFragments,
            force, radius, upward, spread, lifetime, gravityScale);
        if (comicImpact)
            Instantiate(comicImpact, hitPoint + Vector3.up * captionLift - beamDirection.normalized * captionTowardBeam, Quaternion.identity);
    }
}