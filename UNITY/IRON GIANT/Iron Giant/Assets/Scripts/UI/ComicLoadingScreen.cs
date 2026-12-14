using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ComicLoadingScreen : MonoBehaviour
{
    [SerializeField] private Image comicImage;
    [SerializeField] private Sprite[] comicCovers;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField, Min(0f)] private float minimumDisplayTime = 2f;
    [SerializeField, Min(.1f)] private float progressPerSecond = 2f;
    [SerializeField] private string directEntryFallback = "ComicMenuPrototype";
    [System.Serializable]
    private struct CoverCrop
    {
        public Sprite cover;
        [Range(0f, .4f)] public float bottomFraction;
    }

    [SerializeField] private CoverCrop[] coverCrops;
    private Sprite croppedCover;
    private AsyncOperation operation;

    private IEnumerator Start()
    {
        SelectCover();
        if (progressBar) progressBar.interactable = false;
        SetProgress(0f);

        operation = SceneTransition.BeginDestination(directEntryFallback);
        if (operation == null)
        {
            if (loadingText) loadingText.text = "NO SE PUDO CARGAR LA ESCENA";
            yield break;
        }

        operation.allowSceneActivation = false;
        float elapsed = 0f;
        float shown = 0f;
        while (operation.progress < .9f || shown < 1f || elapsed < minimumDisplayTime)
        {
            float step = Time.unscaledDeltaTime;
            elapsed += step;
            float loaded = Mathf.Clamp01(operation.progress / .9f);
            shown = Mathf.MoveTowards(shown, loaded, progressPerSecond * step);
            SetProgress(shown);
            yield return null;
        }
        SetProgress(1f);
        yield return null;
        operation.allowSceneActivation = true;
    }

    private void OnDestroy()
    {
        // A scene opened manually in the Editor must not leave the async queue blocked.
        if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
        if (croppedCover) Destroy(croppedCover);
    }

    private void SelectCover()
    {
        if (!comicImage) return;
        Sprite selected = null;
        int valid = 0;
        if (comicCovers != null)
            foreach (Sprite candidate in comicCovers)
                if (candidate && Random.Range(0, ++valid) == 0) selected = candidate;
        if (selected) comicImage.sprite = Illustrate(selected);
        comicImage.preserveAspect = true;
        if (comicImage.sprite && comicImage.TryGetComponent(out AspectRatioFitter fitter))
            fitter.aspectRatio = comicImage.sprite.rect.width / comicImage.sprite.rect.height;
    }

    // Crop preprinted progress only on the configured artwork. The source texture remains untouched.
    private Sprite Illustrate(Sprite cover)
    {
        if (coverCrops == null || cover.packed) return cover;
        foreach (CoverCrop crop in coverCrops)
        {
            if (crop.cover != cover || crop.bottomFraction <= 0f) continue;
            Rect rect = cover.rect;
            float bottom = Mathf.Round(rect.height * crop.bottomFraction);
            rect.yMin += bottom;
            croppedCover = Sprite.Create(cover.texture, rect, new Vector2(.5f,.5f),
                cover.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            croppedCover.name = cover.name;
            return croppedCover;
        }
        return cover;
    }

    private void SetProgress(float progress)
    {
        if (progressBar) progressBar.normalizedValue = progress;
        if (loadingText) loadingText.text = $"LOADING... {Mathf.FloorToInt(progress * 100f)}%";
    }
}