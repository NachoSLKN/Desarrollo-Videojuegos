using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RockwellCoastalScenery : MonoBehaviour
{
    private const float SeaLevel = -1.65f;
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
    RockwellPlayerRig shorelineRig;
    Transform seaVisitor;
    Vector3 splash;
    bool tracking;

    public void FollowSplash(Transform visitor,Vector3 surface)
    {
        seaVisitor=visitor;
        splash=surface;
    }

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

    bool OceanTarget(out Vector3 target)
    {
        target=default;
        if(seaVisitor)
        {
            target=splash;
            target.y=Mathf.Max(splash.y+.35f,seaVisitor.position.y-1.6f);
            return true;
        }
        if(!shorelineRig)shorelineRig=GetComponentInParent<RockwellPlayerRig>();
        if(!shorelineRig||!shorelineRig.Giant||!shorelineRig.Giant.activeInHierarchy||shorelineRig.IsCinematic)return false;
        if(!shorelineRig.Giant.TryGetComponent<CharacterController>(out var body)||!body.enabled)return false;
        var bounds=body.bounds;
        var p=bounds.center-origin;
        float surface=origin.y+SeaLevel;
        if(p.x<Shore(p.z)+1.2f||bounds.min.y>surface+.15f||bounds.max.y<surface)return false;
        target=body.TryGetComponent<SwimMotion>(out var swim)&&swim.Swimming
            ? swim.SurfaceFocus : bounds.center+Vector3.up*(bounds.extents.y*.48f);
        target.y=Mathf.Max(surface+.4f,target.y);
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
        if (unified) mapBounds = nativeFootprint;
        else BuildLand();
        BuildWater();
        activeCoast = this;
        BuildTrees(charcoalPine);
        if(unified && nativeFootprint.width>400)BuildNorthRidge();
        BuildStreet();
        BuildLighthouse();
    }

    private void LateUpdate()
    {
        if (beacon && beacon.isActiveAndEnabled)
        {
            Vector3 lens = beacon.transform.position;
            tracking=OceanTarget(out var focus);
            var delta=focus-lens;
            float length=tracking?Mathf.Max(1,delta.magnitude):43;
            var goal=tracking&&delta.sqrMagnitude>.001f?Quaternion.LookRotation(delta):
                Quaternion.Euler(7f,Time.time*36,0);
            beacon.transform.rotation=Quaternion.RotateTowards(beacon.transform.rotation,goal,Time.deltaTime*(tracking?320:100));
            beacon.range=tracking?Mathf.Max(90,length+20):90;
            beaconRay.endWidth=tracking?Mathf.Clamp(length*.22f,3,11):12;
            beaconRay.SetPosition(0, lens);
            beaconRay.SetPosition(1, lens + beacon.transform.forward * length);
        }
        if (Time.unscaledTime < nextSignCheck) return;
        nextSignCheck = Time.unscaledTime + .12f;
        float darkness = cycle ? cycle.NightBlend : 0f;
        if (windowGlass) windowGlass.SetColor("_BaseColor", Color.Lerp(DayGlass, NightGlass, darkness));
        foreach (var light in windowLights)
            light.intensity = Mathf.Lerp(.025f, .52f, darkness);
        if (lighthouseLight)
            lighthouseLight.intensity = Mathf.Lerp(.30f, 2.4f, darkness);
        if (beacon)
        {
            beacon.intensity = tracking?Mathf.Clamp(beacon.range*beacon.range*.16f,900,4500):Mathf.Lerp(150f,480f,darkness);
            beaconRay.startColor = beaconRay.endColor = new Color(1f, .88f, .57f, tracking?.86f:Mathf.Lerp(.35f,.78f,darkness));
        }
        var camera = Camera.main;
        foreach (var sign in signs)
        {
            Vector3 offset = camera ? camera.transform.position - sign.transform.position : Vector3.zero;
            sign.GetComponent<MeshRenderer>().enabled = camera && offset.sqrMagnitude < 34f * 34f &&
                Vector3.Dot(-sign.transform.forward, offset) > .3f;
        }
    }

    public static float Shore(float z)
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
        var lake = Primitive("North woods lake", PrimitiveType.Cylinder, LakeCenter - Vector3.up * .05f,
            new Vector3(44f, .05f, 58f), new Color(.15f,.39f,.44f), false);
        var ocean=Box("Atlantic water",new Vector3(174,SeaLevel,0),Vector3.one,Color.white);
        foreach(var body in new[]{lake,ocean})
        {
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
    private void BuildNorthRidge()
    {
        var snow=Resources.Load<Material>("RockwellSnow");
        var moss=Resources.Load<Material>("RockwellMoss");
        if(!snow || !moss || !snow.shader.isSupported || !moss.shader.isSupported)return;
        const int n=81;
        const float cx=-141,cz=186;
        var vertices=new Vector3[n*n];
        var surface=new List<int>();
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            float x=cx+i-40,z=cz+j-40;
            int k=j*n+i;
            float radius=new Vector2((i-40)*.87f,j-40).magnitude;
            float bank=27+10*Mathf.PerlinNoise(x*.09f,z*.09f);
            float lift=Mathf.Lerp(.095f,-.5f,Mathf.InverseLerp(bank-4,bank,radius));
            vertices[k]=new Vector3(x,FloorHeight(x,z)+lift,z);
            if(i==0||j==0||radius>bank+1)continue;
            surface.Add(k-n-1);surface.Add(k-1);surface.Add(k);
            surface.Add(k-n-1);surface.Add(k);surface.Add(k-n);
        }
        var ground=NewMesh("Snow drift",vertices,new[]{surface});
        MeshObject("North ridge",ground,Vector3.zero,Vector3.one,snow);
        var random=new System.Random(489);
        var needles=new List<Vector3>();
        var triangles=new List<int>();
        for(int i=0;i<64;i++){
            float angle=i*2.4f, radius=4+23*(float)random.NextDouble();
            float x=cx+Mathf.Cos(angle)*radius,z=cz+Mathf.Sin(angle)*radius;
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
        for(int i=0;i<14;i++){
            bool onRidge=i<9;
            float x=onRidge?cx+20*Mathf.Cos(i*4):LakeCenter.x+26*Mathf.Cos(i);
            float z=onRidge?cz+22*Mathf.Sin(i):LakeCenter.z+33*Mathf.Sin(i);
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

    private void BuildStreet()
    {
        roof = NewMesh("Gable roof module", new[] {
            new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(0,1,-.5f),
            new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(0,1,.5f)
        }, new[] { new List<int>{0,2,1,3,4,5,0,3,5,0,5,2,1,2,5,1,5,4} });
        var colors = new[] {new Color(.72f,.41f,.25f),new Color(.56f,.62f,.60f),
            new Color(.73f,.62f,.40f),new Color(.51f,.42f,.44f)};
        var shops = new[] {"HARBOR PHARMACY", "LARK DINER", "COASTAL HARDWARE", "RECORD SHOP",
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
                StreetLamp(new Vector3(side*3.86f,0f,z-3f),side);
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
                new Vector3(4.5f,depth,5.2f),new Color(.27f,.26f,.24f),true);
            footing.transform.SetParent(cottage,true);
        }
        var walls = Box("Cottage walls",new Vector3(x,grade+1.08f,z),new Vector3(4.5f,3.44f,5.2f),wall,true);
        var roofPart = MeshObject("Cape cottage roof",roof,new Vector3(x,grade+2.8f,z),
            new Vector3(4.9f,1.3f,5.5f),roofMaterial);
        var window = Glaze("Cottage window",new Vector3(x-2.27f,grade+1.62f,z),new Vector3(.1f,.86f,1.15f));
        walls.transform.SetParent(cottage,true);
        roofPart.transform.SetParent(cottage,true);
        window.transform.SetParent(cottage,true);
        var skin = new Renderer[]{walls.GetComponent<Renderer>(),roofPart.GetComponent<Renderer>()};
        var lod = cottage.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] {
            new LOD(.13f,new[]{skin[0],skin[1],window}),
            new LOD(.012f,skin)
        });
        lod.RecalculateBounds();
        GroupBuilding(first,"Cottage building",new Vector3(x,grade+1.6f,z),new Vector3(4.5f,3.2f,5.2f));
    }

    private void Shop(string sign,int side,float z,Color paint,int index)
    {
        float wall = side * 5.57f;
        float height = index % 3 == 0 ? 6.1f : 5.25f;
        Box(sign,new Vector3(side*8.46f,height*.5f,z),new Vector3(5.78f,height,8.75f),paint,true);
        Box("Cornice",new Vector3(side*8.46f,height-.16f,z),new Vector3(5.99f,.29f,8.98f),Cream);
        if (index % 2 == 0)
            MeshObject("Street gable",roof,new Vector3(side*8.46f,height,z),new Vector3(5.92f,1.25f,9f),MakeMaterial(Ink));
        Facade("Shop fascia",wall,side,z,2.85f,7.9f,.62f,Ink,.07f);
        for (int pane=-1;pane<=1;pane++)
        {
            float center=z+pane*2.35f;
            Facade("Window frame",wall,side,center,1.29f,2.05f,1.86f,Cream,.058f);
            Glaze("Storefront glass",new Vector3(wall-side*.12f,1.29f,center),new Vector3(.1f,1.64f,1.85f));
            Facade("Window sash",wall,side,center,1.38f,.06f,1.53f,Cream,.175f);
            Facade("Upper sash frame",wall,side,center,height-1.6f,1.53f,1.35f,Cream,.06f);
            Glaze("Upper glazing",new Vector3(wall-side*.12f,height-1.61f,center),new Vector3(.1f,1.13f,1.32f));
        }
        for (int stripe=0;stripe<9;stripe++)
            Box("Striped shop awning",new Vector3(wall-side*.37f,2.37f,z+(stripe-4)*.85f),
                new Vector3(.84f,.12f,.85f),stripe%2==0?Cream:paint);
        if (index % 2 == 0)
            windowLights.Add(PointLight("Storefront spill",new Vector3(wall-side*.53f,1.55f,z),
                new Color(1f,.70f,.42f),4.3f,.025f));
        if (!lettering) return;
        var label = new GameObject("Shop sign").AddComponent<TextMeshPro>();
        label.transform.SetParent(transform,false);
        label.transform.SetPositionAndRotation(origin+new Vector3(wall-side*.17f,2.86f,z),
            Quaternion.LookRotation(Vector3.right*side));
        label.text=sign;
        ComicType.Apply(label);
        label.alignment=TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta=new Vector2(7.5f,.62f);
        label.enableAutoSizing=true;
        label.fontSizeMin=2.2f;
        label.fontSizeMax=4.4f;
        label.color=Cream;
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
        const float z = 36f;
        float x = Shore(z) + 16f;
        float floor = FloorHeight(x,z);
        var site = new Vector3(x,SeaLevel - 3.2f,z);
        float baseHeight = site.y - floor + 1.8f;
        BlockCylinder("Submerged foundation",new Vector3(x, floor - 1.5f + baseHeight * .5f,z),
            new Vector3(4.4f,baseHeight * .5f,4.4f),Ink,true);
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

    private void StreetLamp(Vector3 foot,int side)
    {
        Box("Street lamp post",foot+Vector3.up*1.63f,new Vector3(.12f,3.26f,.12f),Ink);
        Box("Lamp arm",foot+new Vector3(-side*.21f,3.21f,0),new Vector3(.52f,.12f,.14f),Ink);
        Box("Lamp lens",foot+new Vector3(-side*.46f,3.09f,0),new Vector3(.28f,.18f,.24f),Cream);
    }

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
        if (activeCoast == this) activeCoast = null;
        foreach (var mesh in meshes) Destroy(mesh);
        foreach (var material in materials) Destroy(material);
    }
}
