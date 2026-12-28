using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class RockwellDayNightWindow : EditorWindow
{
    private RockwellDayNight target;
    private RockwellDayNightPreset selectedPreset;
    private RockwellDayNight preview;
    private VisualElement settings;
    private bool night;

    [MenuItem("Tools/Iron Giant/Day & Night Editor")]
    public static void Open() => GetWindow<RockwellDayNightWindow>("Day & Night Editor");

    public void CreateGUI()
    {
        target = FindFirstObjectByType<RockwellDayNight>();
        selectedPreset = target ? target.Preset : null;
        var list = new ScrollView();
        rootVisualElement.Add(list);
        var sceneField = new ObjectField("Scene cycle") { objectType = typeof(RockwellDayNight), value = target, allowSceneObjects = true };
        var assetField = new ObjectField("Preset") { objectType = typeof(RockwellDayNightPreset), value = selectedPreset, allowSceneObjects = false };
        sceneField.RegisterValueChangedCallback(change =>
        {
            RestorePreview();
            target = (RockwellDayNight)change.newValue;
            assetField.value = target ? target.Preset : null;
        });
        assetField.RegisterValueChangedCallback(change => { selectedPreset = (RockwellDayNightPreset)change.newValue; RedrawSettings(); });
        list.Add(sceneField); list.Add(assetField);
        var toolbar = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };
        toolbar.Add(new Button(() => ShowPalette(false)) { text = "Day" });
        toolbar.Add(new Button(() => ShowPalette(true)) { text = "Night" });
        toolbar.Add(new Button(RestorePreview) { text = "End preview" });
        toolbar.Add(new Button(() => ResetPalette(false)) { text = "Reset day palette" });
        toolbar.Add(new Button(() => ResetPalette(true)) { text = "Reset night palette" });
        toolbar.Add(new Button(SaveCopy) { text = "Save preset copy…" });
        toolbar.Add(new Button(ApplyPreset) { text = "Assign preset to scene" });
        list.Add(toolbar);
        settings = new VisualElement();
        list.Add(settings);
        RedrawSettings();
        settings.RegisterCallback<SerializedPropertyChangeEvent>(_ =>
        {
            if (preview) preview.BeginPreview(night);
            SceneView.RepaintAll();
        });
    }

    private void OnEnable()
    {
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private void OnDisable()
    {
        RestorePreview();
        EditorSceneManager.sceneSaving -= OnSceneSaving;
        EditorApplication.playModeStateChanged -= OnPlayMode;
    }

    private void OnSceneSaving(Scene scene, string path) => RestorePreview();    
    private void OnPlayMode(PlayModeStateChange mode)
    {
        if (mode == PlayModeStateChange.ExitingEditMode) RestorePreview();
    }

    private void RedrawSettings()
    {
        if (settings == null) return;
        settings.Unbind();
        settings.Clear();
        if (!selectedPreset) return;
        var serialized = new SerializedObject(selectedPreset);
        foreach (string field in new[] { "day", "night", "daySeconds", "nightSeconds", "transitionSeconds",
            "atmosphere", "cinematic", "cinematicFade", "allowSkip", "resetAtDawn" })
            settings.Add(new PropertyField(serialized.FindProperty(field)));
        settings.Bind(serialized);
    }

    double lastTick;
    void Update()
    {
        if (!preview || !night || Application.isPlaying) return;
        double now=EditorApplication.timeSinceStartup;
        if(now-lastTick<.033)return;
        preview.UpdateMeteor(Mathf.Min(.1f,(float)(now-lastTick)));
        lastTick=now;
        SceneView.RepaintAll();
    }

    private void ShowPalette(bool value)
    {
        if (!target || target.gameObject.scene != SceneManager.GetActiveScene()) return;
        night = value;
        if (Application.isPlaying) target.SetNight(value);
        else
        {
            preview = target;
            preview.BeginPreview(value);
            SceneView.RepaintAll();
        }
    }
    private void RestorePreview()
    {
        if (preview && !Application.isPlaying) preview.EndPreview();
        preview = null;
        SceneView.RepaintAll();
    }

    private void ResetPalette(bool resetNight)
    {
        if (!selectedPreset) return;
        Undo.RecordObject(selectedPreset, "Reset Rockwell palette");
        if (resetNight) selectedPreset.night = RockwellDayNightPreset.NightDefault();
        else selectedPreset.day = RockwellDayNightPreset.DayDefault();
        EditorUtility.SetDirty(selectedPreset);
        if (preview) preview.BeginPreview(night);
        RedrawSettings();
    }

    private void SaveCopy()
    {
        string path = EditorUtility.SaveFilePanelInProject("Save Rockwell preset", "Rockwell Day Night", "asset", "Choose a preset path.");
        if (string.IsNullOrEmpty(path)) return;
        var copy = selectedPreset ? Instantiate(selectedPreset) : CreateInstance<RockwellDayNightPreset>();
        AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path));
        AssetDatabase.SaveAssets();
        selectedPreset = copy;
        RedrawSettings();
    }

    private void ApplyPreset()
    {
        if (!target || !selectedPreset || Application.isPlaying) return;
        RestorePreview();
        var serialized = new SerializedObject(target);
        serialized.FindProperty("preset").objectReferenceValue = selectedPreset;
        serialized.ApplyModifiedProperties();
    }
}