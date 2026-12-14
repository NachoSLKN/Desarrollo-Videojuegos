using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ComicType : ScriptableObject
{
    public TMP_FontAsset display;
    public Font letters;
    public Texture2D keys;
    static ComicType shared;
    public static ComicType Shared=>shared?shared:shared=Resources.Load<ComicType>("ComicType");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=Style;
        SceneManager.sceneLoaded+=Style;
    }
    static void Style(Scene scene,LoadSceneMode mode)
    {
        foreach(var root in scene.GetRootGameObjects())
        {
            foreach(var label in root.GetComponentsInChildren<TMP_Text>(true)) Apply(label);
            foreach(var label in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                label.font=Shared.letters;
                label.text=label.text.ToUpperInvariant();
            }
        }
    }

    public static void Apply(TMP_Text label)
    {
        label.font=Shared.display;
        label.fontStyle=FontStyles.UpperCase;
        if(!label.enableAutoSizing && label is TextMeshProUGUI)
        {
            label.fontSizeMax=label.fontSize;
            label.fontSizeMin=label.fontSize*.55f;
            label.enableAutoSizing=true;
        }
    }
}
