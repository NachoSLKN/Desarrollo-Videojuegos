using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RockwellDayNight : MonoBehaviour
{
    [SerializeField] private RockwellDayNightPreset preset;
    [SerializeField] private Light sun;
    [SerializeField] private Light moon;
    [SerializeField] private Material skyTemplate;
    [SerializeField] private Renderer water;
    [SerializeField] private Renderer[] paletteSurfaces;
    [SerializeField] private RockwellPlayerRig player;
    [SerializeField] private RockwellReassembly reassembly;
    [SerializeField] private RockwellWorldReset world;
    [SerializeField] private Camera shotCamera;
    [SerializeField] private Transform shotStart, shotEnd;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private bool automaticCycle = true;

    private Material sky;
    private Material originalSky;
    private MaterialPropertyBlock block;
    private float elapsed;
    private bool active;
    private bool preview;
    private SceneLighting initial;
    private struct SceneLighting
    {
        public Color Ambient, Fog;
        public float Density;
        public bool HasFog;
        public Quaternion SunRotation, MoonRotation;
        public Color SunColor, MoonColor;
        public float SunIntensity, MoonIntensity, SunShadows, MoonShadows;
        public UnityEngine.Rendering.AmbientMode AmbientMode;
        public FogMode FogMode;
    }
    public bool IsNight { get; private set; }
    public bool IsTransitioning => active;
    public RockwellDayNightPreset Preset => preset;

    private void Start()
    {
        IsNight = false;
        elapsed = 0f;
        BeginPreview(IsNight);
    }

    private void Update()
    {
        if (!preset || active) return;
        if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
        {
            SetNight(!IsNight);
            return;
        }
        if (!automaticCycle) return;
        elapsed += Time.deltaTime;
        if (elapsed >= (IsNight ? preset.nightSeconds : preset.daySeconds))
            SetNight(!IsNight);
    }

    public bool SetNight(bool night)
    {
        if (!Application.isPlaying || !preset || active || IsNight == night ||
            (reassembly && reassembly.BlocksWorldReset)) return false;
        StartCoroutine(Change(night));
        return true;
    }

    private IEnumerator Change(bool night)
    {
        active = true;
        bool cinematic = preset.cinematic && player && shotCamera && shotStart && shotEnd && player.BeginCinematic();
        Vector3 originalPosition = cinematic ? shotCamera.transform.position : default;
        Quaternion originalRotation = cinematic ? shotCamera.transform.rotation : default;
        for (float timer = 0f; timer < preset.transitionSeconds; timer += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(timer / preset.transitionSeconds);
            float ease = Mathf.SmoothStep(0f,1f,t);
            Apply(night ? ease : 1f - ease);
            if (cinematic)
            {
                shotCamera.transform.SetPositionAndRotation(Vector3.Lerp(shotStart.position, shotEnd.position,ease),
                    Quaternion.Slerp(shotStart.rotation,shotEnd.rotation,ease));
                if (fade && preset.cinematicFade)
                    fade.alpha = Mathf.Max(1f - t * 10f, Mathf.Clamp01((t - .88f) * 8f));
            }
            if (preset.allowSkip && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) break;
            yield return null;
        }
        Apply(night ? 1f : 0f);
        if (!night && preset.resetAtDawn && world) world.TryRestore();
        if (cinematic)
        {
            shotCamera.transform.SetPositionAndRotation(originalPosition, originalRotation);
            player.EndCinematic();
            if (fade) fade.alpha = 0f;
        }
        IsNight = night;
        elapsed = 0f;
        active = false;
    }

    public void BeginPreview(bool night)
    {
        if (!preset || !skyTemplate || !sun || !moon) return;
        if (!preview)
        {
            preview = true;
            originalSky = RenderSettings.skybox;
            initial = new SceneLighting {
                Ambient = RenderSettings.ambientLight, Fog = RenderSettings.fogColor, Density = RenderSettings.fogDensity,
                HasFog = RenderSettings.fog, AmbientMode = RenderSettings.ambientMode, FogMode = RenderSettings.fogMode,
                SunRotation = sun.transform.rotation, MoonRotation = moon.transform.rotation,
                SunColor = sun.color, MoonColor = moon.color, SunIntensity = sun.intensity, MoonIntensity = moon.intensity,
                SunShadows = sun.shadowStrength, MoonShadows = moon.shadowStrength
            };
            sky = new Material(skyTemplate) { hideFlags = HideFlags.HideAndDontSave };
            block = new MaterialPropertyBlock();
        }
        RenderSettings.skybox = sky;
        Apply(night ? 1f : 0f);
    }

    public void EndPreview()
    {
        if (!preview) return;
        preview = false;
        RenderSettings.skybox = originalSky;
        RenderSettings.ambientMode = initial.AmbientMode;
        RenderSettings.ambientLight = initial.Ambient;
        RenderSettings.fog = initial.HasFog;
        RenderSettings.fogMode = initial.FogMode;
        RenderSettings.fogColor = initial.Fog;
        RenderSettings.fogDensity = initial.Density;
        if (sun) { sun.color = initial.SunColor; sun.intensity = initial.SunIntensity; sun.shadowStrength = initial.SunShadows; sun.transform.rotation = initial.SunRotation; }
        if (moon) { moon.color = initial.MoonColor; moon.intensity = initial.MoonIntensity; moon.shadowStrength = initial.MoonShadows; moon.transform.rotation = initial.MoonRotation; }
        if (water) water.SetPropertyBlock(null);
        if (paletteSurfaces != null) foreach (var surface in paletteSurfaces) if (surface) surface.SetPropertyBlock(null);
        if (sky)
        {
            if (Application.isPlaying) Destroy(sky);
            else DestroyImmediate(sky);
        }
    }

    private void OnDisable() => EndPreview();

    private void Apply(float t)
    {
        var day = preset.day;
        var night = preset.night;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(day.ambient,night.ambient,t);
        RenderSettings.fog = preset.atmosphere;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(day.fog,night.fog,t);
        RenderSettings.fogDensity = Mathf.Lerp(day.fogDensity,night.fogDensity,t);
        sun.transform.rotation = Quaternion.Euler(day.lightRotation + new Vector3(49f*t,0,0));
        moon.transform.rotation = Quaternion.Euler(night.lightRotation + new Vector3(55f*(1f-t),0,0));
        sun.color = day.light; moon.color = night.light;
        sun.intensity = (1f-t)*day.intensity*Mathf.Pow(2f,day.exposure);
        moon.intensity = t*night.intensity*Mathf.Pow(2f,night.exposure);
        sun.shadowStrength = day.shadowStrength; moon.shadowStrength = night.shadowStrength;
        if (sky)
        {
            sky.SetColor("_Top", Color.Lerp(day.skyTop,night.skyTop,t));
            sky.SetColor("_Horizon", Color.Lerp(day.skyHorizon,night.skyHorizon,t));
            sky.SetVector("_SunVector", -sun.transform.forward);
            sky.SetVector("_MoonVector", -moon.transform.forward);
            sky.SetFloat("_Night", t);
            sky.SetFloat("_Atmosphere", preset.atmosphere ? 1f : 0f);
        }
        Tint(water, Color.Lerp(day.water,night.water,t));
        if (paletteSurfaces != null)
            foreach (var surface in paletteSurfaces) Tint(surface, Color.Lerp(day.shadow,night.shadow,t));
    }

    private void Tint(Renderer target, Color color)
    {
        if (!target || block == null) return;
        block.Clear();
        target.GetPropertyBlock(block);
        block.SetColor("_BaseColor",color);
        target.SetPropertyBlock(block);
    }
}
