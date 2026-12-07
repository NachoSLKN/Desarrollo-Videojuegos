using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Iron Giant/Rockwell Day and Night Preset")]
public sealed class RockwellDayNightPreset : ScriptableObject
{
    [Serializable]
    public struct Palette
    {
        public Color skyTop, skyHorizon, ambient, fog, water, light, shadow;
        [Min(0f)] public float intensity;
        [Range(-2f,2f)] public float exposure;
        [Range(0f,1f)] public float shadowStrength;
        [Min(0f)] public float fogDensity;
        public Vector3 lightRotation;
    }

    public Palette day = DayDefault();
    public Palette night = NightDefault();
    [Min(1f)] public float daySeconds = 150f;
    [Min(1f)] public float nightSeconds = 120f;
    [Min(.1f)] public float transitionSeconds = 5f;
    public bool atmosphere = true;
    public bool cinematic = true;
    public bool cinematicFade = true;
    public bool allowSkip = true;
    public bool resetAtDawn = true;

    public static Palette DayDefault() => new Palette {
        skyTop = new Color(.32f,.30f,.34f), skyHorizon = new Color(1f,.59f,.35f),
        ambient = new Color(.63f,.56f,.50f), fog = new Color(.76f,.50f,.38f),
        water = new Color(.22f,.42f,.43f), light = new Color(1f,.77f,.57f),
        shadow = new Color(.12f,.10f,.12f), intensity = 1.4f, shadowStrength = .86f,
        fogDensity = .012f, lightRotation = new Vector3(41f,-42f,0f)
    };
    public static Palette NightDefault() => new Palette {
        skyTop = new Color(.13f,.10f,.32f), skyHorizon = new Color(.65f,.30f,.53f),
        ambient = new Color(.35f,.32f,.55f), fog = new Color(.30f,.21f,.47f),
        water = new Color(.15f,.22f,.55f), light = new Color(.53f,.66f,1f),
        shadow = new Color(.09f,.08f,.19f), intensity = .67f, shadowStrength = .63f,
        fogDensity = .019f, lightRotation = new Vector3(27f,138f,0f)
    };
}