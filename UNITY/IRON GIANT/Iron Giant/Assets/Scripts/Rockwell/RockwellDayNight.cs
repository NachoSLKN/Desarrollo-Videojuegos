using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class RockwellDayNight : MonoBehaviour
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
    [SerializeField] private bool automaticCycle;

    private Material sky;
    private Material originalSky;
    private MaterialPropertyBlock block;
    private float elapsed;
    private bool active;
    private bool preview;
    private bool cinematic;
    private Transform station, lighthouse;

    public void BindLandmarks(Transform powerStation, Transform lantern)
    {
        station = powerStation;
        lighthouse = lantern;
    }

    // Keep the cutaways on the darker side of both transitions.
    private void FrameLandmarks(float phase)
    {
        if (preset.transitionSeconds < 6f) return;
        bool hasStation = station && station.gameObject.activeInHierarchy;
        bool hasLight = lighthouse && lighthouse.gameObject.activeInHierarchy;
        if (!hasStation && !hasLight) return;
        const float first = .585f, cut = .765f, last = .945f;
        float distance = Mathf.Min(Mathf.Abs(phase-first), Mathf.Abs(phase-last));
        if (hasStation && hasLight) distance = Mathf.Min(distance, Mathf.Abs(phase-cut));
        if (fade && preset.cinematicFade)
            fade.alpha = Mathf.Max(fade.alpha, Mathf.SmoothStep(1f, 0f, distance * preset.transitionSeconds / .22f));
        if (phase < first || phase >= last) return;
        bool coastal = hasLight && (!hasStation || phase >= cut);
        float u = Mathf.InverseLerp(coastal && hasStation ? cut : first, !coastal && hasLight ? cut : last, phase);
        Vector3 focus = coastal ? lighthouse.position - Vector3.up*2f : station.position;
        Vector3 offset = coastal
            ? Vector3.Lerp(new Vector3(-19,3,-10),new Vector3(-16,3.8f,-14),u)
            : Vector3.Lerp(new Vector3(-1,-2.2f,-18),new Vector3(1,-1.7f,-16),u);
        shotCamera.transform.SetPositionAndRotation(focus+offset, Quaternion.LookRotation(-offset));
    }
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private float originalFade;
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
    public float NightBlend { get; private set; }
    public RockwellDayNightPreset Preset => preset;

    private void OnEnable()
    {
        elapsed = 0f;
        BeginPreview(IsNight);
    }

    private System.Collections.IEnumerator Start()
    {
        if(StoryArchive.Replay!="twilight")yield break;
        yield return null;
        if(!SetNight(!IsNight))StoryArchive.ExitReplay();
    }

    private void Update()
    {
        if (AnnieDiner.Busy || ForestChapter.Active || SeaPrologue.Active || !preset || active || Time.timeScale <= 0f) return;
        if (Keyboard.current is { } keyboard &&
            (keyboard[GameControls.Timelapse].wasPressedThisFrame || keyboard.nKey.wasPressedThisFrame))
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
        if (!Application.isPlaying || !isActiveAndEnabled || !preview || !preset || active || IsNight == night ||
            (reassembly && reassembly.BlocksWorldReset)) return false;
        StartCoroutine(Change(night));
        return true;
    }

    private IEnumerator Change(bool night)
    {
        active = true;
        cinematic = preset.cinematic && player && shotCamera && shotStart && shotEnd && player.BeginCinematic();
        if (cinematic)
        {
            originalPosition = shotCamera.transform.position;
            originalRotation = shotCamera.transform.rotation;
            originalFade = fade ? fade.alpha : 0f;
        }
        bool skipped=false, captured=false;
        for (float timer = 0f; timer < preset.transitionSeconds; timer += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(timer / preset.transitionSeconds);
            float ease = Mathf.SmoothStep(0f,1f,t);
            Apply(night ? ease : 1f - ease);
            if (cinematic)
            {
                float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / .23f, (1f - t) / .23f));
                Vector3 position = Vector3.Lerp(originalPosition, Vector3.Lerp(shotStart.position, shotEnd.position, ease), weight);
                Vector3 from = night ? -sun.transform.forward : -moon.transform.forward;
                Vector3 to = night ? -moon.transform.forward : -sun.transform.forward;
                Vector3 focus = Vector3.Slerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, .75f, t)));
                focus.y = Mathf.Max(.12f, focus.y - .16f);
                Quaternion rotation = Quaternion.Slerp(originalRotation, Quaternion.LookRotation(focus), weight);
                shotCamera.transform.SetPositionAndRotation(position, rotation);
                if (fade && preset.cinematicFade)
                    fade.alpha = Mathf.Clamp01(1f - Mathf.Abs(t - .5f) * 32f) * .18f;
                FrameLandmarks(night ? t : 1f-t);
                if(!captured && night && t>.855f && t<.9f && lighthouse){
                    captured=true;
                    StoryArchive.Photograph(shotCamera,"twilight");
                }
            }
            if (preset.allowSkip && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame){skipped=true;break;}
            yield return null;
        }
        Apply(night ? 1f : 0f);
        if (StoryArchive.Replay==null && !night && preset.resetAtDawn && world) world.TryRestore();
        if (night && cinematic && !skipped && FindFirstObjectByType<MemorialGlance>() is MemorialGlance memorial)
            yield return memorial.Finale(shotCamera);
        bool cinematicPlayed=cinematic;
        RestoreCinematic();
        IsNight = night;
        elapsed = 0f;
        active = false;
        if(skipped || !cinematicPlayed)StoryArchive.ExitReplay();
        else if(cinematicPlayed)StoryArchive.Complete("twilight");
    }

    public void BeginForestNight()
    {
        BeginPreview(true);
        if (!sky || !moon) return;
        sky.SetColor("_Top",new Color(.045f,.095f,.24f));
        sky.SetColor("_Horizon",new Color(.23f,.38f,.62f));
        RenderSettings.ambientLight=new Color(.41f,.49f,.65f);
        moon.color=new Color(.64f,.8f,1f);
        moon.intensity=Mathf.Max(1.05f,moon.intensity);
        moon.shadowStrength=.48f;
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

    private void RestoreCinematic()
    {
        if (!cinematic) return;
        cinematic = false;
        if (shotCamera) shotCamera.transform.SetPositionAndRotation(originalPosition, originalRotation);
        if (player) player.EndCinematic();
        if (fade) fade.alpha = originalFade;
    }

    private void OnDisable()
    {
        if (active) StopAllCoroutines();
        RestoreCinematic();
        active = false;
        ReleaseWeather();
        EndPreview();
    }

    private void Apply(float t)
    {
        NightBlend = t;
        var day = preset.day;
        var night = preset.night;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(day.ambient,night.ambient,t);
        ApplyFog(t);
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
            foreach (var surface in paletteSurfaces)
            {
                if (!surface) continue;
                Color tint = surface.name.StartsWith("Maple crown ") ?
                    Color.Lerp(surface.sharedMaterial.color, surface.sharedMaterial.color*.56f, t) :
                    Color.Lerp(day.shadow,night.shadow,t);
                Tint(surface,tint);
            }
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
