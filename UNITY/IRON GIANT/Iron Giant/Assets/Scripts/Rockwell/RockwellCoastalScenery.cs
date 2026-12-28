using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class RockwellCoastalScenery : MonoBehaviour
{
    public const float SeaLevel = -1.65f;
    private const float OriginalHalfLength = 132.5f;
    private const float HalfLength = OriginalHalfLength * 2f;
    private static readonly Vector3 LakeCenter = new(-22f, 4f, 184f);

    public static float LakeRadius(float x, float z)
    {
        float u = (x - LakeCenter.x) / 19f, v = (z - LakeCenter.z) / 25f;
        return Mathf.Sqrt(u * u + v * v) + .05f * Mathf.Sin(x * .27f) * Mathf.Cos(z * .18f);
    }
    private static RockwellCoastalScenery activeCoast;
    void OnEnable()
    {
        if(nativeTerrain)activeCoast=this;
    }
    private Rect mapBounds;

    public static bool ReturnToTown(Transform actor, Transform view, ref bool returning, ref Vector3 direction)
    {
        var coast = activeCoast;
        if (!coast || coast.gameObject.scene != actor.gameObject.scene)
            return returning = false;

        Vector3 p = actor.position - coast.origin;
        Rect bounds = coast.mapBounds;
        float clearance = Mathf.Min(Mathf.Min(p.x - bounds.xMin, bounds.xMax - p.x),
                                    Mathf.Min(p.z - bounds.yMin, bounds.yMax - p.z));
        // Keep steering until well inside the edge, including at corners.
        returning = clearance <= (returning ? 10f : 5f);
        if (!returning) return false;
        direction = new Vector3(-p.x, 0f, -p.z).normalized;
        if (view && view.TryGetComponent<ThirdPersonCamera>(out var orbit))
            orbit.FaceDirection(direction);
        return true;
    }
    private static readonly Color Ink = new(.17f, .20f, .22f);
    private static readonly Color Cream = new(.89f, .77f, .57f);
    private static readonly Color Glass = new(.25f, .36f, .40f);
    private readonly List<Mesh> meshes = new();
    private readonly List<Material> materials = new();
    private readonly List<TextMeshPro> signs = new();
    private readonly List<Light> windowLights = new();
    private Vector3 origin;
    public Vector3 TownCenter => origin;
    private Material architecture;
    private TMP_FontAsset lettering;
    private Mesh roof;
    private Terrain nativeTerrain;
    private Rect nativeFootprint;
    private int groundLayer;
    private float nextSignCheck;
    private Material windowGlass;
    private Texture2D lighthousePrint;
    private RockwellDayNight cycle;
    private Light lighthouseLight;
    private Light beacon;
    public static bool WaterAt(Vector3 position,out float level)
    {
        level=0;
        var coast=activeCoast;
        if(!coast||ForestChapter.Active||SeaPrologue.Active)return false;
        Vector3 p=position-coast.origin;
        bool lake=LakeRadius(p.x,p.z)<=1;
        if(!lake&&(p.x<Shore(p.z)+1.45f||p.x>299.5f||Mathf.Abs(p.z)>HalfLength+46))return false;
        level=coast.origin.y+(lake?LakeCenter.y:SeaLevel);
        return true;
    }

    private LineRenderer beaconRay;
    private FracturableTarget buildingProfile;
    public Transform LighthouseLandmark { get; private set; }
    private static readonly Color DayGlass = new(.25f,.36f,.40f);
    private static readonly Color NightGlass = new(.98f,.67f,.33f);

    public void Build(Vector3 roadsideOrigin, Material surface, Terrain existingTerrain, Texture2D paintedLighthouse,
        bool unified, Transform charcoalPine, FracturableTarget profile)
    {
        buildingProfile = profile;
        origin = roadsideOrigin;
        architecture = surface;
        nativeTerrain = existingTerrain;
        lighthousePrint = paintedLighthouse;
        Vector3 start = nativeTerrain.transform.position - origin;
        Vector3 size = nativeTerrain.terrainData.size;
        nativeFootprint = new Rect(start.x, start.z, size.x, size.z);
        groundLayer = nativeTerrain.gameObject.layer;
        lettering = TMP_Settings.defaultFontAsset ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        cycle = FindFirstObjectByType<RockwellDayNight>();
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit)
        {
            windowGlass = new Material(unlit) { name = "Rockwell glazing" };
            windowGlass.SetColor("_BaseColor",DayGlass);
            materials.Add(windowGlass);
        }
        if (unified)
        {
            mapBounds=nativeFootprint;
            if(nativeFootprint.xMax>130 && nativeFootprint.yMin< -115 && nativeFootprint.yMax>115)ShapeBay();
        }
        else BuildLand();
        BuildWater();
        activeCoast = this;
        if (!FindFirstObjectByType<RockwellForest>()) BuildTrees(charcoalPine);
        if(unified && nativeFootprint.width>400)
        {
            BuildNorthRidge();
            if (cycle) cycle.BindRidge(this);
        }
        PaintStreet();
        BuildStreet();
        PeriodBenches();
        StockLake();
        BuildLighthouse();
        WorkingHarbor();
        RockwellLayout.DetailLevels(transform);
    }

    private void LateUpdate()
    {
        Swim();
        if (beacon && beacon.isActiveAndEnabled)
        {
            Vector3 lens = beacon.transform.position;
            // Sweep the sea sector on a clock, independently of boats and actors.
            const float length=79f;
            beacon.transform.rotation=Quaternion.Euler(3,90+65*Mathf.Sin(Time.time*.46f),0);
            beacon.range=length;
            beaconRay.SetPosition(0, lens);
            beaconRay.SetPosition(1, lens + beacon.transform.forward * length);
        }
        if (Time.unscaledTime < nextSignCheck) return;
        nextSignCheck = Time.unscaledTime + .12f;
        float darkness = cycle ? cycle.NightBlend : 0f;
        if (windowGlass) windowGlass.SetColor("_BaseColor", Color.Lerp(DayGlass, NightGlass, darkness));
        foreach (var light in windowLights)
            if(light)light.intensity = Mathf.Lerp(.025f, .52f, darkness);
        if (lighthouseLight)
            lighthouseLight.intensity = Mathf.Lerp(.30f, 2.4f, darkness);
        if (beacon)
        {
            beacon.intensity = Mathf.Lerp(150f,480f,darkness);
            beaconRay.startColor = beaconRay.endColor = new Color(1f, .88f, .57f, Mathf.Lerp(.35f,.78f,darkness));
        }
        var camera = Camera.main;
        foreach (var sign in signs)
        {
            if(!sign)continue;
            Vector3 offset = camera ? camera.transform.position - sign.transform.position : Vector3.zero;
            sign.GetComponent<MeshRenderer>().enabled = camera && offset.sqrMagnitude < 34f * 34f &&
                Vector3.Dot(-sign.transform.forward, offset) > .3f;
        }
    }

    public static float Shore(float z) => Mathf.Abs(z)<112 ? Mathf.Max(OriginalShore(z),BayEdge(z)) : OriginalShore(z);
    static float OriginalShore(float z)
    {
        // Reflect the coastline at each old edge to add an equal area of dry land.
        if (Mathf.Abs(z) > OriginalHalfLength)
            z = Mathf.Sign(z) * (HalfLength - Mathf.Abs(z));
        float cape = Mathf.SmoothStep(0f, 19f, Mathf.InverseLerp(37f, 105f, Mathf.Abs(z)));
        return 81f + Mathf.Cos((z + 11f) * .052f) * 7f + Mathf.Sin(z * .12f) * 2.5f - cape;
    }

    public static float LandscapeHeight(float x, float z)
    {
        float d = Shore(z) - x;
        if (d < 0f) return -.95f + Mathf.Max(-24f, d * .48f);
        float bank = Mathf.SmoothStep(-.95f, 1.65f, Mathf.InverseLerp(0f, 14f, d));
        float outskirts = Mathf.Max(Mathf.InverseLerp(35f, 49f, x), Mathf.InverseLerp(59f, 76f, Mathf.Abs(z)));
        outskirts = Mathf.Max(outskirts, Mathf.InverseLerp(-62f, -82f, x));
        float town = Mathf.SmoothStep(0f, 1f, outskirts);
        float rise = Hill(x, z, 41f, -74f, 43f, 46f, 23f)
                   + Hill(x, z, 50f, 69f, 44f, 51f, 30f)
                   + Hill(x, z, 13f, 102f, 38f, 46f, 16f)
                   + Hill(x, z, 56f, -12f, 24f, 35f, 6f)
                   + Hill(x, z, -93f, -38f, 45f, 57f, 22f)
                   + Hill(x, z, -90f, 53f, 51f, 60f, 29f)
                   + Hill(x, z, -38f, -104f, 54f, 48f, 22f)
                   + Hill(x, z, -49f, 94f, 58f, 46f, 18f);
        if (Mathf.Abs(z) > OriginalHalfLength)
        {
            rise += Hill(x, z, -82f, 197f, 67f, 64f, 35f)
                  + Hill(x, z, 27f, 181f, 46f, 48f, 19f)
                  + Hill(x, z, -9f, 251f, 75f, 67f, 39f)
                  + Hill(x, z, -93f, -182f, 50f, 49f, 23f)
                  + Hill(x, z, 21f, -205f, 62f, 72f, 32f)
                  + Hill(x, z, -68f, -248f, 64f, 67f, 37f);
        }
        float rock = (Mathf.PerlinNoise(x * .22f + 11f, z * .22f + 17f) - .5f) * 2.2f;
        float headland = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 94f, Mathf.Abs(z)));
        float cliff = headland * Mathf.SmoothStep(0f, 7.5f, Mathf.InverseLerp(0f, 4f, d));
        float height = town * (bank + (rise + rock + cliff) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 7f, d)));
        float radius = LakeRadius(x,z);
        if (radius >= 2.4f) return height;
        float basin = LakeCenter.y + Mathf.Clamp((radius - 1f) * 7f, -4f, 2f);
        return Mathf.SmoothStep(basin, height, Mathf.InverseLerp(1.35f, 2.4f, radius));
    }

    public float FloorHeight(float x, float z)
    {
        float edgeX = Mathf.Clamp(x, nativeFootprint.xMin, nativeFootprint.xMax);
        float edgeZ = Mathf.Clamp(z, nativeFootprint.yMin, nativeFootprint.yMax);
        float distance = Vector2.Distance(new Vector2(x, z), new Vector2(edgeX, edgeZ));
        float landscape = LandscapeHeight(x, z);
        if (distance >= 10f) return landscape;
        Vector3 nativePoint = origin + new Vector3(edgeX, 0f, edgeZ);
        float existing = nativeTerrain.SampleHeight(nativePoint) + nativeTerrain.transform.position.y - origin.y;
        return Mathf.SmoothStep(existing, landscape, distance / 10f);
    }

    private static float Hill(float x, float z, float cx, float cz, float rx, float rz, float height)
    {
        float dx = (x - cx) / rx;
        float dz = (z - cz) / rz;
        return Mathf.SmoothStep(height, 0f, Mathf.Clamp01(dx * dx + dz * dz));
    }

    private void BuildLand()
    {
        var xs = Grid(-119f, 132f, nativeFootprint.xMin, nativeFootprint.xMax);
        var zs = Grid(-HalfLength, HalfLength, nativeFootprint.yMin, nativeFootprint.yMax);
        int columns = xs.Count, rows = zs.Count;
        mapBounds = Rect.MinMaxRect(xs[0], zs[0], xs[columns - 1], zs[rows - 1]);
        var points = new Vector3[columns * rows];
        var regions = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            int i = row * columns + column;
            float x = xs[column], z = zs[row];
            points[i] = new Vector3(x, FloorHeight(x, z), z);
            if (row == rows - 1 || column == columns - 1) continue;
            Vector2 center = new((x + xs[column + 1]) * .5f, (z + zs[row + 1]) * .5f);
            if (nativeFootprint.Contains(center)) continue;
            float shore = Shore(center.y) - center.x;
            float steepness = Mathf.Abs(FloorHeight(xs[column + 1], z) - FloorHeight(x, zs[row + 1]));
            int region = shore < 0f ? 3 : shore < 8f && Mathf.Abs(z) < 54f ? 1 :
                shore < 8f || steepness > 2.3f ? 2 : 0;
            var indices = regions[region];
            indices.Add(i);
            indices.Add(i + columns);
            indices.Add(i + 1);
            indices.Add(i + 1);
            indices.Add(i + columns);
            indices.Add(i + columns + 1);
        }

        var terrain = NewMesh("Rockwell coastal terrain", points, regions);
        var land = MeshObject("Rocky headland and beach", terrain, Vector3.zero, Vector3.one,
            MakeMaterial(new Color(.37f, .43f, .32f)), MakeMaterial(new Color(.74f, .64f, .48f)),
            MakeMaterial(new Color(.40f, .40f, .42f)), MakeMaterial(new Color(.25f, .33f, .34f)));
        land.layer = groundLayer;
        land.AddComponent<MeshCollider>().sharedMesh = terrain;
    }

    private void BuildWater()
    {
        // The entire rim is buried in the sloping bank.
        var lake = GameObject.Find("North woods lake") ? null : Primitive("North woods lake", PrimitiveType.Cylinder, LakeCenter - Vector3.up * .05f,
            new Vector3(44f, .05f, 58f), new Color(.15f,.39f,.44f), false);
        var ocean=Box("Atlantic water",new Vector3(174,SeaLevel,0),Vector3.one,Color.white);
        foreach(var body in new[]{lake,ocean})
        {
            if (!body) continue;
            bool calm=body==lake;
            var surface=body.GetComponent<MeshRenderer>();
            surface.shadowCastingMode=ShadowCastingMode.Off;
            var preset=CourseSea.Preset(calm,false);
            materials.Add(preset);
            surface.sharedMaterial=preset;
            body.transform.localScale=Vector3.one;
            body.transform.position+=Vector3.up*(calm?.05f:0);
            var grid=CourseSea.Grid(calm?44:251,calm?58:Mathf.Max(nativeFootprint.height,2*HalfLength)+92,calm?42:80,calm?54:220);
            meshes.Add(grid);
            body.GetComponent<MeshFilter>().sharedMesh=grid;
        }
        ocean.AddComponent<CourseSea>().Breakers(origin+Vector3.up*SeaLevel);
    }

    private static List<float> Grid(float start, float end, float seamStart, float seamEnd)
    {
        var axis = new List<float> { seamStart, seamEnd };
        for (float sample = start; sample <= end; sample += 2.5f)
        {
            if (Mathf.Abs(sample - seamStart) > .18f && Mathf.Abs(sample - seamEnd) > .18f)
                axis.Add(sample);
        }
        axis.Sort();
        return axis;
    }

    public void Ribbon(string name, Vector2 start, Vector2 end, float width, float lift, Color color, Material material = null)
    {
        Vector2 direction = end - start;
        Vector2 side = new Vector2(direction.y, -direction.x).normalized * (width * .5f);
        int segments = Mathf.Max(1, Mathf.CeilToInt(direction.magnitude / 2f));
        var vertices = new Vector3[(segments + 1) * 2];
        var triangles = new List<int>(segments * 6);
        for (int i = 0; i <= segments; i++)
        {
            Vector2 point = Vector2.Lerp(start,end,i / (float)segments);
            Vector2 left = point - side;
            Vector2 right = point + side;
            int index = i * 2;
            vertices[index] = new Vector3(left.x,FloorHeight(left.x,left.y)+lift,left.y);
            vertices[index+1] = new Vector3(right.x,FloorHeight(right.x,right.y)+lift,right.y);
            if (i == segments) continue;
            triangles.Add(index); triangles.Add(index+2); triangles.Add(index+1);
            triangles.Add(index+1); triangles.Add(index+2); triangles.Add(index+3);
        }
        var mesh = NewMesh(name,vertices,new[] { triangles });
        var item = MeshObject(name,mesh,Vector3.zero,Vector3.one,material ? material : architecture);
        if (!material)
        {
            var renderer = item.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor",color);
            renderer.SetPropertyBlock(block);
        }
    }


    // A thin render-only layer follows the existing terrain and collider.
    // Signed distance to the drift. Keep the end of SnowValley and its shoulders clear.
    public static float SnowDepth(float x, float z)
    {
        // The northwestern plateau continues to the terrain edges. Keep town and lake temperate.
        float contour = (Mathf.PerlinNoise(x*.018f,z*.018f)-.5f)*14f;
        float edge = 160f - new Vector2((x+277)*.708f,z-265).magnitude + contour;
        float pass = 54f - new Vector2(x+144,z-184).magnitude;
        edge = Mathf.Max(edge,pass);
        // Keep the utility road, its western slopes and the station apron clear.
        float apron = 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,75,Mathf.Abs(z-301)));
        float ridgeLine = -366f + 22f*apron + 10f*Mathf.PerlinNoise(1.7f,z*.027f);
        edge = Mathf.Min(edge,x-ridgeLine);
        return Mathf.Min(edge, Mathf.Max(Mathf.Abs(x+141)-5,z-152));
    }

    public static float SnowLift(float x,float z) =>
        Mathf.Lerp(-.32f,.09f+.07f*Mathf.PerlinNoise(x*.18f,z*.18f),
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2,1,SnowDepth(x,z))));

    private void BuildNorthRidge()
    {
        var snow=Resources.Load<Material>("RockwellSnow");
        var moss=Resources.Load<Material>("RockwellMoss");
        if(!snow || !moss || !snow.shader.isSupported || !moss.shader.isSupported)return;
        const float cx=-141,cz=186;
        if (!GameObject.Find("North ridge snow"))
        {
        const int n=201;
        var vertices=new Vector3[n*n];
        var surface=new List<int>();
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            float x=cx+i-100,z=cz+j-100;
            int k=j*n+i;
            float lift=SnowLift(x,z);
            vertices[k]=new Vector3(x,FloorHeight(x,z)+lift,z);
            if(i==0||j==0||SnowDepth(x,z)<-3)continue;
            surface.Add(k-n-1);surface.Add(k-1);surface.Add(k);
            surface.Add(k-n-1);surface.Add(k);surface.Add(k-n);
        }
        var ground=NewMesh("Snow drift",vertices,new[]{surface});
        MeshObject("North ridge",ground,Vector3.zero,Vector3.one,snow);
        var random=new System.Random(489);
        var needles=new List<Vector3>();
        var triangles=new List<int>();
        for(int i=0;i<106;i++){
            float angle=i*2.4f, radius=i<64?4+23*(float)random.NextDouble():30+12*(float)random.NextDouble();
            float x=cx+Mathf.Cos(angle)*radius,z=cz+Mathf.Sin(angle)*radius;
            if(SnowDepth(x,z)<3)continue;
            Vector3 foot=new Vector3(x,FloorHeight(x,z),z);
            float h=3+4*(float)random.NextDouble();
            for(int tier=0;tier<3;tier++){
                int tip=needles.Count;
                var center=foot+Vector3.up*h*(tier*.22f-.04f);
                needles.Add(center+Vector3.up*h*.56f);
                for(int k=0;k<6;k++){
                    float a=k*Mathf.PI/3;
                    needles.Add(center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*h*(.27f-tier*.06f));
                    triangles.Add(tip);triangles.Add(tip+1+(k+1)%6);triangles.Add(tip+1+k);
                }
            }
        }
        var pines=NewMesh("Snow boughs",needles.ToArray(),new[]{triangles});
        MeshObject("Snow pines",pines,Vector3.zero,Vector3.one,snow);
        }
        for(int i=0;i<24;i++){
            bool onRidge=i<9||i>=14;
            float x=onRidge?cx+(i<9?20:38)*Mathf.Cos(i*4):LakeCenter.x+26*Mathf.Cos(i);
            float z=onRidge?cz+(i<9?22:36)*Mathf.Sin(i):LakeCenter.z+33*Mathf.Sin(i);
            if(onRidge && SnowDepth(x,z)<2)continue;
            var stone=Primitive(onRidge?"Snow ledge":"Moss stone",PrimitiveType.Sphere,
                new Vector3(x,FloorHeight(x,z)-.23f,z),new Vector3(3.2f,1.9f,2.1f),Color.gray,false);
            var renderer=stone.GetComponent<MeshRenderer>();
            renderer.SetPropertyBlock(null);
            renderer.sharedMaterial=onRidge?snow:moss;
        }
    }

    private void BuildTrees(Transform charcoalPine)
    {
        var rng = new System.Random(504);
        var variety = new System.Random(812);
        var parts = charcoalPine ? charcoalPine.GetComponentsInChildren<MeshFilter>() : System.Array.Empty<MeshFilter>();
        var batches = new Dictionary<Material, List<CombineInstance>>();
        var points = new List<Vector3>();
        var indices = new[] { new List<int>(), new List<int>() };
        // Keep the original random sequence intact before populating the outer ridges.
        const int originalSamples = 1400;
        const int forestSamples = 1800;
        var occupied = new HashSet<Vector2Int>();
        for (int i = 0; i < originalSamples * 2 + forestSamples; i++)
        {
            float x = Mathf.Lerp(-117f, 81f, (float)rng.NextDouble());
            float t = (float)rng.NextDouble();
            float z = i < originalSamples ? Mathf.Lerp(-124f, 124f, t)
                : (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(OriginalHalfLength, HalfLength - 2f, t);
            bool forest = i >= originalSamples * 2;
            if (forest)
            {
                x = LakeCenter.x + Mathf.Lerp(-53f,53f,(float)rng.NextDouble());
                z = LakeCenter.z + Mathf.Lerp(-60f,60f,t);
                if (LakeRadius(x,z) > 2.35f) continue;
            }
            if (nativeFootprint.width > 600f && ((x < 27 && z > -45 && z < 94) || (z >= 94 && z < 150 && Mathf.Abs(x+21)<7))) continue;
            if (nativeFootprint.width > 400f && (LakeRadius(x,z) < 1.48f ||
                (x < -18f && Mathf.Abs(z + 50f) < 5f))) continue;
            if (nativeFootprint.width > 600 && x > 18 && x < 72 && Mathf.Abs(z-20)<6) continue;
            float y = FloorHeight(x, z);
            if ((!forest && y < 3.2f) || Shore(z) - x < 7f || LakeRadius(x,z) < 1.18f) continue;
            if (LakeRadius(x,z) < 2.4f && !occupied.Add(new Vector2Int(Mathf.FloorToInt(x/2.5f), Mathf.FloorToInt(z/2.5f)))) continue;
            float scale = Mathf.Lerp(1.7f, 4.1f, (float)rng.NextDouble());
            var root = new Vector3(x, y, z);
            if (parts.Length > 0 && variety.NextDouble() < .22)
            {
                var pose = Matrix4x4.TRS(root - Vector3.up * .12f,
                    Quaternion.Euler(0f, (float)variety.NextDouble() * 360f, 0f), Vector3.one * (scale / 3.6f));
                foreach (var part in parts)
                {
                    var material = part.GetComponent<MeshRenderer>().sharedMaterial;
                    if (!batches.TryGetValue(material, out var batch)) batches[material] = batch = new();
                    batch.Add(new CombineInstance { mesh = part.sharedMesh,
                        transform = pose * charcoalPine.worldToLocalMatrix * part.transform.localToWorldMatrix });
                }
                continue;
            }
            for (int tier = 0; tier < 3; tier++)
            {
                float radius = scale * (.28f - tier * .059f);
                int start = points.Count;
                var basePoint = root + Vector3.up * scale * (.14f + tier * .19f);
                points.Add(basePoint + Vector3.up * scale * .53f);
                for (int edge = 0; edge < 5; edge++)
                {
                    float angle = edge * (Mathf.PI * .4f);
                    points.Add(basePoint + new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle)) * radius);
                }
                for (int edge = 0; edge < 5; edge++)
                {
                    var target = indices[(i / 4 + tier) % 2];
                    target.Add(start);
                    target.Add(start + edge + 1);
                    target.Add(start + (edge + 1) % 5 + 1);
                }
            }
        }
        foreach (var batch in batches)
        {
            var mesh = new Mesh { name = "Charcoal pine grove", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(batch.Value.ToArray());
            meshes.Add(mesh);
            MeshObject("Charcoal pines", mesh, Vector3.zero, Vector3.one, batch.Key);
        }
        MeshObject("Pine ridges", NewMesh("Cape pine silhouettes",points.ToArray(),indices),
            Vector3.zero, Vector3.one, MakeMaterial(new Color(.22f,.30f,.27f)),
            MakeMaterial(new Color(.31f,.38f,.31f)));
    }

    // Keep facade details, lights and signs on the same damage target as the walls.
    private void GroupBuilding(int first, string name, Vector3 center, Vector3 size)
    {
        if (!buildingProfile) return;
        var root = new GameObject(name).transform;
        root.position = origin + center;
        root.localScale = new Vector3(size.x / 3.2f, size.y / 3f, size.z / 2.7f);
        while (transform.childCount > first)
            transform.GetChild(first).SetParent(root, true);
        root.SetParent(transform, true);
        root.gameObject.AddComponent<FracturableTarget>().CopyProfileFrom(buildingProfile);
        root.gameObject.AddComponent<FractureBurn>();
    }

    readonly List<Transform> minnows=new();
    void StockLake()
    {
        for(int i=0;i<15;i++)
        {
            var fish=Primitive("Brook minnow",PrimitiveType.Sphere,LakeCenter,
                new Vector3(.105f,.11f,.38f),i%3==0?new Color(.84f,.52f,.21f):new Color(.24f,.56f,.53f),false).transform;
            for(int j=-1;j<=1;j+=2)
            {
                var fin=Primitive("Forked tail",PrimitiveType.Sphere,LakeCenter+new Vector3(0,j*.034f,-.19f),
                    new Vector3(.038f,.052f,.14f),new Color(.1f,.26f,.26f),false).transform;
                fin.rotation=Quaternion.Euler(j*34,0,0);
                fin.SetParent(fish,true);
            }
            minnows.Add(fish);
        }
        Swim();
    }

    void Swim()
    {
        for(int i=0;i<minnows.Count;i++)
        {
            float angle=Time.time*(.17f+i/5*.03f)+i/5*2.1f+i%5*.116f;
            float radius=10+i%3*.75f;
            var dir=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle)*1.32f);
            var position=origin+LakeCenter+new Vector3(Mathf.Cos(angle)*radius,
                -.016f+.028f*Mathf.Sin(3*angle+i),Mathf.Sin(angle)*radius*1.32f);
            minnows[i].SetPositionAndRotation(position,Quaternion.LookRotation(dir)*Quaternion.Euler(0,8*Mathf.Sin(Time.time*9+i),0));
        }
    }

    void PeriodBenches()
    {
        var station=Resources.Load<GameObject>("RockwellPeriod/StationFurniture");
        if(!station)return;
        foreach(var part in station.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!part.sharedMesh || !part.name.ToLowerInvariant().Contains("wood bench"))continue;
            var oak=MakeMaterial(new Color(.45f,.23f,.105f));
            for(int side=-1;side<=1;side+=2)
            {
                var bench=MeshObject("Main Street oak bench",part.sharedMesh,Vector3.zero,Vector3.one,oak);
                var t=bench.transform;
                t.rotation=part.transform.rotation;
                t.localScale=part.transform.lossyScale;
                var r=bench.GetComponent<Renderer>();
                if(r.bounds.size.x>r.bounds.size.z)t.Rotate(Vector3.up,90,Space.World);
                if(side<0)t.Rotate(Vector3.up,180,Space.World);
                t.localScale*=1.72f/Mathf.Max(.01f,r.bounds.size.z);
                t.position+=origin+new Vector3(side*4.12f,.1f+r.bounds.extents.y,side>0?-6.65f:3.45f)-r.bounds.center;
            }
            break;
        }
    }

    bool Farmhouse(Vector2 lot,float grade)
    {
        var model=Resources.Load<GameObject>("RockwellPeriod/CapeFarm");
        if(!model)return false;
        int first=transform.childCount;
        var house=Instantiate(model,transform,false);
        house.name="Painted farmhouse";
        var parts=house.GetComponentsInChildren<MeshRenderer>();
        if(parts.Length==0){Destroy(house);return false;}
        var paint=MakeMaterial(Color.white);
        paint.mainTexture=Resources.Load<Texture2D>("RockwellPeriod/CapePaint");
        var bounds=parts[0].bounds;
        foreach(var part in parts)
        {
            bounds.Encapsulate(part.bounds);
            var slots=part.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=paint;
            part.sharedMaterials=slots;
        }
        var anchor=origin+new Vector3(lot.x,grade,lot.y);
        float scale=5.2f/Mathf.Max(.01f,bounds.size.x,bounds.size.z);
        house.transform.position=anchor-(bounds.center-house.transform.position-Vector3.up*bounds.extents.y)*scale;
        house.transform.localScale*=scale;
        var size=bounds.size*scale;
        var center=anchor+Vector3.up*size.y*.5f;
        var hit=house.AddComponent<BoxCollider>();
        hit.center=house.transform.InverseTransformPoint(center);
        var local=house.transform.InverseTransformVector(size*.86f);
        hit.size=new Vector3(Mathf.Abs(local.x),Mathf.Abs(local.y),Mathf.Abs(local.z));
        GroupBuilding(first,"Farmhouse building",center-origin,size);
        return true;
    }

    public void IndustrialLandmarks(Transform gate,Transform station)
    {
        Color steel=new(.26f,.32f,.34f), rust=new(.55f,.21f,.1f), brass=new(.88f,.58f,.24f);
        if(gate)
        {
            // Keep the workshop door and the waiting spot clear.
            for(int i=0;i<6;i++)
            {
                float side=i%2==0?1:-1;
                Vector3 p=gate.position-origin+new Vector3(side<0?-17:18+i/2*4,0,-5-i/2*10);
                p.y=FloorHeight(p.x,p.z);
                float h=8+i*1.63f;
                for(int tier=0;tier<4;tier++)
                    Box("Pressed steel",p+Vector3.up*(tier*.89f+.45f),new Vector3(6-tier,.91f,4.2f),tier%2==0?steel:rust)
                        .transform.rotation=Quaternion.Euler(0,tier*21+i*35,0);
                Box("Welded column",p+Vector3.up*h*.5f,new Vector3(.55f,h,.65f),rust);
                for(int k=0;k<3;k++)
                {
                    var joint=p+Vector3.up*(h-2*k);
                    var rot=Quaternion.Euler(0,i*35+k*50,24+k*21);
                    Box("Mobile spar",joint,new Vector3(7,.25f,.31f),steel).transform.rotation=rot;
                    for(int j=-1;j<=1;j+=2)
                    {
                        var hub=joint+rot*Vector3.right*(3.28f*j);
                        Primitive("Salvaged flywheel",PrimitiveType.Cylinder,hub,new Vector3(1.7f,.17f,1.7f),j>0?rust:brass,false)
                            .transform.rotation=rot*Quaternion.Euler(90,0,0);
                        Box("Axle pin",hub,new Vector3(.36f,.36f,.7f),steel).transform.rotation=rot;
                    }
                }
            }
        }
        OuterWorks(gate,station);
        if(!station)return;
        var basePoint=station.position-origin;
        for(int side=-1;side<=1;side+=2)
        {
            var tower=basePoint+new Vector3(side*9,0,6);
            for(int j=-1;j<=1;j+=2)
                Box("Switchyard gantry",tower+new Vector3(j*2,5,0),new Vector3(.32f,11,.35f),steel);
            for(int n=0;n<5;n++)
            {
                var at=tower+Vector3.up*(n*2+1);
                Box("Truss brace",at,new Vector3(4.5f,.14f,.22f),steel).transform.rotation=Quaternion.Euler(0,0,n%2==0?26:-26);
            }
            Box("Transmission crossarm",tower+Vector3.up*10,new Vector3(7,.37f,.52f),steel);
            for(int n=-1;n<=1;n++)
            {
                var at=tower+Vector3.right*n*2.1f;
                Primitive("Transformer tank",PrimitiveType.Cylinder,at+new Vector3(0,2,2),new Vector3(1.9f,2,1.9f),steel,false);
                for(int k=0;k<4;k++)
                    Primitive("Porcelain bushing",PrimitiveType.Cylinder,at+Vector3.up*(10.3f+k*.25f),new Vector3(.61f,.09f,.61f),Cream,false);
            }
        }
        Box("Transmission cable",basePoint+new Vector3(0,11.06f,6),new Vector3(22.2f,.055f,.055f),Ink);
    }

    private void BuildStreet()
    {
        roof = NewMesh("Gable roof module", new[] {
            new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(0,1,-.5f),
            new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(0,1,.5f)
        }, new[] { new List<int>{0,2,1,3,4,5,0,3,5,0,5,2,1,2,5,1,5,4} });
        var colors = new[] {new Color(.72f,.41f,.25f),new Color(.56f,.62f,.60f),
            new Color(.73f,.62f,.40f),new Color(.51f,.42f,.44f)};
        var shops = new[] {"HARBOR PHARMACY", "ANNIE'S DINER", "COASTAL HARDWARE", "RECORD SHOP",
            "POST OFFICE", "BAKERY", "BARBER", "GENERAL STORE"};
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            int side = sideIndex == 0 ? -1 : 1;
            Ribbon("Main street sidewalk",new Vector2(side*4.42f,-26.5f),
                new Vector2(side*4.42f,20.5f),2f,.098f,new Color(.61f,.56f,.49f));
            for (int i = 0; i < 4; i++)
            {
                float z = -20f + i * 10.1f;
                int first = transform.childCount;
                string shop = shops[sideIndex*4+i];
                Shop(shop,side,z,colors[(i+sideIndex)%colors.Length],i);
                GroupBuilding(first,shop+" building",new Vector3(side*8.46f,2.8f,z),new Vector3(5.8f,5.6f,8.75f));
                Curbside(side,z,i);
            }
        }
        var roofMaterial = MakeMaterial(new Color(.31f,.30f,.33f));
        // Residential blocks between the north cross streets. Leave the approaches open.
        if(nativeFootprint.width>400)
        {
            Vector2[] lots={
                new(-78,29),new(-78,39),new(-78,47),new(-62,45),
                new(-61,65),new(-61,75),new(-47,65),new(-47,74),
                new(-36,46),new(-35,30),new(-31,68),new(-30,76),
                new(-10,65),new(-10,76),new(9,65),new(9,75)
            };
            for(int i=0;i<lots.Length;i++)
            {
                var lot=lots[i];
                float grade=FloorHeight(lot.x,lot.y);
                var center=origin+new Vector3(lot.x,grade+2.5f,lot.y);
                if(Physics.CheckBox(center,new Vector3(3.2f,1.9f,3.8f),Quaternion.identity,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                if(i%4==0 && Farmhouse(lot,grade))continue;
                Cottage(lot.x,lot.y,colors[(i+i/3)%colors.Length],roofMaterial);
            }
        }
        for (int i = 0; i < 6; i++)
        {
            float x = 39f + i%3*6f, z=31f+i/3*8f+i%3*1.6f;
            Cottage(x, z, colors[i % colors.Length], roofMaterial);
        }
        for (int i = 0; i < 12; i++)
        {
            float x = i < 5 ? -73f + i % 2 * 6.5f : -57f + (i % 5) * 7f;
            float z = i < 5 ? -25f + i * 12.5f : (i < 9 ? -35f : 30f) + i % 3 * 3f;
            Cottage(x, z, colors[i % colors.Length], roofMaterial);
        }
    }

    private void Cottage(float x, float z, Color wall, Material roofMaterial)
    {
        int first = transform.childCount;
        float grade = FloorHeight(x, z);
        var cottage = new GameObject("Cape cottage").transform;
        cottage.SetParent(transform,false);
        cottage.position = origin+new Vector3(x,grade,z);
        float bottom = grade;
        for (int i = -1; i <= 1; i++)
        for (int j = -1; j <= 1; j++)
            bottom = Mathf.Min(bottom, FloorHeight(x + i * 2.25f, z + j * 2.6f));
        if (grade - bottom > .5f)
        {
            float depth = grade - bottom + .2f;
            var footing = Box("Stone foundation", new Vector3(x,grade-depth*.5f,z),
                new Vector3(4.42f,depth,5.12f),new Color(.27f,.26f,.24f),true);
            footing.transform.SetParent(cottage,true);
        }
        var walls = Box("Cottage walls",new Vector3(x,grade+1.08f,z),new Vector3(4.5f,3.44f,5.2f),wall,true);
        var roofPart = MeshObject("Cape cottage roof",roof,new Vector3(x,grade+2.8f,z),
            new Vector3(4.9f,1.3f,5.5f),roofMaterial);
        var details=new List<Renderer>();
        void Detail(GameObject part)
        {
            part.transform.SetParent(cottage,true);
            details.Add(part.GetComponent<Renderer>());
        }
        foreach(int side in new[]{-1,1})
        {
            for(int pane=-1;pane<=1;pane+=2)
            {
                var at=new Vector3(x+side*2.26f,grade+1.6f,z+pane*1.52f);
                Detail(Box("Painted casing",at,new Vector3(.12f,1.42f,1.12f),Cream));
                Detail(Glaze("Cottage sash",at+Vector3.right*(side*.075f),new Vector3(.07f,1.19f,.92f)).gameObject);
                Detail(Box("Sash rail",at+Vector3.right*(side*.12f),new Vector3(.045f,.075f,.96f),Cream));
            }
            Detail(Glaze("Gable window",new Vector3(x,grade+1.71f,z+side*2.62f),
                new Vector3(1.42f,1.12f,.09f)).gameObject);
        }
        Detail(Box("Front door",new Vector3(x-2.29f,grade+1.09f,z),new Vector3(.11f,2.18f,1.03f),Ink));
        Detail(Box("Porch canopy",new Vector3(x-2.57f,grade+2.35f,z),new Vector3(.83f,.15f,1.66f),Cream));
        Detail(Box("Chimney",new Vector3(x+1.22f,grade+3.54f,z+1.29f),new Vector3(.56f,1.69f,.54f),
            new Color(.52f,.22f,.13f)));
        walls.transform.SetParent(cottage,true);
        roofPart.transform.SetParent(cottage,true);

        var skin = new Renderer[]{walls.GetComponent<Renderer>(),roofPart.GetComponent<Renderer>()};
        var lod = cottage.gameObject.AddComponent<LODGroup>();
        details.AddRange(skin);
        lod.SetLODs(new[] {
            new LOD(.042f,details.ToArray()),
            new LOD(.012f,skin)
        });
        lod.RecalculateBounds();
        GroupBuilding(first,"Cottage building",new Vector3(x,grade+1.6f,z),new Vector3(4.5f,3.2f,5.2f));
    }

    private void Shop(string sign,int side,float z,Color paint,int index)
    {
        float wall = side * 5.57f;
        bool gable = index==1 || (index==3 && side>0);
        bool cinema = index==3 && side<0;
        bool brick = index==2 || (index==0 && side>0);
        float height = brick ? 8.7f : cinema ? 7.3f : gable ? 5.7f : 6.45f;
        paint = gable ? (side<0 ? new Color(.26f,.51f,.61f) : new Color(.51f,.61f,.41f))
            : brick ? (side<0 ? new Color(.48f,.24f,.21f) : new Color(.65f,.31f,.23f))
            : cinema ? new Color(.34f,.45f,.34f) : new Color(.83f,.56f,.31f);
        Color trim = new Color(.96f,.83f,.61f);
        Color red = new Color(.68f,.18f,.13f);
        if (cinema) sign="ROCKWELL  -  CINEMA";
        var shell=Box(sign,new Vector3(side*8.46f,height*.5f,z),new Vector3(5.78f,height,8.75f),paint,true);
        // Include projecting shop trim in the existing destructible wall collider.
        var barrier=shell.GetComponent<BoxCollider>();
        float frontage=side<0 && index==1?.20f:.40f;
        barrier.size+=Vector3.right*(frontage/5.78f);
        barrier.center-=Vector3.right*(side*frontage/11.56f);
        Box("Cornice",new Vector3(side*8.46f,height-.16f,z),new Vector3(5.99f,.29f,8.98f),Cream);
        if (gable)
        {
            var peak = MeshObject("Clapboard gable",roof,new Vector3(side*8.46f,height,z),
                new Vector3(8.76f,2.95f,5.84f),MakeMaterial(paint));
            peak.transform.rotation=Quaternion.Euler(0,90,0);
            for (int s=-1;s<=1;s+=2)
            {
                var slope=Box("Slate rake",new Vector3(side*8.46f,height+1.48f,z+s*2.23f),
                    new Vector3(6.32f,.22f,5.63f),Ink);
                slope.transform.rotation=Quaternion.Euler(s*34,0,0);
                Facade("Attic surround",wall,side,z+s*.52f,height+.91f,.79f,1.24f,trim,.08f);
                Glaze("Attic light",new Vector3(wall-side*.15f,height+.91f,z+s*.52f),new Vector3(.06f,1,.57f));
            }
            for(int j=1;j<=9;j++)
                Facade("Siding",wall,side,z,height+j*.27f,8.7f-j*.79f,.035f,paint*.77f,.04f);
        }
        else
        {
            Box("Overhanging cap",new Vector3(side*8.46f,height+.13f,z),new Vector3(6.28f,.22f,9.12f),Ink);
            Facade("Frieze",wall,side,z,height-.52f,8.7f,.17f,trim,.14f);
            for(int j=-5;j<=5;j++)
                Box("Cornice bracket",new Vector3(wall-side*.14f,height-.26f,z+j*.79f),new Vector3(.32f,.4f,.16f),Ink);
        }
        Box("Brick stack",new Vector3(side*9.85f,height+.65f,z+2.6f),new Vector3(.68f,2.3f,.77f),red);
        Box("Chimney cap",new Vector3(side*9.85f,height+1.81f,z+2.6f),new Vector3(.82f,.19f,.92f),Ink);
        Facade("Shop fascia",wall,side,z,2.85f,7.9f,.62f,Ink,.07f);
        for (int pane=-1;pane<=1;pane++)
        {
            float center=z+pane*2.35f;
            Facade("Window frame",wall,side,center,1.29f,2.05f,1.86f,Cream,.058f);
            Glaze("Storefront glass",new Vector3(wall-side*.12f,1.29f,center),new Vector3(.1f,1.64f,1.85f));
            Facade("Window sash",wall,side,center,1.38f,.06f,1.53f,Cream,.175f);
            int floors=brick ? 2 : 1;
            for(int level=0;level<floors;level++)
            {
                float y=height-(gable?1.39f:1.84f)-level*2.32f;
                Facade("Upper sash frame",wall,side,center,y,1.36f,1.83f,trim,.06f);
                Glaze("Upper glazing",new Vector3(wall-side*.12f,y,center),new Vector3(.1f,1.58f,1.13f));
                Facade("Meeting rail",wall,side,center,y,1.21f,.075f,trim,.19f);
                Facade("Stone sill",wall,side,center,y-.91f,1.56f,.13f,trim,.19f);
            }
        }
        ShopDetails(side,index,z);
        if (sign == "ANNIE'S DINER")
        {
            var front = Resources.Load<GameObject>("AnniesFront");
            if (front)
            {
                var shop = Instantiate(front, origin + new Vector3(wall,.10f,z), Quaternion.Euler(0,-90,0), transform);
                gameObject.AddComponent<AnnieDiner>().Bind(shop.transform.Find("Entrance"));
                return;
            }
        }
        if(cinema)
        {
            Box("Marquee",new Vector3(wall-side*.92f,2.87f,z),new Vector3(1.9f,.84f,7.92f),Ink);
            foreach(float y in new[]{2.42f,3.32f})
                Box("Marquee piping",new Vector3(wall-side*.95f,y,z),new Vector3(2,.13f,8.12f),red);
            for(int j=-7;j<=7;j++)
                Glaze("Marquee bulb",new Vector3(wall-side*1.98f,2.43f,z+j*.51f),Vector3.one*.095f);
            Box("Blade sign",new Vector3(wall-side*.75f,5.27f,z-3.48f),new Vector3(1.42f,4.27f,.32f),red);
            for(int j=0;j<6;j++)
                Facade("Blade light",wall,side,z-3.48f,3.74f+j*.61f,.21f,.25f,trim,1.5f);
        }
        else for (int stripe=0;stripe<13;stripe++)
        {
            float at=z+(stripe-6)*.59f;
            Color canvas=stripe%2==0?trim:(gable?new Color(.16f,.38f,.46f):red);
            var shade=Box("Striped shop awning",new Vector3(wall-side*.54f,2.35f,at),
                new Vector3(1.16f,.09f,.59f),canvas);
            shade.transform.rotation=Quaternion.Euler(0,0,side*21);
            Facade("Valance",wall,side,at,2.04f,.59f,.24f,canvas,1.07f);
        }
        if (index % 2 == 0)
            windowLights.Add(PointLight("Storefront spill",new Vector3(wall-side*.53f,1.55f,z),
                new Color(1f,.70f,.42f),4.3f,.025f));
        if (!lettering) return;
        var label = new GameObject("Shop sign").AddComponent<TextMeshPro>();
        label.transform.SetParent(transform,false);
        label.transform.SetPositionAndRotation(origin+new Vector3(wall-side*(cinema?1.91f:.17f),2.86f,z),
            Quaternion.LookRotation(Vector3.right*side));
        bool drugstore=side<0 && index==0;
        if(drugstore)label.transform.position+=Vector3.right*.105f;
        label.text=drugstore?"EDDIE'S   PHARMACY":sign;
        ComicType.Apply(label);
        label.alignment=TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta=new Vector2(7.5f,.62f);
        label.enableAutoSizing=true;
        label.fontSizeMin=2.2f;
        label.fontSizeMax=4.4f;
        label.color=drugstore?new Color(.65f,.14f,.07f):Cream;
        label.GetComponent<MeshRenderer>().enabled=false;
        signs.Add(label);
    }

    private Renderer Glaze(string name,Vector3 offset,Vector3 scale)
    {
        var renderer = Box(name,offset,scale,Glass).GetComponent<MeshRenderer>();
        if (windowGlass)
        {
            renderer.sharedMaterial=windowGlass;
            renderer.SetPropertyBlock(null);
        }
        return renderer;
    }

    private void BuildLighthouse()
    {
        int first = transform.childCount;
        const float z=61f;
        const float x=102f;
        var site=new Vector3(x,FloorHeight(x,z),z);
        LighthouseLandmark = new GameObject("Lighthouse landmark").transform;
        LighthouseLandmark.SetParent(transform,false);
        LighthouseLandmark.position=origin+site+Vector3.up*8.15f;
        var red = new Color(.66f,.30f,.24f);
        BlockCylinder("Lighthouse plinth",site+Vector3.up*.29f,new Vector3(3.9f,.42f,3.9f),Ink,true);
        for (int band=0; band<5; band++)
        {
            float radius = 3.05f - band*.16f;
            BlockCylinder("Lighthouse tower",site+Vector3.up*(1.15f+band*1.35f),
                new Vector3(radius,.70f,radius),band%2==0?Cream:red,true);
        }
        BlockCylinder("Lighthouse gallery",site+Vector3.up*7.42f,new Vector3(3.24f,.16f,3.24f),Ink);
        BlockCylinder("Lantern housing",site+Vector3.up*8.15f,new Vector3(.84f,.62f,.84f),Cream);
        BlockCylinder("Lantern cap",site+Vector3.up*8.93f,new Vector3(2.22f,.17f,2.22f),red);
        var globe = Primitive("Round lighthouse lantern",PrimitiveType.Sphere,site+Vector3.up*8.17f,
            Vector3.one*1.82f,new Color(1f,.84f,.50f),false);
        if (windowGlass)
        {
            var renderer = globe.GetComponent<MeshRenderer>();
            var lensMaterial = new Material(windowGlass) { name = "Lighthouse flame" };
            lensMaterial.SetColor("_BaseColor", new Color(5f, 3.7f, 1.65f));
            materials.Add(lensMaterial);
            renderer.sharedMaterial = lensMaterial;
            renderer.SetPropertyBlock(null);
        }
        var lens = site + Vector3.up * 8.17f;
        lighthouseLight = PointLight("Lighthouse point light",lens,new Color(1f,.80f,.48f),15f,.30f);
        beacon = PointLight("Rotating lighthouse beacon",lens,new Color(1f,.88f,.62f),90f,65f);
        beacon.type = LightType.Spot;
        beacon.spotAngle = 22f;
        beacon.innerSpotAngle = 11f;
        var rayMaterial = new Material(Resources.Load<Shader>("RockwellBeacon"));
        materials.Add(rayMaterial);
        beaconRay = beacon.gameObject.AddComponent<LineRenderer>();
        beaconRay.sharedMaterial = rayMaterial;
        beaconRay.useWorldSpace = true;
        beaconRay.positionCount = 2;
        beaconRay.startWidth = .95f;
        beaconRay.endWidth = 12f;
        beaconRay.shadowCastingMode = ShadowCastingMode.Off;
        GroupBuilding(first,"Coastal lighthouse",site+Vector3.up*5f,new Vector3(3f,8f,3f));
    }

    private void BlockCylinder(string name, Vector3 offset, Vector3 scale, Color color, bool solid=false)
    {
        var renderer = Primitive(name,PrimitiveType.Cylinder,offset,scale,color,solid).GetComponent<Renderer>();
        RockwellRoadside.ApplyPrint(renderer,lighthousePrint);
    }

    private Light PointLight(string name, Vector3 offset, Color color, float range, float intensity)
    {
        var light=new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(transform,false);
        light.transform.position=origin+offset;
        light.type=LightType.Point;
        light.color=color;
        light.range=range;
        light.intensity=intensity;
        light.shadows=LightShadows.None;
        return light;
    }

    private void Facade(string name,float wall,int side,float z,float y,float width,float height,Color tint,float depth) =>
        Box(name,new Vector3(wall-side*depth,y,z),new Vector3(.1f,height,width),tint);

    private Material MakeMaterial(Color color)
    {
        var material=new Material(architecture);
        material.SetColor("_BaseColor",color);
        materials.Add(material);
        return material;
    }

    private Mesh NewMesh(string name,Vector3[] points,List<int>[] surfaces)
    {
        var mesh=new Mesh {name=name,vertices=points,subMeshCount=surfaces.Length};
        for (int i=0;i<surfaces.Length;i++) mesh.SetTriangles(surfaces[i],i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        return mesh;
    }

    private GameObject MeshObject(string name,Mesh mesh,Vector3 offset,Vector3 scale,params Material[] surface)
    {
        var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        item.transform.SetParent(transform,false);
        item.transform.position=origin+offset;
        item.transform.localScale=scale;
        item.GetComponent<MeshFilter>().sharedMesh=mesh;
        item.GetComponent<MeshRenderer>().sharedMaterials=surface;
        return item;
    }

    private GameObject Box(string name,Vector3 offset,Vector3 scale,Color color,bool solid=false)
        => Primitive(name,PrimitiveType.Cube,offset,scale,color,solid);

    private GameObject Primitive(string name,PrimitiveType shape,Vector3 offset,Vector3 scale,Color color,bool solid)
    {
        var item=GameObject.CreatePrimitive(shape);
        item.name=name;
        item.transform.SetParent(transform,false);
        item.transform.position=origin+offset;
        item.transform.localScale=scale;
        if (solid) item.layer=groundLayer;
        item.GetComponent<Collider>().enabled=solid;
        var renderer=item.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=architecture;
        var block=new MaterialPropertyBlock();
        block.SetColor("_BaseColor",color);
        renderer.SetPropertyBlock(block);
        if (!solid) renderer.shadowCastingMode=ShadowCastingMode.Off;
        return item;
    }

    private void OnDestroy()
    {
        RestoreBay();
        if (activeCoast == this) activeCoast = null;
        if(enamel)Destroy(enamel);
        foreach (var mesh in meshes) Destroy(mesh);
        foreach (var material in materials) Destroy(material);
    }
}
