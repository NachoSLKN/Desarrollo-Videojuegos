using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ForestSky : MonoBehaviour
{
    [SerializeField] private Texture2D daySky, nightSky, sun, moon, treeLine;
    [SerializeField] private Light sceneLight;
    [SerializeField, Min(1f)] private float duration = 15f;
    [SerializeField, Range(0, 1)] private float treesParallax = .20f;
    [SerializeField] private Color nightTint = new(.58f, .61f, .80f);

    private SpriteRenderer day, night, solar, lunar, trees;
    private Camera cameraRig;
    private Vector3 normalPosition;
    private float normalSize, elapsed, blend;
    private Color originalLight;
    private bool running, toNight;
    public bool IsRunning => running;
    public bool IsNight { get; private set; }
    public bool IsReady => daySky && nightSky && sun && moon && treeLine;

    public void Initialize(Camera target)
    {
        cameraRig = target;
        if (sceneLight) originalLight = sceneLight.color;
        day = Layer("Day sky", daySky, -29);
        night = Layer("Night sky", nightSky, -28);
        solar = Layer("Sun", sun, -27);
        lunar = Layer("Moon", moon, -26);
        trees = Layer("Distant tree line", treeLine, -25);
    }

    public bool TryBegin()
    {
        if (!isActiveAndEnabled || !cameraRig || running) return false;
        normalPosition = cameraRig.transform.position;
        normalSize = cameraRig.orthographicSize;
        elapsed = 0f;
        toNight = !IsNight;
        running = true;
        return true;
    }

    public void Draw(float cameraX, float trailCenter, bool canStart, bool paused)
    {
        if (!cameraRig || !isActiveAndEnabled) return;
        if (canStart && Keyboard.current?[GameControls.Timelapse].wasPressedThisFrame == true)
            TryBegin();

        if (running)
        {
            if (!paused) elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            blend = toNight ? Mathf.SmoothStep(0f, 1f, t) : Mathf.SmoothStep(1f, 0f, t);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / .23f, (1f - t) / .23f));
            Vector3 frame = normalPosition + new Vector3(Mathf.Lerp(-1.3f, 1.3f, t), normalSize * .65f, 0f);
            cameraRig.transform.position = Vector3.Lerp(normalPosition, frame, weight);
            cameraRig.orthographicSize = Mathf.Lerp(normalSize, normalSize * .83f, weight);
            if (t >= 1f)
            {
                IsNight = toNight;
                RestoreCamera();
            }
        }

        float size = running ? normalSize : cameraRig.orthographicSize;
        float width = size * cameraRig.aspect;
        float offset = cameraX - trailCenter;
        Place(day, cameraX, normalY + size * .5f, width * 2.8f + 6f, size * 4f, Color.white);
        Place(night, cameraX, normalY + size * .5f, width * 2.8f + 6f, size * 4f, new Color(1f,1f,1f,blend));
        float sunHeight = normalY + size * Mathf.Lerp(.70f, -.26f, blend);
        float moonHeight = normalY + size * Mathf.Lerp(-.26f, .73f, blend);
        Place(solar, cameraX - width * .26f + blend * .55f, sunHeight, size * .49f, size * .49f,
            new Color(1f,1f,1f,1f - blend));
        Place(lunar, cameraX + width * .27f - (1f - blend) * .55f, moonHeight, size * .43f, size * .43f,
            new Color(1f,1f,1f,blend));
        Color tint = Color.Lerp(Color.white, nightTint, blend);
        Place(trees, cameraX - offset * treesParallax, normalY - size * .28f,
            width * 2.4f + 15f, size * 1.62f, tint);
        if (sceneLight) sceneLight.color = originalLight * tint;
    }

    private float normalY => running ? normalPosition.y : cameraRig.transform.position.y;

    private SpriteRenderer Layer(string label, Texture2D texture, int order)
    {
        var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(.5f, .5f), texture.height);
        renderer.sortingOrder = order;
        return renderer;
    }

    private static void Place(SpriteRenderer layer, float x, float y, float width, float height, Color color)
    {
        layer.transform.position = new Vector3(x, y, 9f);
        layer.transform.localScale = new Vector3(width / layer.sprite.bounds.size.x, height, 1f);
        layer.color = color;
    }

    private void RestoreCamera()
    {
        if (!running) return;
        running = false;
        if (cameraRig)
        {
            cameraRig.transform.position = normalPosition;
            cameraRig.orthographicSize = normalSize;
        }
    }

    private void OnDisable()
    {
        if (!cameraRig) return;
        RestoreCamera();
        blend = IsNight ? 1f : 0f;
        if (sceneLight) sceneLight.color = originalLight;
    }

    private void OnDestroy()
    {
        foreach (var layer in new[] { day, night, solar, lunar, trees })
            if (layer) Destroy(layer.sprite);
    }
}
