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

    Material precipitation;
    readonly System.Collections.Generic.Dictionary<SpriteRenderer,ParticleSystem> showers=new();

    void SnowBelow(SpriteRenderer cloud, float width, bool far)
    {
        if(!precipitation)return;
        if(!showers.TryGetValue(cloud,out var snow))
        {
            var obj=new GameObject("Snowfall under "+cloud.name);
            obj.transform.SetParent(transform,false);
            obj.transform.position=cloud.transform.position-Vector3.up*(width*.066f);
            snow=obj.AddComponent<ParticleSystem>();
            snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=snow.main;
            main.duration=10;
            main.loop=true;
            main.prewarm=true;
            main.maxParticles=420;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=0;
            main.startLifetime=new ParticleSystem.MinMaxCurve(6,9);
            main.startSize=new ParticleSystem.MinMaxCurve(.09f,.24f);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var shape=snow.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(width*.7f,.5f,width*.16f);
            var wind=snow.velocityOverLifetime;
            wind.enabled=true;
            wind.space=ParticleSystemSimulationSpace.World;
            wind.x=new ParticleSystem.MinMaxCurve(-.32f,.58f);
            wind.y=new ParticleSystem.MinMaxCurve(-4.3f,-3.1f);
            wind.z=new ParticleSystem.MinMaxCurve(-.27f,.27f);
            var emission=snow.emission;emission.rateOverTime=far?30:42;
            var fade=snow.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.98f,.055f),new GradientAlphaKey(.86f,.69f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            var r=obj.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=precipitation;
            r.minParticleSize=.0026f;r.maxParticleSize=.0045f;
            r.shadowCastingMode=ShadowCastingMode.Off;
            showers.Add(cloud,snow);
            snow.Play();
        }
        snow.transform.SetPositionAndRotation(cloud.transform.position-Vector3.up*(width*.066f),
            Quaternion.Euler(0,cloud.transform.eulerAngles.y,0));
    }

    // Fixed mountain showers stay over the pass even as the sky layers follow the camera.
    static readonly Vector2[] SnowCells={
        new(-143,194),new(-204,176),new(-283,198),
        new(-130,266),new(-227,277),new(-307,324),new(-194,351)
    };
    SpriteRenderer[] ridgeClouds;
    Vector3[] bases;

    void PlaceSnowClouds()
    {
        if(!precipitation)return;
        var coast=FindFirstObjectByType<RockwellCoastalScenery>();
        if(!coast || !GameObject.Find("North ridge snow"))return;
        ridgeClouds=BuildLayer("Snow zone clouds",nearSprite,SnowCells.Length);
        bases=new Vector3[SnowCells.Length];
        for(int i=0;i<SnowCells.Length;i++)
        {
            Vector2 p=SnowCells[i];
            var cloud=ridgeClouds[i];
            cloud.name="Ridge cloud "+(i+1);
            // Allow room for the emitter width, drift and the trailing flakes.
            if(RockwellCoastalScenery.SnowDepth(p.x,p.y)<24)
            {
                cloud.enabled=false;
                continue;
            }
            float y=coast.FloorHeight(p.x,p.y)+31f;
            bases[i]=coast.TownCenter+new Vector3(p.x,y,p.y);
            cloud.transform.localScale=Vector3.one*(i%2==0?32f:38f);
        }
    }

    void DrawSnowClouds(Camera camera,float darkness)
    {
        if(ridgeClouds==null)return;
        for(int i=0;i<ridgeClouds.Length;i++)
        {
            var cloud=ridgeClouds[i];
            if(!cloud.enabled)continue;
            var p=bases[i]+Vector3.right*(2*Mathf.Sin(windTime*.13f+i));
            cloud.transform.SetPositionAndRotation(p,camera.transform.rotation);
            cloud.color=Color.Lerp(new Color(.83f,.89f,1,.95f),nearNight,darkness);
            SnowBelow(cloud,cloud.transform.localScale.x,true);
        }
    }

    private void Start()
    {
        if (!distantCutout || !nearCutout) return;
        if(cycle && cycle.SnowflakeArt)
        {
            precipitation=new Material(Resources.Load<Shader>("ComicSnowfall"));
            precipitation.mainTexture=cycle.SnowflakeArt;
        }
        origin = Camera.main ? Camera.main.transform.position : transform.position;
        distantSprite = CreateSprite(distantCutout);
        nearSprite = CreateSprite(nearCutout);
        distant = BuildLayer("Distant comic clouds", distantSprite, 6);
        near = BuildLayer("Near comic clouds", nearSprite, 4);
        PlaceSnowClouds();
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
        DrawSnowClouds(camera,darkness);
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
        if(precipitation)Destroy(precipitation);
        Destroy(distantSprite);
        Destroy(nearSprite);
    }
}
