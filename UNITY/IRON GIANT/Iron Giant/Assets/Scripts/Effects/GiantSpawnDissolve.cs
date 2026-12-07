using System.Collections.Generic;
using UnityEngine;

/// <summary>Uses temporary dissolve materials on the first appearance of each Giant instance.</summary>
[DisallowMultipleComponent]
public sealed class GiantSpawnDissolve : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Material dissolveTemplate;
    [SerializeField, Min(.05f)] private float duration = 1.1f;
    [SerializeField] private AnimationCurve reveal = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField, ColorUsage(false, true)] private Color edgeColor = new Color(1f, .43f, .12f);
    [SerializeField, Range(.001f, .2f)] private float edgeWidth = .055f;
    [SerializeField, Range(0f, 5f)] private float edgeIntensity = 1.8f;
    [SerializeField, Range(1f, 80f)] private float noiseScale = 18f;
    [SerializeField, Range(0f, .3f)] private float noiseStrength = .07f;

    private static readonly int Amount = Shader.PropertyToID("_DissolveAmount");
    private static readonly int MinHeight = Shader.PropertyToID("_WorldHeightMin");
    private static readonly int MaxHeight = Shader.PropertyToID("_WorldHeightMax");
    private readonly List<(Renderer renderer, Material[] original)> originalMaterials = new();
    private readonly Dictionary<Material, Material> temporary = new();
    private bool hasAppeared;
    private float elapsed;

    public bool IsRevealing => temporary.Count > 0;

    private void OnEnable()
    {
        if (hasAppeared || !visualRoot || !dissolveTemplate || !dissolveTemplate.shader.isSupported)
            return;
        hasAppeared = true;
        elapsed = 0f;
        foreach (Renderer renderer in visualRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                continue;

            var source = renderer.sharedMaterials;
            var replacement = (Material[])source.Clone();
            bool changed = false;
            for (int slot = 0; slot < source.Length; slot++)
            {
                Material original = source[slot];
                if (!original || original.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent)
                    continue;
                if (!temporary.TryGetValue(original, out Material material))
                {
                    material = CreateMaterial(original);
                    temporary.Add(original, material);
                }
                replacement[slot] = material;
                changed = true;
            }
            if (!changed) continue;
            originalMaterials.Add((renderer, source));
            renderer.sharedMaterials = replacement;
        }
        Apply(1f);
    }

    private Material CreateMaterial(Material original)
    {
        var material = new Material(dissolveTemplate);
        foreach (string property in new[] { "_BaseMap", "_MainTex", "_BaseTexture" })
        {
            if (!original.HasProperty(property) || !original.GetTexture(property)) continue;
            material.SetTexture("_BaseMap", original.GetTexture(property));
            material.SetTextureScale("_BaseMap", original.GetTextureScale(property));
            material.SetTextureOffset("_BaseMap", original.GetTextureOffset(property));
            break;
        }
        if (original.HasProperty("_BaseColor")) material.SetColor("_BaseColor", original.GetColor("_BaseColor"));
        else if (original.HasProperty("_Color")) material.SetColor("_BaseColor", original.GetColor("_Color"));
        if (original.HasProperty("_AlphaClip") && original.GetFloat("_AlphaClip") > .5f)
        {
            material.SetFloat("_AlphaClip", 1f);
            if (original.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", original.GetFloat("_Cutoff"));
        }
        material.SetColor("_EdgeColor", edgeColor);
        material.SetFloat("_EdgeWidth", edgeWidth);
        material.SetFloat("_EdgeIntensity", edgeIntensity);
        material.SetFloat("_NoiseScale", noiseScale);
        material.SetFloat("_NoiseStrength", noiseStrength);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", .15f);
        return material;
    }

    private void LateUpdate()
    {
        if (!IsRevealing) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration) Restore();
        else Apply(1f - Mathf.Clamp01(reveal.Evaluate(elapsed / duration)));
    }

    private void Apply(float amount)
    {
        var controller = GetComponent<CharacterController>();
        Bounds bounds = controller ? controller.bounds : new Bounds(transform.position, Vector3.one);
        float height = Mathf.Max(bounds.size.y, 1f);
        float minimum = bounds.min.y;
        float maximum = bounds.max.y;
        foreach (var entry in originalMaterials)
        {
            if (!entry.renderer || !entry.renderer.enabled || !entry.renderer.gameObject.activeInHierarchy) continue;
            Bounds visible = entry.renderer.bounds;
            if (visible.size.y > height * 3f || Mathf.Abs(visible.center.y - bounds.center.y) > height * 2f)
                continue;
            minimum = Mathf.Min(minimum, visible.min.y);
            maximum = Mathf.Max(maximum, visible.max.y);
        }
        foreach (Material material in temporary.Values)
        {
            material.SetFloat(Amount, amount);
            material.SetFloat(MinHeight, minimum);
            material.SetFloat(MaxHeight, Mathf.Max(maximum, minimum + .01f));
        }
    }

    private void OnDisable() => Restore();

    private void Restore()
    {
        foreach (var entry in originalMaterials)
            if (entry.renderer) entry.renderer.sharedMaterials = entry.original;
        originalMaterials.Clear();
        foreach (Material material in temporary.Values) Destroy(material);
        temporary.Clear();
    }
}