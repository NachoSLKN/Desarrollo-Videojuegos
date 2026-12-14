using System.Collections.Generic;
using UnityEngine;

public sealed class GiantDamagePresentation : MonoBehaviour
{
    [SerializeField] private RockwellReassembly health;
    [SerializeField] private RockwellPlayerRig rig;
    [SerializeField] private Color scuffedMetal = new(.79f, .73f, .66f);
    [SerializeField] private Color scorchedMetal = new(.49f, .42f, .38f);

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private readonly List<MetalSlot> slots = new();
    private MaterialPropertyBlock block;
    private GameObject actor;

    private readonly struct MetalSlot
    {
        public readonly Renderer Renderer;
        public readonly int Slot, Property;
        public readonly Color Original;

        public MetalSlot(Renderer renderer, int slot, int property, Color original)
        {
            Renderer = renderer;
            Slot = slot;
            Property = property;
            Original = original;
        }
    }

    private void OnEnable()
    {
        if (health) health.HealthChanged += Present;
    }

    private void Awake() => block = new MaterialPropertyBlock();

    private void Start()
    {
        if (health) Present(health.HealthFraction);
    }

    private void Present(float fraction)
    {
        if (!rig || !rig.Giant) return;
        if (actor != rig.Giant)
        {
            Apply(Color.white);
            slots.Clear();
            actor = rig.Giant;
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material) continue;
                    int property = material.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                    if (!material.HasProperty(property)) continue;
                    slots.Add(new MetalSlot(renderer, i, property, material.GetColor(property)));
                }
            }
        }
        Color tint = fraction > .85f ? Color.white :
            fraction > .40f ? scuffedMetal :
            Color.Lerp(scorchedMetal, scuffedMetal, fraction);
        Apply(tint);
    }

    private void Apply(Color tint)
    {
        if (block == null) return;
        foreach (var slot in slots)
        {
            if (!slot.Renderer) continue;
            slot.Renderer.GetPropertyBlock(block, slot.Slot);
            Color color = slot.Original * tint;
            color.a = slot.Original.a;
            block.SetColor(slot.Property, color);
            slot.Renderer.SetPropertyBlock(block, slot.Slot);
        }
    }

    private void OnDisable()
    {
        if (health) health.HealthChanged -= Present;
        Apply(Color.white);
    }
}
