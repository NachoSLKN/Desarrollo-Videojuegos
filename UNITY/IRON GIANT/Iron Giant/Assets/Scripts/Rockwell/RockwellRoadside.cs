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
    [SerializeField] private Texture2D trafficPrint, lighthousePrint, chimneySmoke;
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

    public void SetBuildingProfile(FracturableTarget profile) => buildingProfile = profile;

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
        rail.Build(origin,coast,surface,chimneySmoke,trafficPrint);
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
        coast.IndustrialLandmarks(scrapyardEntrance?scrapyardEntrance.transform:null,centralStation);
        RockwellLayout.Apply(transform);
        ForestChapter.Attach(arc,terminalA,terrain);
        if(ForestChapter.Active || SeaPrologue.Active) return;
        if(StoryArchive.Replay==null)
            gameObject.AddComponent<MountainWildlife>().Build(terrain,origin,scrapyardEntrance,GetComponent<RockwellPlayerRig>());
        BuildFleet();
        var population = Resources.Load<StreetPopulation>("Rockwell Street Population");
        if (population && TryGetComponent<RockwellPlayerRig>(out var player))
            Instantiate(population, transform).Build(origin, coast, player, FindFirstObjectByType<RockwellReassembly>());
        RockwellLayout.Residents(transform);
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

    internal Transform DisplayCar(Transform parent,bool bitten)
    {
        if(vehiclePrefabs==null)return null;
        var model=System.Array.Find(vehiclePrefabs,p=>p && p.name=="Heritage_Wagon");
        if(!model)model=System.Array.Find(vehiclePrefabs,p=>p);
        if(!model)return null;
        var copy=Instantiate(model,parent,false);
        copy.name=bitten?"Half-eaten car":"Dean's spare car";
        copy.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var c in copy.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var b in copy.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.detectCollisions=false;}
        foreach(var lamp in copy.GetComponentsInChildren<Light>(true))lamp.enabled=false;
        var visual=copy.GetComponent<VehicleVisuals>();
        if(visual)DressTraffic(visual,bitten?1:0);
        BuildingToon.Dress(copy.transform);
        if(bitten)ThrowableVehicle.Crumple(copy.transform,Vector3.zero,new Vector3(2,1.6f,4.8f),.61f,copy.transform.localScale);
        return copy.transform;
    }

    private void DressTraffic(VehicleVisuals car,int index)
    {
        Color[] enamel = {new(.29f,.49f,.45f),new(.74f,.25f,.17f),new(.9f,.69f,.35f),
            new(.38f,.54f,.67f),new(.54f,.26f,.19f),new(.21f,.32f,.4f)};
        car.SetPaint(enamel[index%enamel.Length]);
        var lamp=car.GetSocket("Headlight_L");
        var tail=car.GetSocket("Taillight_L");
        if(!lamp || !tail)return;
        Vector3 front=car.transform.InverseTransformPoint(lamp.position);
        Vector3 rear=car.transform.InverseTransformPoint(tail.position);
        Color chrome=new(.84f,.82f,.7f);
        void Trim(string label, Vector3 position, Vector3 size, Color tint)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=label;
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(car.transform,false);
            part.transform.localPosition=position;
            part.transform.localScale=size;
            var renderer=part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var properties=new MaterialPropertyBlock();
            properties.SetColor("_BaseColor",tint);
            renderer.SetPropertyBlock(properties);
        }
        float width=Mathf.Abs(rear.x)*2.46f;
        Trim("Chrome bumper",new Vector3(0,front.y-.32f,front.z+.085f),new Vector3(width,.145f,.2f),chrome);
        Trim("Rear bumper",new Vector3(0,rear.y-.3f,rear.z-.04f),new Vector3(width,.14f,.15f),chrome);
        for(int j=-1;j<=1;j++)
            Trim("Grille rib",new Vector3(0,front.y-.075f+j*.087f,front.z+.11f),
                new Vector3(Mathf.Abs(front.x)*1.47f,.037f,.085f),chrome);
        for(int side=-1;side<=1;side+=2)
        {
            Trim("Chrome tail spear",new Vector3(side*width*.43f,rear.y+.18f,rear.z+.43f),
                new Vector3(.075f,.15f,.93f),chrome);
            Trim("Cherry tail lens",new Vector3(side*width*.43f,rear.y+.16f,rear.z-.056f),
                new Vector3(.13f,.19f,.085f),new Color(.82f,.052f,.025f));
            Trim("Overrider",new Vector3(side*.43f,front.y-.26f,front.z+.19f),new Vector3(.088f,.32f,.08f),chrome);
            Trim("Ivory beltline",new Vector3(side*width*.49f,front.y+.16f,(front.z+rear.z)*.5f),
                new Vector3(.08f,.078f,(front.z-rear.z)*.84f),new Color(.98f,.85f,.61f));
        }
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
        var current=centralStation.gameObject.AddComponent<StationCurrent>();
        current.Bind(arcMaterial);
        current.Backlights=coast.RearSwitchyard(centralStation,arcMaterial);
    }

    // Two fleet slots share a circuit. Both endpoints are inside the tunnel.
    readonly List<Vector3> passPath = new();
    readonly List<float> passDistances = new();
    float PassLength => passDistances[passDistances.Count-1];

    void BuildPassPath()
    {
        if(!GameObject.Find("Snow Valley tunnel"))return;
        Vector2[] turns={new(-142.55f,170),new(-142.55f,82.45f),
            new(-95.55f,82.45f),new(-95.55f,56.55f),new(-160.45f,56.55f),
            new(-160.45f,82.45f),new(-139.45f,82.45f),new(-139.45f,170)};
        void Add(Vector2 p)
        {
            float y=p.y>=151?10:coast.FloorHeight(p.x,p.y);
            var point=new Vector3(p.x,y+.085f,p.y);
            int i=passPath.Count;
            passDistances.Add(i==0?0:passDistances[i-1]+Vector3.Distance(passPath[i-1],point));
            passPath.Add(point);
        }
        Vector2 last=turns[0];
        Add(last);
        for(int i=1;i<turns.Length;i++)
        {
            var corner=turns[i];
            bool end=i==turns.Length-1;
            var a=Vector2.MoveTowards(corner,last,end?0:4.5f);
            int steps=Mathf.CeilToInt(Vector2.Distance(last,a));
            for(int j=1;j<=steps;j++)Add(Vector2.Lerp(last,a,(float)j/steps));
            if(end)break;
            var b=Vector2.MoveTowards(corner,turns[i+1],4.5f);
            for(int j=1;j<=14;j++){
                float f=j/14f;
                Add(Vector2.Lerp(Vector2.Lerp(a,corner,f),Vector2.Lerp(corner,b,f),f));
            }
            last=b;
        }
    }

    Vector3 PassPoint(float distance)
    {
        int i=passDistances.BinarySearch(distance);
        if(i<0)i=~i;
        i=Mathf.Clamp(i,1,passPath.Count-1);
        return passPath[i-1]+(passPath[i]-passPath[i-1])*Mathf.InverseLerp(passDistances[i-1],passDistances[i],distance);
    }

    void EnterPass(Car car,float travel)
    {
        car.Lane=LaneCount;
        car.Travel=travel;
        car.Speed=car.CruiseSpeed=7f;
        Pose(car,true);
    }

    private void BuildFleet()
    {
        if (vehiclePrefabs == null || vehiclePrefabs.Length == 0) return;
        rig = GetComponent<RockwellPlayerRig>();
        if (rig && rig.Hogarth) boy = rig.Hogarth.GetComponent<CharacterController>();
        int activeCount = Mathf.Clamp(vehicleCount, 1, LaneCount - 2);
        BuildPassPath();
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
            if (visuals) DressTraffic(visuals,i);
            BuildingToon.Dress(vehicle.transform);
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
                if(passPath.Count>0 && active.Count<=2) EnterPass(car,active.Count==1?0:PassLength*.5f);
                else PickLane(car, Random.Range(4f, roadLength - 6f));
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
        outgoing.Interaction.ResetBites();
        outgoing.Lane = -1;
        reserves.Enqueue(outgoing);
        var next = fleet[index] = reserves.Dequeue();
        next.Lane = lane;
        next.Body.gameObject.SetActive(true);
        if(lane==LaneCount) EnterPass(next,0);
        else PickLane(next, 0f);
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
        // One round trip per outer road. Keep the vehicle alive at the open north end.
        if (passPath.Count > 0)
        {
            car.Lane = previous >= 0 ? previous : occupied[0] ? 4 : 0;
            occupied[car.Lane] = true;
            car.Travel = travel;
            car.Speed = car.CruiseSpeed = Random.Range(5.5f, 10.5f);
            Pose(car, true);
            return;
        }
        int lane = Random.Range(0, LaneCount);
        while (occupied[lane] || (passPath.Count>0 && lane/2==1) || (previous >= 0 && lane / 2 == previous / 2))
            lane = (lane + 1) % LaneCount;
        if (previous >= 0) occupied[previous] = false;
        occupied[lane] = true;
        car.Lane = lane;
        car.Travel = travel;
        car.Speed = car.CruiseSpeed = Random.Range(5.5f, 10.5f);
        Pose(car, true);
    }

    const float TurnRadius = 1.55f;
    const float TunnelRun = 19f;
    float Straight => roadLength + TunnelRun - 4f;
    float RoundTrip => 2 * Straight + Mathf.PI * TurnRadius;

    Vector3 TownPoint(Car car, float travel)
    {
        float arc = Mathf.Clamp(travel - Straight, 0, Mathf.PI * TurnRadius);
        float angle = arc / TurnRadius;
        float x = RoadX(car.Lane / 2) + TurnRadius * Mathf.Cos(angle);
        float z = -roadLength * .5f - TunnelRun + Mathf.Min(travel, Straight)
            + TurnRadius * Mathf.Sin(angle) - Mathf.Max(0, travel - Straight - arc);
        return new Vector3(x, (z < -58 ? 0 : coast.FloorHeight(x,z)) + .075f, z);
    }

    private static float RoadX(int road) => (road - 1) * RoadSpacing;

    private void Pose(Car car, bool teleport = false)
    {
        if(car.Lane==LaneCount)
        {
            var pos=origin+PassPoint(car.Travel);
            var rot=Quaternion.LookRotation(PassPoint(car.Travel+1)-PassPoint(car.Travel-1));
            if(teleport){car.PhysicsBody.position=pos;car.PhysicsBody.rotation=rot;}
            else car.PhysicsBody.Move(pos,rot);
            return;
        }
        int direction = car.Lane % 2 == 0 ? 1 : -1;
        float x = RoadX(car.Lane / 2) + direction * 1.55f;
        float z = direction * (car.Travel - roadLength * .5f);
        if (passPath.Count > 0)
        {
            var point = TownPoint(car, car.Travel);
            var heading = Quaternion.LookRotation(TownPoint(car, car.Travel + .1f) - point);
            if (teleport) { car.PhysicsBody.position = origin + point; car.PhysicsBody.rotation = heading; }
            else car.PhysicsBody.Move(origin + point, heading);
            return;
        }
        float height = z< -58 && passPath.Count>0?0:coast.FloorHeight(x,z);
        float ahead = z+direction< -58 && passPath.Count>0?0:coast.FloorHeight(x,z+direction);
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
    private float Gap(Car car, CharacterController actor)
    {
        if (!actor || !actor.enabled || !actor.gameObject.activeInHierarchy) return float.PositiveInfinity;
        Bounds hull = car.Hull.bounds;
        Bounds target = actor.bounds;
        if (target.min.y > hull.max.y || target.max.y < hull.min.y) return float.PositiveInfinity;
        Vector3 offset = target.center - hull.center;
        if(passPath.Count > 0){
            var local=Quaternion.Inverse(car.PhysicsBody.rotation)*offset;
            if(local.z<0 || Mathf.Abs(local.x)>car.Hull.size.x*.5f+target.extents.x)return float.PositiveInfinity;
            return local.z-car.Hull.size.z*.5f-target.extents.x;
        }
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
            if(car.Interaction.Consumed){Recycle(i);continue;}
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
            float limit=car.Lane==LaneCount?PassLength:passPath.Count>0?RoundTrip:roadLength;
            if(car.Lane==LaneCount)
                foreach(var other in fleet)
                    if(other!=car && other.Lane==LaneCount && other.Travel>car.Travel && other.Travel-car.Travel<8f) speed=0;
            if (passPath.Count > 0 && car.Lane != LaneCount &&
                Mathf.Abs(car.Travel - Straight - Mathf.PI * TurnRadius * .5f) < 6f)
                speed = Mathf.Min(speed, 3f);
            float distance = Mathf.Min(speed * dt, limit - car.Travel);
            if (distance <= 0f) continue;
            car.Travel += distance;
            if (car.Visuals && car.Visuals.wheels != null)
            {
                car.WheelAngle = Mathf.Repeat(car.WheelAngle + distance / car.WheelRadius * Mathf.Rad2Deg, 360f);
                for (int wheel = 0; wheel < car.Visuals.wheels.Length; wheel++)
                    car.Visuals.SetWheel(wheel, 0f, car.WheelAngle);
            }
            if (car.Travel >= limit) Recycle(i);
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

