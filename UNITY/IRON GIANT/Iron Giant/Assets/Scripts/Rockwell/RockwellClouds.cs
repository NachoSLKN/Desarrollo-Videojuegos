using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public sealed class RockwellClouds : MonoBehaviour
{
    [SerializeField] private RockwellDayNight cycle;
    [SerializeField] private Texture2D distantCutout, nearCutout;
    [SerializeField] private Vector2 driftDegreesPerSecond = new(.24f, .52f);
    [SerializeField] private Color distantDay = new(1f, .80f, .68f, .76f);
    [SerializeField] private Color nearDay = new(1f, .88f, .77f, .88f);
    [SerializeField] private Color distantNight = new(.52f, .54f, .76f, .55f);
    [SerializeField] private Color nearNight = new(.61f, .60f, .86f, .72f);

    private SpriteRenderer[] distant, near;
    private Sprite distantSprite, nearSprite;
    private Vector3 origin;
    private float windTime;

    private void Start()
    {
        if (!distantCutout || !nearCutout) return;
        origin = Camera.main ? Camera.main.transform.position : transform.position;
        distantSprite = CreateSprite(distantCutout);
        nearSprite = CreateSprite(nearCutout);
        distant = BuildLayer("Distant comic clouds", distantSprite, 6);
        near = BuildLayer("Near comic clouds", nearSprite, 4);
    }

    private static Sprite CreateSprite(Texture2D cutout) => Sprite.Create(cutout,
        new Rect(0, 0, cutout.width, cutout.height), new Vector2(.5f, .5f), cutout.width);

    private SpriteRenderer[] BuildLayer(string label, Sprite sprite, int count)
    {
        var layer = new GameObject(label).transform;
        layer.SetParent(transform, false);
        var sprites = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var cloud = new GameObject("Cloud " + (i + 1)).AddComponent<SpriteRenderer>();
            cloud.transform.SetParent(layer, false);
            cloud.sprite = sprite;
            cloud.flipX = i % 2 == 1;
            cloud.shadowCastingMode = ShadowCastingMode.Off;
            cloud.receiveShadows = false;
            sprites[i] = cloud;
        }
        return sprites;
    }

    private void LateUpdate()
    {
        var camera = Camera.main;
        if (!camera || distant == null) return;
        windTime += Time.deltaTime;
        float darkness = cycle ? cycle.NightBlend : 0f;
        Draw(distant, camera, 126f, .77f, 41f, 37f, windTime * driftDegreesPerSecond.x,
            Color.Lerp(distantDay, distantNight, darkness));
        Draw(near, camera, 88f, .53f, 31f, 28f, 33f + windTime * driftDegreesPerSecond.y,
            Color.Lerp(nearDay, nearNight, darkness));
    }

    private void Draw(SpriteRenderer[] layer, Camera camera, float radius, float follow, float altitude,
        float width, float angleOffset, Color color)
    {
        var center = Vector3.Lerp(origin, camera.transform.position, follow);
        center.y = Mathf.Max(origin.y + altitude, camera.transform.position.y + altitude * .68f);
        for (int i = 0; i < layer.Length; i++)
        {
            float angle = (angleOffset + i * (360f / layer.Length)) * Mathf.Deg2Rad;
            var position = center + new Vector3(Mathf.Sin(angle) * radius, (i % 3 - 1) * 6f, Mathf.Cos(angle) * radius);
            var cloud = layer[i];
            cloud.transform.SetPositionAndRotation(position, camera.transform.rotation);
            cloud.transform.localScale = Vector3.one * (width * (i % 2 == 0 ? 1f : .76f));
            cloud.color = color;
        }
    }

    private void OnDestroy()
    {
        Destroy(distantSprite);
        Destroy(nearSprite);
    }
}
