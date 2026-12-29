using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gitHubUrl;
    [SerializeField] private string itchUrl;
    [SerializeField] private string youTubeUrl;
    [SerializeField] private GameObject optionsPanel;

    public void OpenOptions()
    {
        if (optionsPanel == null) return;
        optionsPanel.SetActive(true);
        Slider slider = optionsPanel.GetComponentInChildren<Slider>();
        if (slider != null)
        {
            slider.SetValueWithoutNotify(AudioListener.volume);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(slider.gameObject);
        }
    }
    public void CloseOptions()
    {
        if (optionsPanel == null) return;
        optionsPanel.SetActive(false);
        Canvas canvas = optionsPanel.GetComponentInParent<Canvas>(true);
        if (canvas != null) MenuPresentation.Select(MenuPresentation.FindButton(canvas, nameof(OpenOptions)));
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MenuVolume", value);
    }

    public void ToggleFullscreen() => Screen.fullScreen = !Screen.fullScreen;
    public void OpenGitHub() => OpenLink(gitHubUrl);
    public void OpenItch() => OpenLink(itchUrl);
    public void OpenYouTube() => OpenLink(youTubeUrl);

    private static void OpenLink(string value)
    {
        if (System.Uri.TryCreate(value, System.UriKind.Absolute, out System.Uri uri) &&
            (uri.Scheme == "https" || uri.Scheme == "http"))
            Application.OpenURL(uri.AbsoluteUri);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = PlayerPrefs.GetFloat("MenuVolume", 1f);

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            Button play = MenuPresentation.FindButton(canvas, nameof(PlayGame));
            if (play == null) continue;
            if (canvas.transform.Find("Menu backdrop") == null)
                MenuPresentation.Apply(canvas, "HITMAN", false,
                (play, "Jugar"), (MenuPresentation.FindButton(canvas, nameof(QuitGame)), "Salir"));
            SetLinkAvailability(canvas, nameof(OpenGitHub), gitHubUrl);
            SetLinkAvailability(canvas, nameof(OpenItch), itchUrl);
            SetLinkAvailability(canvas, nameof(OpenYouTube), youTubeUrl);
            MenuPresentation.Select(play);
            break;
        }
    }

    private static void SetLinkAvailability(Canvas canvas, string action, string url)
    {
        Button button = MenuPresentation.FindButton(canvas, action);
        if (button != null) button.interactable = !string.IsNullOrWhiteSpace(url);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Game");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}

internal static class MenuPresentation
{
    private static readonly Color Ink = new Color32(14, 23, 30, 255);
    private static readonly Color Panel = new Color32(24, 39, 49, 255);
    private static readonly Color Accent = new Color32(246, 191, 102, 255);
    private static readonly Color White = new Color32(241, 245, 248, 255);

    public static Button FindButton(Canvas canvas, string action)
    {
        return canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(button =>
            Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                .Any(index => button.onClick.GetPersistentMethodName(index) == action));
    }

    public static void Select(Button button)
    {
        if (button != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    public static void Apply(Canvas canvas, string title, bool overlay, params (Button Button, string Label)[] actions)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        Image shade = CreateImage("Menu backdrop", canvas.transform, overlay ? new Color32(8, 15, 20, 200) : new Color32(8, 15, 20, 110));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.sizeDelta = Vector2.zero;
        shade.rectTransform.anchoredPosition = Vector2.zero;

        Image panel = CreateImage("Menu panel", shade.transform, Ink);
        float extraHeight = Mathf.Max(0, actions.Length - 3) * 74;
        Place(panel.rectTransform, overlay ? Vector2.zero : new Vector2(-380, 0), new Vector2(520, 390 + extraHeight));
        Image rule = CreateImage("Accent", panel.transform, Accent);
        Place(rule.rectTransform, new Vector2(0, 192 + extraHeight * 0.5f), new Vector2(520, 6));

        TMP_FontAsset font = actions.Select(action => action.Button?.GetComponentInChildren<TMP_Text>(true)?.font)
            .FirstOrDefault(asset => asset != null);
        TextMeshProUGUI heading = CreateLabel(panel.transform, title, font);
        heading.fontSize = 58;
        heading.fontStyle = FontStyles.Bold;
        Place(heading.rectTransform, new Vector2(0, 112 + extraHeight * 0.5f), new Vector2(440, 82));

        for (int index = 0; index < actions.Length; index++)
        {
            var (button, label) = actions[index];
            if (button == null) continue;
            RectTransform rect = (RectTransform)button.transform;
            rect.SetParent(panel.transform, false);
            Place(rect, new Vector2(0, 22 + extraHeight * 0.5f - index * 74), new Vector2(412, 60));

            TMP_Text existingLabel = button.GetComponentInChildren<TMP_Text>(true);
            if (existingLabel != null) existingLabel.enabled = false;
            if (button.targetGraphic != null) button.targetGraphic.enabled = false;

            Image surface = CreateImage("Button surface", rect, Color.white);
            surface.raycastTarget = true;
            Stretch(surface.rectTransform);
            button.targetGraphic = surface;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = index == 0 ? Accent : Panel;
            colors.highlightedColor = new Color32(255, 213, 144, 255);
            colors.selectedColor = new Color32(255, 213, 144, 255);
            colors.pressedColor = new Color32(209, 147, 63, 255);
            button.colors = colors;

            if (index > 0)
            {
                Image labelBacking = CreateImage("Label background", surface.transform, Ink);
                Place(labelBacking.rectTransform, Vector2.zero, new Vector2(398, 46));
            }
            TextMeshProUGUI text = CreateLabel(surface.transform, label, font);
            text.fontSize = 27;
            text.color = index == 0 ? Ink : White;
            Stretch(text.rectTransform);
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateLabel(Transform parent, string value, TMP_FontAsset font)
    {
        var label = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        if (font != null) label.font = font;
        label.text = value;
        label.alignment = TextAlignmentOptions.Center;
        label.color = White;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}