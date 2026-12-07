using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class ComicMenuMotion
{
    internal static IEnumerator RevealCover(CanvasGroup cover, CanvasGroup masthead,
        CanvasGroup publication, CanvasGroup captions)
    {
        var rect = (RectTransform)masthead.transform;
        Vector2 rest = rect.anchoredPosition;
        const float duration = .46f;
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .34f, time));
            cover.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / .17f));
            masthead.alpha = t;
            publication.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, .39f, time));
            captions.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, duration, time));
            rect.anchoredPosition = rest + Vector2.up * (9 * (1 - t));
            yield return null;
        }
        cover.alpha = masthead.alpha = publication.alpha = captions.alpha = 1;
        rect.anchoredPosition = rest;
    }

    internal static IEnumerator Turn(RectTransform outgoing, RectTransform incoming, bool reverse, Color paper)
    {
        var leaf = reverse ? incoming : outgoing;
        var underneath = reverse ? outgoing : incoming;
        leaf.localScale = new Vector3(reverse ? .002f : 1, 1, 1);
        leaf.SetAsLastSibling();
        incoming.gameObject.SetActive(true);
        var shadow = ComicMenuPrototype.Box("TurnShadow", underneath, 0, 0, 0, underneath.rect.height);
        var contact = ShadowBand(shadow, 0, .24f);
        var middle = ShadowBand(shadow, .24f, .57f);
        var penumbra = ShadowBand(shadow, .57f, 1);
        var edge = ComicMenuPrototype.InkFill(
            ComicMenuPrototype.Box("PaperEdge", leaf, leaf.rect.width - 64, 0, 64, leaf.rect.height), paper);
        var bend = ComicMenuPrototype.InkFill(
            ComicMenuPrototype.Box("PaperBend", leaf, leaf.rect.width - 78, 0, 14, leaf.rect.height), Color.clear);
        var crease = ComicMenuPrototype.InkFill(
            ComicMenuPrototype.Box("PaperCrease", leaf, leaf.rect.width - 8, 0, 8, leaf.rect.height), paper);

        const float duration = .56f;
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, time / duration);
            float angle = (reverse ? 1 - t : t) * Mathf.PI * .5f;
            float open = Mathf.Clamp01(Mathf.Cos(angle));
            leaf.localScale = new Vector3(Mathf.Max(.002f, open), 1, 1);
            float fold = Mathf.Sin(t * Mathf.PI);
            float boundary = leaf.rect.width * open;
            shadow.anchoredPosition = new Vector2(boundary, 0);
            shadow.sizeDelta = new Vector2(
                Mathf.Min(leaf.rect.width - boundary, 92 * fold), underneath.rect.height);
            contact.color = new Color(.10f, .08f, .07f, .42f * fold);
            middle.color = new Color(.10f, .08f, .07f, .25f * fold);
            penumbra.color = new Color(.10f, .08f, .07f, .11f * fold);
            bend.color = new Color(.10f, .08f, .07f, .20f * fold);
            var tint = paper;
            tint.a = fold * .3f;
            edge.color = tint;
            tint.a = fold * .8f;
            crease.color = tint;
            yield return null;
        }
        outgoing.gameObject.SetActive(false);
        leaf.localScale = Vector3.one;
        edge.gameObject.SetActive(false);
        Object.Destroy(edge.gameObject);
        bend.gameObject.SetActive(false);
        Object.Destroy(bend.gameObject);
        crease.gameObject.SetActive(false);
        Object.Destroy(crease.gameObject);
        shadow.gameObject.SetActive(false);
        Object.Destroy(shadow.gameObject);
    }

    private static UnityEngine.UI.Image ShadowBand(RectTransform shadow, float start, float end)
    {
        var band = ComicMenuPrototype.Box("ShadowBand", shadow, 0, 0, 0, 0);
        band.anchorMin = new Vector2(start, 0);
        band.anchorMax = new Vector2(end, 1);
        band.offsetMin = band.offsetMax = Vector2.zero;
        return ComicMenuPrototype.InkFill(band, Color.clear);
    }

    internal static IEnumerator Zoom(RectTransform viewport, RectTransform panel, RawImage image,
        CanvasGroup surroundingPage, bool reverse)
    {
        const float duration = .86f;
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            LayoutZoom(viewport, panel, image, surroundingPage,
                Mathf.SmoothStep(0, 1, reverse ? 1 - time / duration : time / duration));
            yield return null;
        }
        LayoutZoom(viewport, panel, image, surroundingPage, reverse ? 0 : 1);
    }

    internal static void LayoutZoom(RectTransform viewport, RectTransform panel, RawImage image,
        CanvasGroup page, float t)
    {
        var startCenter = (Vector2)viewport.InverseTransformPoint(panel.TransformPoint(panel.rect.center));
        var startSize = (Vector2)viewport.InverseTransformVector(panel.TransformVector(panel.rect.size));
        if (startSize.x <= 0 || startSize.y <= 0)
            return;
        var rect = image.rectTransform;
        rect.anchoredPosition = Vector2.Lerp(startCenter, Vector2.zero, t);
        rect.sizeDelta = Vector2.Lerp(startSize, viewport.rect.size, t);
        CropToFill(image, rect.sizeDelta);
        image.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .19f, t)));
        page.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .9f, t));
    }

    internal static void CropToFill(RawImage image, Vector2 size)
    {
        if (image.texture == null || size.x <= 0 || size.y <= 0)
            return;
        float ratio = (size.x / size.y) / ((float)image.texture.width / image.texture.height);
        float width = Mathf.Min(1, ratio);
        float height = Mathf.Min(1, 1 / ratio);
        image.uvRect = new Rect((1 - width) * .5f, (1 - height) * .5f, width, height);
    }
}

