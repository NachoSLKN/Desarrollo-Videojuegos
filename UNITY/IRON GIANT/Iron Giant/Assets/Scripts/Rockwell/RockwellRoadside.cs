using System.Collections.Generic;
using AuroraVehicles;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-50)]
public sealed class RockwellRoadside : MonoBehaviour
{
    [SerializeField] private Terrain terrain;
    [SerializeField] private bool unifiedTerrain;
    [SerializeField] private Vector3 townOffset;
    [SerializeField] private Transform charcoalPine;
    [SerializeField] private FracturableTarget buildingProfile;
    [SerializeField] private GameObject[] vehiclePrefabs;
    [SerializeField] private FracturableTarget[] vehicleProfiles;
    private readonly Queue<Car> reserves = new();
    [SerializeField] private VehicleCatalog vehicleCatalog;
    [SerializeField] private Shader sceneryToon;
    [SerializeField] private Texture2D trafficPrint, lighthousePrint;
    [SerializeField] private Transform centralStation;
    [SerializeField] private Renderer stationPanels;
    private Light[] stationLights;
    private MaterialPropertyBlock stationTint;
    [SerializeField] private Texture2D lighthouseWaypoint, railBreakWaypoint, scrapyardWaypoint;
    [SerializeField] private JunkyardEntrance scrapyardEntrance;
    [SerializeField, Range(1, 4)] private int vehicleCount = 4;
    [SerializeField, Min(50f)] private float roadLength = 116f;
    [SerializeField, Min(0f)] private float hornDistance = 35f;
    [SerializeField, Min(0f)] private float crashSpeed = 8f;
    private RockwellPlayerRig rig;
    private CharacterController boy, giant;

    private const float RoadWidth = 6.6f;
    private const float RoadSpacing = 18f;
    private const int LaneCount = 6;
    private readonly bool[] occupied = new bool[LaneCount];
    private Car[] fleet;
    private LineRenderer arc;
    private Vector3 origin, terminalA, terminalB;
    private Material surface, arcMaterial;
    private RockwellCoastalScenery coast;
    private RockwellDayNight dayNight;
    private readonly Dictionary<Material, Material> styledMaterials = new();
    private float nextArc, arcUntil, nextHorn;

    private sealed class Car
    {
        public Transform Body;
        public ThrowableVehicle Interaction;
        public Rigidbody PhysicsBody;
        public BoxCollider Hull;
        public float CruiseSpeed, RecycleAt;
        public VehicleVisuals Visuals;
        public FracturableTarget Damage;
        public Light LeftHeadlight, RightHeadlight;
        public int Lane = -1;
        public float Travel, Speed, WheelRadius, WheelAngle;
    }

    private void Start()
    {
        if (!terrain) return;
        Vector3 edge = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        edge.x += size.x - .3f;
        edge.z += size.z * .57f;
        edge.y += terrain.SampleHeight(edge);
        origin = edge + Vector3.right * 23f;
        if (unifiedTerrain) origin = terrain.transform.position + townOffset;
        dayNight = FindFirstObjectByType<RockwellDayNight>();

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (!lit || !unlit) return;
        surface = new Material(sceneryToon ? sceneryToon : lit) { name = "Rockwell scenery" };
        Style(surface);
        arcMaterial = new Material(unlit) { name = "Substation electricity" };
        arcMaterial.SetColor("_BaseColor", new Color(.26f, .83f, 1f));

        StyleExistingRoadside(lit);
        coast = new GameObject("Rockwell coastal blockout").AddComponent<RockwellCoastalScenery>();
        coast.transform.SetParent(transform, false);
        coast.Build(origin, surface, terrain, lighthousePrint, unifiedTerrain, charcoalPine, buildingProfile);
        coast.gameObject.AddComponent<GroundTracks>().Bind(origin,roadLength,GetComponent<RockwellPlayerRig>());
        SeaPrologue.Attach(coast);
        if (dayNight) dayNight.BindLandmarks(centralStation,coast.LighthouseLandmark);
        var rail = new GameObject("Rockwell scenic railway").AddComponent<RockwellRailLoop>();
        rail.transform.SetParent(transform,false);
        rail.Build(origin,coast,surface);
        if (lighthouseWaypoint || railBreakWaypoint || scrapyardWaypoint)
        {
            var presentation=GetComponent<ChapterPresentation>();
            var guide=new GameObject("Rockwell wayfinding").AddComponent<RockwellLandmarkGuide>();
            guide.transform.SetParent(transform,false);
            guide.Build(presentation ? presentation.Overlay : null,GetComponent<RockwellPlayerRig>(),
                coast.LighthouseLandmark,lighthouseWaypoint,rail.TrackBreakLandmark,railBreakWaypoint,
                scrapyardEntrance ? scrapyardEntrance.transform : null,scrapyardWaypoint);
        }
        if (!GameObject.Find("Rockwell road network")) BuildRoads();
        BuildSubstation();
        ForestChapter.Attach(arc,terminalA,terrain);
        if(ForestChapter.Active || SeaPrologue.Active) return;
        if(StoryArchive.Replay==null)
            gameObject.AddComponent<MountainWildlife>().Build(terrain,origin,scrapyardEntrance,GetComponent<RockwellPlayerRig>());
        BuildFleet();
        var population = Resources.Load<StreetPopulation>("Rockwell Street Population");
        if (population && TryGetComponent<RockwellPlayerRig>(out var player))
            Instantiate(population, transform).Build(origin, coast, player, FindFirstObjectByType<RockwellReassembly>());
        nextArc = Time.time;
        nextHorn = Time.time + 3f;
    }

