using UnityEngine;

/// <summary>Billboards, scales and fades the existing comic impact artwork and its accent rays.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class ComicImpactBurst : MonoBehaviour
{
    [SerializeField] private SpriteRenderer caption;
    [SerializeField] private LineRenderer[] rays;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField, Min(.1f)] private float duration = .52f;
    [SerializeField, Min(.1f)] private float worldScale = 1.45f;
    [SerializeField, Min(0f)] private float particlePower = 4.5f;
    [SerializeField] private Color amber = new Color(1f, .39f, .12f);
    [SerializeField] private Color steel = new Color(.56f, .55f, .53f);
    [SerializeField] private Color charcoal = new Color(.13f, .12f, .14f);

    public void SetScaleMultiplier(float multiplier) => worldScale *= Mathf.Max(.1f, multiplier);

    public void SetCaption(Sprite sprite)
    {
        if (!caption || !caption.sprite || !sprite) return;
        float width = caption.sprite.bounds.size.x;
        caption.transform.localScale *= width / sprite.bounds.size.x;
        caption.sprite = sprite;
    }

    private float elapsed;

    private void Start()
    {
        Pose(0f);
        if (!sparks) return;
        var main = sparks.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(particlePower * .45f, particlePower);
        main.startColor = new ParticleSystem.MinMaxGradient(amber, steel);
        sparks.Play();
        sparks.Emit(new ParticleSystem.EmitParams { startColor = charcoal }, 7);
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        Pose(progress);
        if (progress >= 1f) Destroy(gameObject);
    }

    private void Pose(float progress)
    {
        var camera = Camera.main;
        if (camera) transform.rotation = camera.transform.rotation;
        float rise = Mathf.SmoothStep(.72f, 1.08f, Mathf.Clamp01(progress * 4f));
        transform.localScale = Vector3.one * (worldScale * rise);
        float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.34f, 1f, progress));
        if (caption) caption.color = new Color(1f, 1f, 1f, alpha);
        for (int i = 0; i < rays.Length; i++)
        {
            Color accent = i % 3 == 0 ? steel : amber;
            accent.a = alpha;
            rays[i].startColor = accent;
            accent.a *= .3f;
            rays[i].endColor = accent;
        }
    }
}
