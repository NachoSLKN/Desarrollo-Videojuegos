using UnityEngine;

public sealed class RockwellComicEffects : MonoBehaviour
{
    [SerializeField] private ComicImpactBurst burst;
    [SerializeField] private Texture2D clang, zap, whoosh, beep;
    private static RockwellComicEffects current;
    private Sprite clangSprite, zapSprite, whooshSprite, beepSprite;

    private void Awake()
    {
        clangSprite = Cutout(clang);
        zapSprite = Cutout(zap);
        whooshSprite = Cutout(whoosh);
        beepSprite = Cutout(beep);
    }

    private static Sprite Cutout(Texture2D texture)
    {
        if (!texture) return null;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(.5f, .5f), texture.width);
    }

    private void OnEnable() => current = this;
    private void OnDisable()
    {
        if (current == this) current = null;
    }

    public static void Scrap(Vector3 position)
    {
        if (current) current.Emit(current.clangSprite, position, 1f);
    }

    public static void EyeBeam(Vector3 position)
    {
        if (current) current.Emit(current.zapSprite, position, 1f);
    }

    public static void Flight(Vector3 position)
    {
        if (current) current.Emit(current.whooshSprite, position, 1.25f);
    }

    public static void Horn(Vector3 position)
    {
        if (current) current.Emit(current.beepSprite, position, .82f);
    }

    private void Emit(Sprite sprite, Vector3 position, float scale)
    {
        if (!burst || !sprite) return;
        var instance = Instantiate(burst, position, Quaternion.identity);
        instance.SetCaption(sprite);
        instance.SetScaleMultiplier(scale);
    }

    private void OnDestroy()
    {
        Destroy(clangSprite);
        Destroy(zapSprite);
        Destroy(whooshSprite);
        Destroy(beepSprite);
    }
}