internal sealed class ComicCaptionFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    private EventSystem events;
    private UnityEngine.UI.Button button;
    private UnityEngine.UI.Image border, face;
    private TMPro.TMP_Text label;
    private Color normal, ink, paper, orange, blue;
    private RectTransform captionInk;
    private UnityEngine.UI.Image focusMark;
    private bool hovered, down;
    private float submitUntil;

    internal void Configure(EventSystem eventSystem, UnityEngine.UI.Button target, UnityEngine.UI.Image outline,
        UnityEngine.UI.Image fill, TMPro.TMP_Text lettering, Color baseColor, Color dark, Color light,
        Color highlight, Color cool, RectTransform movablePrint, UnityEngine.UI.Image marker)
    {
        events = eventSystem;
        button = target;
        border = outline;
        face = fill;
        label = lettering;
        normal = baseColor;
        ink = dark;
        paper = light;
        orange = highlight;
        blue = cool;
        captionInk = movablePrint;
        focusMark = marker;
        Refresh();
    }

    private void OnDisable()
    {
        hovered = down = false;
        submitUntil = 0;
        if (captionInk != null)
            captionInk.anchoredPosition = Vector2.zero;
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        if (button == null)
            return;
        bool enabled = button.interactable;
        bool interactive = button.IsInteractable();
        bool selected = events.currentSelectedGameObject == gameObject;
        bool submitted = Time.unscaledTime < submitUntil;
        bool pressed = (interactive && down && hovered) || (enabled && submitted && (interactive || captionInk != null));
        Color outline = selected && interactive
            ? (pressed || normal == orange ? paper : orange)
            : ink;
        Color fill = !enabled ? Color.Lerp(normal, ink, .63f) : pressed ? ink :
            hovered && interactive ? (captionInk == null ? Color.Lerp(normal, paper, .58f) :
                Color.Lerp(normal, Color.white, .35f)) :
            selected && interactive ? Color.Lerp(normal, orange, .33f) : normal;
        label.color = pressed ? paper : enabled ? ink : PaperTint();
        if (captionInk == null)
        {
            border.color = outline;
            face.color = fill;
            return;
        }

        float ease = 1 - Mathf.Exp(-28 * Time.unscaledDeltaTime);
        border.color = Color.Lerp(border.color, outline, ease);
        // Change the pressed face and lettering together to keep contrast during the press.
        face.color = pressed || face.color == ink ? fill : Color.Lerp(face.color, fill, ease);
        focusMark.color = selected && interactive ? label.color : Color.clear;
        Vector2 offset = pressed ? new Vector2(6, -6) : hovered && interactive ? new Vector2(-2, 2) : Vector2.zero;
        captionInk.anchoredPosition = Vector2.Lerp(captionInk.anchoredPosition, offset, ease);
    }

    private Color PaperTint() => Color.Lerp(paper, blue, .5f);

    public void OnPointerEnter(PointerEventData data) => hovered = true;
    public void OnPointerExit(PointerEventData data) => hovered = false;
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left)
            down = true;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left)
            down = false;
    }
    public void OnSelect(BaseEventData data) => Refresh();
    public void OnDeselect(BaseEventData data) => Refresh();
    public void OnSubmit(BaseEventData data)
    {
        if (button.interactable)
            submitUntil = Time.unscaledTime + .12f;
    }
}

