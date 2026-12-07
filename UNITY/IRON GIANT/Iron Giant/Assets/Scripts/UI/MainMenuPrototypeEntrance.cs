using UnityEngine;

/// <summary>Reveals the prototype's menu without affecting input or scene transitions.</summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class MainMenuPrototypeEntrance : MonoBehaviour
{
    [SerializeField, Min(.01f)] private float duration = .4f;
    [SerializeField, Min(0f)] private float lift = 10f;

    private RectTransform panel;
    private CanvasGroup canvasGroup;
    private Vector2 restingPosition;
    private float startTime;

    private void Awake()
    {
        panel = (RectTransform)transform;
        canvasGroup = GetComponent<CanvasGroup>();
        restingPosition = panel.anchoredPosition;
    }

    private void OnEnable()
    {
        startTime = Time.unscaledTime;
        Apply(0f);
    }

    private void Update()
    {
        float progress = Mathf.Clamp01((Time.unscaledTime - startTime) / duration);
        Apply(1f - Mathf.Pow(1f - progress, 3f));
    }

    private void OnDisable() => Apply(1f);

    private void Apply(float progress)
    {
        canvasGroup.alpha = progress;
        panel.anchoredPosition = restingPosition - Vector2.up * (lift * (1f - progress));
    }
}