    internal static void Style(Material material)
    {
        if (!material.HasProperty("_ShadeThreshold")) return;
        material.SetFloat("_ShadeThreshold", .47f);
        material.SetFloat("_ShadeSoftness", .25f);
        material.SetFloat("_MinimumShade", .32f);
        material.SetFloat("_StrokeWidth", .015f);
        material.SetFloat("_ScenePointLighting", 1f);
        material.SetColor("_EdgeColor", new Color(.022f, .018f, .028f));
        material.SetColor("_GlossTint", new Color(.09f, .084f, .079f));
    }

    private void StyleExistingRoadside(Shader lit)
    {
        if (!sceneryToon) return;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.GetComponentInParent<IronGiantMovement>() ||
                renderer.GetComponentInParent<HogarthMovement>()) continue;
            StyleRenderer(renderer, lit);
        }
    }

    private void StyleRenderer(MeshRenderer renderer, Shader lit)
    {
        if (!sceneryToon) return;
        var slots = renderer.sharedMaterials;
        bool changed = false;
        bool vehicle = trafficPrint && renderer.GetComponentInParent<VehicleVisuals>();
        for (int i = 0; i < slots.Length; i++)
        {
            var source = slots[i];
            if (!source || source.shader != lit || source.renderQueue >= 2500 || source.IsKeywordEnabled("_EMISSION"))
                continue;
            if (!styledMaterials.TryGetValue(source, out var styled))
            {
                styled = new Material(source) { name = source.name, shader = sceneryToon };
                Style(styled);
                styledMaterials.Add(source, styled);
            }
            slots[i] = styled;
            if (vehicle) ApplyPrint(renderer,trafficPrint,i);
            changed = true;
        }
        if (changed) renderer.sharedMaterials = slots;
    }

    internal static void ApplyPrint(Renderer renderer, Texture2D texture, int slot = -1)
    {
        if (!texture) return;
        var properties = new MaterialPropertyBlock();
        if (slot < 0) renderer.GetPropertyBlock(properties);
        else renderer.GetPropertyBlock(properties,slot);
        properties.SetTexture("_PrintMap",texture);
        properties.SetFloat("_PrintStrength",.78f);
        if (slot < 0) renderer.SetPropertyBlock(properties);
        else renderer.SetPropertyBlock(properties,slot);
    }

    private void BuildRoads()
    {
        var asphalt = new Color(.15f, .17f, .20f);
        var paint = new Color(.76f, .63f, .36f);
        for (int road = 0; road < 3; road++)
        {
            float x = RoadX(road);
            coast.Ribbon("County road", new Vector2(x, -roadLength*.5f), new Vector2(x, roadLength*.5f),
                RoadWidth, .065f, asphalt);
            for (float z = -roadLength / 2f + 2f; z < roadLength / 2f - 1f; z += 8f)
                coast.Ribbon("Lane paint", new Vector2(x,z-1.5f), new Vector2(x,z+1.5f), .13f, .079f, paint);
        }
        coast.Ribbon("Town connector", new Vector2(-20.5f,20f), new Vector2(29.5f,20f), 4f,.078f,asphalt);
    }

    public void BeginForestHere()
    {
        if(dayNight)dayNight.BeginPreview(false);
        ForestChapter.Create(arc,terminalA,terrain);
    }

    private void BuildSubstation()
    {
        if (!centralStation || !stationPanels) return;
        stationTint = new MaterialPropertyBlock();
        stationLights = centralStation.GetComponentsInChildren<Light>();
        terminalA = centralStation.position + new Vector3(-2.6f, 2.65f, -1.14f);
        terminalB = terminalA + Vector3.right * 5.2f;
        arc = new GameObject("Electrical discharge").AddComponent<LineRenderer>();
        arc.transform.SetParent(centralStation, false);
        arc.sharedMaterial = arcMaterial;
        arc.startWidth = .10f;
        arc.endWidth = .06f;
        arc.positionCount = 8;
        arc.shadowCastingMode = ShadowCastingMode.Off;
        arc.enabled = false;
        centralStation.gameObject.AddComponent<StationCurrent>().Bind(arcMaterial);
    }

    private void BuildFleet()
    {
        if (vehiclePrefabs == null || vehiclePrefabs.Length == 0) return;
        rig = GetComponent<RockwellPlayerRig>();
        if (rig && rig.Hogarth) boy = rig.Hogarth.GetComponent<CharacterController>();
        int activeCount = Mathf.Clamp(vehicleCount, 1, LaneCount - 2);
        var active = new List<Car>();
        for (int i = 0; i < vehiclePrefabs.Length; i++)
        {
            var prefab = vehiclePrefabs[i];
            if (!prefab) continue;
            var vehicle = Instantiate(prefab, transform);
            vehicle.name = "Traffic " + prefab.name;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var renderer in vehicle.GetComponentsInChildren<MeshRenderer>(true))
                StyleRenderer(renderer, lit);
            foreach (var collider in vehicle.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in vehicle.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
            VehicleDefinition definition = vehicleCatalog && vehicleCatalog.vehicles != null
                ? System.Array.Find(vehicleCatalog.vehicles, candidate => candidate && candidate.prefab == prefab)
                : null;
            var visuals = vehicle.GetComponent<VehicleVisuals>();
            if (!vehicle.TryGetComponent<Rigidbody>(out var rigid)) rigid = vehicle.AddComponent<Rigidbody>();
            rigid.isKinematic = true;
            rigid.detectCollisions = true;
            rigid.useGravity = true;
            rigid.mass = 1300f;
            rigid.interpolation = RigidbodyInterpolation.Interpolate;
            var hull = vehicle.AddComponent<BoxCollider>();
            hull.size = definition ? definition.dimensions : new Vector3(2.2f, 1.6f, 4.8f);
            hull.center = Vector3.up * (hull.size.y * .5f);
            FracturableTarget damage = null;
            if (vehicleProfiles != null && i < vehicleProfiles.Length && vehicleProfiles[i])
            {
                damage = vehicle.AddComponent<FracturableTarget>();
                damage.CopyProfileFrom(vehicleProfiles[i]);
                vehicle.AddComponent<FractureBurn>().vehicle=true;
            }
            var interaction=vehicle.AddComponent<ThrowableVehicle>();
            interaction.Bind(rigid,hull);
            var car = new Car
            {
                Body = vehicle.transform,
                Interaction=interaction,
                Damage = damage,
                PhysicsBody = rigid,
                Hull = hull,
                Visuals = visuals,
                LeftHeadlight = Headlight(visuals, "Headlight_L"),
                RightHeadlight = Headlight(visuals, "Headlight_R"),
                WheelRadius = definition ? Mathf.Max(.05f, definition.wheelRadius) : .36f
            };
            if (active.Count < activeCount)
            {
                active.Add(car);
                PickLane(car, Random.Range(4f, roadLength - 6f));
            }
            else
            {
                vehicle.SetActive(false);
                reserves.Enqueue(car);
            }
        }
        fleet = active.ToArray();
    }

    private void Recycle(int index)
    {
        var outgoing = fleet[index];
        int lane = outgoing.Lane;
        outgoing.Body.gameObject.SetActive(false);
        outgoing.Lane = -1;
        reserves.Enqueue(outgoing);
        var next = fleet[index] = reserves.Dequeue();
        next.Lane = lane;
        next.Body.gameObject.SetActive(true);
        PickLane(next, 0f);
    }

    private static Light Headlight(VehicleVisuals visuals, string socketName)
    {
        var socket = visuals ? visuals.GetSocket(socketName) : null;
        if (!socket) return null;
        var light = new GameObject("Headlamp point light").AddComponent<Light>();
        light.transform.SetParent(socket,false);
        light.transform.localPosition = Vector3.forward * .14f;
        light.type = LightType.Point;
        light.color = new Color(1f, .87f, .67f);
        light.range = 5.2f;
        light.intensity = .045f;
        light.shadows = LightShadows.None;
        return light;
    }

    private void PickLane(Car car, float travel)
    {
        int previous = car.Lane;
        int lane = Random.Range(0, LaneCount);
        while (occupied[lane] || (previous >= 0 && lane / 2 == previous / 2))
            lane = (lane + 1) % LaneCount;
        if (previous >= 0) occupied[previous] = false;
        occupied[lane] = true;
        car.Lane = lane;
        car.Travel = travel;
        car.Speed = car.CruiseSpeed = Random.Range(5.5f, 10.5f);
        Pose(car, true);
    }

    private static float RoadX(int road) => (road - 1) * RoadSpacing;

    private void Pose(Car car, bool teleport = false)
    {
        int direction = car.Lane % 2 == 0 ? 1 : -1;
        float x = RoadX(car.Lane / 2) + direction * 1.55f;
        float z = direction * (car.Travel - roadLength * .5f);
        float height = coast.FloorHeight(x,z);
        float ahead = coast.FloorHeight(x,z+direction);
        Vector3 position = origin + new Vector3(x, height + .075f, z);
        Quaternion rotation = Quaternion.LookRotation(new Vector3(0,ahead-height,direction));
        if (teleport)
        {
            car.PhysicsBody.position = position;
            car.PhysicsBody.rotation = rotation;
        }
        else car.PhysicsBody.Move(position, rotation);
    }

    // Lanes run along world Z. Measure from the bumper to the upright controller capsule.
    private static float Gap(Car car, CharacterController actor)
    {
        if (!actor || !actor.enabled || !actor.gameObject.activeInHierarchy) return float.PositiveInfinity;
        Bounds hull = car.Hull.bounds;
        Bounds target = actor.bounds;
        if (target.min.y > hull.max.y || target.max.y < hull.min.y) return float.PositiveInfinity;
        Vector3 offset = target.center - hull.center;
        float ahead = car.Lane % 2 == 0 ? offset.z : -offset.z;
        float side = Mathf.Max(0f, Mathf.Abs(offset.x) - hull.extents.x);
        float radius = target.extents.x;
        if (ahead < 0f || side > radius) return float.PositiveInfinity;
        return ahead - hull.extents.z - Mathf.Sqrt(radius * radius - side * side);
    }

    private void FixedUpdate()
    {
        if (fleet == null) return;
        if (!giant && rig && rig.Giant) giant = rig.Giant.GetComponent<CharacterController>();
        float dt = Time.fixedDeltaTime;
        for (int i = 0; i < fleet.Length; i++)
        {
            var car = fleet[i];
            if(car.Interaction.Held)continue;
            var body = car.PhysicsBody;
            bool broken = car.Damage && car.Damage.IsBroken;
            if (broken && car.Body.TryGetComponent<FractureBurn>(out var burn) && burn.Busy) continue;
            if (!body.isKinematic || broken)
            {
                if (!broken && Time.time < Mathf.Max(car.RecycleAt,car.Interaction.RecycleAt)) continue;
                if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
                if (broken) car.Damage.RestoreIfBroken();
                Recycle(i);
                continue;
            }

            float childGap = Gap(car, boy);
            float giantGap = Gap(car, giant);
            float speed = Mathf.MoveTowards(car.Speed, car.CruiseSpeed, 4f * dt);
            const float buffer = .85f;
            const float braking = 12f;
            float stoppingRange = buffer + speed * dt + speed * speed / (2f * braking);
            bool protectChild = childGap <= stoppingRange;
            if (protectChild || car.Speed < crashSpeed || speed <= 0f)
            {
                float free = Mathf.Max(0f, Mathf.Min(childGap, giantGap) - buffer);
                speed = Mathf.Min(speed, Mathf.Sqrt(2f * braking * free), free / dt);
            }
            else if (giantGap <= speed * dt)
            {
                // Hand off to physics for impact, then reuse the car on a different road.
                body.isKinematic = false;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.linearVelocity = body.rotation * Vector3.forward * speed;
                body.angularVelocity = body.rotation * new Vector3(1.5f, .8f, 0f);
                car.RecycleAt = Time.time + 4f;
                RockwellComicEffects.Scrap(car.Hull.bounds.center + body.rotation * Vector3.forward * car.Hull.bounds.extents.z);
                continue;
            }
            car.Speed = speed;
            float distance = Mathf.Min(speed * dt, roadLength - car.Travel);
            if (distance <= 0f) continue;
            car.Travel += distance;
            if (car.Visuals && car.Visuals.wheels != null)
            {
                car.WheelAngle = Mathf.Repeat(car.WheelAngle + distance / car.WheelRadius * Mathf.Rad2Deg, 360f);
                for (int wheel = 0; wheel < car.Visuals.wheels.Length; wheel++)
                    car.Visuals.SetWheel(wheel, 0f, car.WheelAngle);
            }
            if (car.Travel >= roadLength) Recycle(i);
            else Pose(car);
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        var camera = Camera.main;
        Vector3 observer = camera ? camera.transform.position : Vector3.one * 10000f;
        if (fleet != null)
        {
            float brightness = Mathf.Lerp(.045f, .92f, dayNight ? dayNight.NightBlend : 0f);
            foreach (var car in fleet)
            {
                if (car == null) continue;
                bool showLights=(car.Body.position-observer).sqrMagnitude<55f*55f;
                if (car.LeftHeadlight)
                {
                    car.LeftHeadlight.enabled=showLights;
                    car.LeftHeadlight.intensity=brightness;
                }
                if (car.RightHeadlight)
                {
                    car.RightHeadlight.enabled=showLights;
                    car.RightHeadlight.intensity=brightness;
                }
                if (Time.time >= nextHorn && (car.Body.position - observer).sqrMagnitude <= hornDistance * hornDistance)
                {
                    nextHorn = Time.time + Random.Range(4.5f, 9.5f);
                    RockwellComicEffects.Horn(car.Body.position + Vector3.up * 2.25f);
                }
            }
        }

        if (ForestChapter.Active || !arc || !centralStation || !centralStation.gameObject.activeInHierarchy || stationTint == null) return;
        float night = dayNight ? dayNight.NightBlend : 0f;
        stationTint.SetColor("_BaseColor", Color.Lerp(new Color(.37f,.50f,.61f), new Color(1.7f,2.7f,4f), night));
        stationPanels.SetPropertyBlock(stationTint);
        foreach (var lamp in stationLights) lamp.intensity = Mathf.Lerp(.25f, 13f, night);

        Vector3 midpoint = (terminalA + terminalB) * .5f;
        if (Time.time >= nextArc && (midpoint - observer).sqrMagnitude < 120f * 120f)
        {
            nextArc = Time.time + 1.65f;
            arcUntil = Time.time + 1.48f;
            RockwellComicEffects.EyeBeam(midpoint + new Vector3(0,2.1f,-2.8f));
        }
        arc.enabled = Time.time < arcUntil;
        if (!arc.enabled) return;
        arc.SetPosition(0, terminalA);
        for (int i = 1; i < arc.positionCount - 1; i++)
            arc.SetPosition(i, Vector3.Lerp(terminalA, terminalB, i / (arc.positionCount - 1f)) +
                new Vector3(0f, Random.Range(-.45f, .65f), Random.Range(-.25f, .25f)));
        arc.SetPosition(arc.positionCount - 1, terminalB);
    }

    private void OnDestroy()
    {
        if (surface) Destroy(surface);
        if (arcMaterial) Destroy(arcMaterial);
        foreach (var material in styledMaterials.Values) Destroy(material);
    }
}

