using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class RockwellRailLoop : MonoBehaviour
{
    private const int Samples = 960;
    // Closed uniform cubic B-spline, in town coordinates.
    static readonly Vector2[] Stations = {
        new(38,-42), new(30,18), new(23,51), new(11,94),
        new(-43,92), new(-104,86), new(-110,132), new(-127,142),
        new(-146,91), new(-174,91), new(-176,32), new(-175,-31),
        new(-120,-60), new(-106,-134), new(-49,-164), new(38,-146), new(77,-104)
    };

    public static Vector2 Plan(float phase)
    {
        float u = Mathf.Repeat(phase,1f)*Stations.Length;
        int n = Mathf.FloorToInt(u);
        float t = u-n, s = 1-t;
        Vector2 P(int offset) => Stations[(n+offset)%Stations.Length];
        return (s*s*s*P(0)+(4-6*t*t+3*t*t*t)*P(1)
            +(4-6*s*s+3*s*s*s)*P(2)+t*t*t*P(3))/6;
    }

    private const int GapStart = 171;
    RailwayRepair bridge;
    private const int GapSegments = 18;
    private const float Speed = 7f;
    private const float CarSpacing = 5.2f;
    private readonly Vector3[] route = new Vector3[Samples+1];
    private readonly float[] distances = new float[Samples+1];
    private readonly Transform[] cars = new Transform[3];
    private readonly List<Mesh> meshes = new();
    private Material surface, trainToon;
    private float travelled;
    public float Travelled => travelled;
    public float RouteLength => distances[Samples];
    public Transform TrackBreakLandmark { get; private set; }

    public void Build(Vector3 origin, RockwellCoastalScenery coast, Material material, Texture2D smokeArt, Texture2D print)
    {
        surface = material;
        transform.position = origin;
        var ground = new float[Samples];
        for (int i=0;i<Samples;i++)
        {
            Vector2 p=Plan((float)i/Samples);
            Vector2 side=Vector2.Perpendicular(Plan((i+1f)/Samples)-p).normalized;
            ground[i]=coast.FloorHeight(p.x,p.y);
            float top=ground[i];
            for(int j=-2;j<=2;j++)
            {
                var edge=p+side*(j*.55f);
                top=Mathf.Max(top,coast.FloorHeight(edge.x,edge.y));
            }
            route[i]=new Vector3(p.x,top+.24f,p.y);
        }
        // West valley junction. Allow for the deck girders and walking headroom.
        // Set the minimum before grade propagation so rails, supports and cars agree.
        var protectedRoads=RoadClearance(origin,out var valleyDeck);
        for (int i=0;i<Samples;i++)
        {
            Vector3 p = route[i];
            var key=Vector2Int.RoundToInt(new Vector2(p.x,p.z));
            if (valleyDeck.TryGetValue(key,out float roadHeight))
                route[i].y = Mathf.Max(p.y,roadHeight+GiantAppearance.Shared.height+3f);
        }
        // Propagate high points around the seam in both directions to limit grades.
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<Samples*2;i++)
        {
            int a=pass==0?i%Samples:Samples-1-i%Samples;
            int b=(a+(pass==0?1:Samples-1))%Samples;
            Vector3 delta=route[b]-route[a];
            delta.y=0;
            route[b].y=Mathf.Max(route[b].y,route[a].y-.085f*delta.magnitude);
        }

        var beams=new List<Vector3>();
        var indices=new List<int>();
        route[Samples]=route[0];
        for(int i=0;i<Samples;i++)
        {
            Vector3 a=route[i], b=route[i+1], delta=b-a;
            distances[i+1]=distances[i]+delta.magnitude;
            if(i>=GapStart && i<GapStart+GapSegments)continue;
            AppendBox(beams,indices,(a+b)*.5f-Vector3.up*.29f,Quaternion.LookRotation(delta),new Vector3(2,.36f,delta.magnitude+.07f));
            float height=a.y-ground[i];
            bool crossing=protectedRoads.Contains(Vector2Int.RoundToInt(new Vector2(a.x,a.z)));
            if(crossing)
            {
                var lateral=Vector3.Cross(Vector3.up,delta).normalized;
                for(int side=-1;side<=1;side+=2)
                    AppendBox(beams,indices,(a+b)*.5f+lateral*(side*.84f)-Vector3.up*.63f,Quaternion.LookRotation(delta),new Vector3(.21f,.54f,delta.magnitude+.07f));
            }
            if(!crossing && i%5==0 && height>.3f)
                AppendBox(beams,indices,a-Vector3.up*(height*.5f+.18f),Quaternion.LookRotation(new Vector3(delta.x,0,delta.z)),new Vector3(1.65f,height+.2f,.85f));
        }
        TrackMesh("Mountain railway deck and piers",beams,indices,new Color(.29f,.26f,.23f));

         BuildTrack();
        trainToon=new Material(surface){name="Rockwell railway comic ink"};
        trainToon.SetFloat("_StrokeWidth",.025f);
        trainToon.SetFloat("_ShadeSoftness",.065f);
        trainToon.SetFloat("_ShadeThreshold",.52f);
        trainToon.SetFloat("_MinimumShade",.36f);
        if(print){trainToon.SetTexture("_PrintMap",print);trainToon.SetFloat("_PrintStrength",.52f);}
        BuildTrain();
        travelled = RouteLength * .93f;
        PositionTrain();
        var stack=new GameObject("Chimney outlet").transform;
        stack.SetParent(cars[0],false);
        stack.localPosition=new Vector3(0,2.13f,1.53f);
        stack.gameObject.AddComponent<RockwellSteam>().Build(smokeArt);
    }

    // Sample all lanes and shoulders, including diagonal and curved road strips.
    static HashSet<Vector2Int> RoadClearance(Vector3 origin,out Dictionary<Vector2Int,float> valleyDeck)
    {
        var clear=new HashSet<Vector2Int>();
        var heights=new Dictionary<Vector2Int,float>();
        valleyDeck=heights;
        void Reserve(Vector3 p,int radius,bool valley=false)
        {
            var key=Vector2Int.RoundToInt(new Vector2(p.x,p.z));
            for(int x=-radius;x<=radius;x++)
            for(int z=-radius;z<=radius;z++)
            {
                var cell=key+new Vector2Int(x,z);
                clear.Add(cell);
                if(valley && (!heights.TryGetValue(cell,out float h) || p.y>h))
                    heights[cell]=p.y;
            }
        }
        foreach(var mesh in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!mesh.name.Contains("asphalt") && !mesh.name.Contains("Gravel shoulders"))continue;
                if(!mesh.sharedMesh || !mesh.sharedMesh.isReadable)continue;
                foreach(var v in mesh.sharedMesh.vertices)
                {
                    Vector3 p=mesh.transform.TransformPoint(v)-origin;
                    bool valley=mesh.name.Contains("asphalt") && p.x < -125 && p.x > -185 && p.z < -12 && p.z > -70;
                    Reserve(p,valley?6:3,valley);
                }
            }
        // Keep the entire tunnel bore and the entrances free, even under the hill.
        foreach(string name in new[]{"Snow Valley tunnel","Southwest tunnel","Southeast tunnel"})
        {
            var portal=GameObject.Find(name);
            if(!portal)continue;
            for(int i=-3;i<=24;i++)Reserve(portal.transform.TransformPoint(0,0,i)-origin,7);
        }
        return clear;
    }

    private void BuildTrack()
    {
        var iron = new List<Vector3>();
        var ironTriangles = new List<int>();
        var timber = new List<Vector3>();
        var timberTriangles = new List<int>();
        for (int i = 0; i < Samples; i++)
        {

            if(i>=GapStart && i<GapStart+GapSegments)continue;
            Vector3 from = route[i], to = route[i+1];
            Vector3 tangent = (to-from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up,tangent).normalized;
            Quaternion direction = Quaternion.LookRotation(tangent);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = (from+to)*.5f + right*(side*.66f) + Vector3.up*.035f;
                AppendBox(iron,ironTriangles,center,direction,new Vector3(.085f,.13f,(to-from).magnitude+.045f));
            }
            AppendBox(timber,timberTriangles,from-Vector3.up*.057f,direction,new Vector3(1.91f,.115f,.24f));
        }
        TrackMesh("Rockwell mountain loop",iron,ironTriangles,new Color(.42f,.43f,.43f));
        TrackMesh("Wooden rail sleepers",timber,timberTriangles,new Color(.32f,.22f,.17f));

        var gap = new GameObject("Rockwell lift bridge");
        TrackBreakLandmark=gap.transform;
        gap.transform.SetParent(transform,false);
        bridge=gap.AddComponent<RailwayRepair>();
        bridge.Build(route[GapStart],route[GapStart+GapSegments],(distances[GapStart]+distances[GapStart+GapSegments])*.5f,surface);
    }

    private static void AppendBox(List<Vector3> vertices,List<int> indices,Vector3 position,Quaternion rotation,Vector3 size)
    {
        int first = vertices.Count;
        for (int z = -1; z <= 1; z += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int x = -1; x <= 1; x += 2)
            vertices.Add(position+rotation*Vector3.Scale(size,new Vector3(x,y,z))*.5f);
        foreach (int index in BoxIndices) indices.Add(first+index);
    }

    private static readonly int[] BoxIndices = {
        0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,4,6,2,
        1,3,5,5,3,7,0,1,4,1,5,4,2,6,3,3,6,7
    };

    private void TrackMesh(string label,List<Vector3> vertices,List<int> triangles,Color tint)
    {
        var item = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        item.transform.SetParent(transform,false);
        var mesh = new Mesh { name=label };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        item.GetComponent<MeshFilter>().sharedMesh = mesh;
        if(label=="Mountain railway deck and piers"){
            item.layer=Terrain.activeTerrain?Terrain.activeTerrain.gameObject.layer:3;
            item.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        ColorRenderer(item.GetComponent<Renderer>(),tint);
        meshes.Add(mesh);
    }

    private void BuildTrain()
    {
        var ink = new Color(.19f,.20f,.22f);
        var red = new Color(.62f,.31f,.27f);
        var cream = new Color(.82f,.68f,.47f);
        for (int i = 0; i < cars.Length; i++)
        {
            var car = new GameObject(i == 0 ? "Rockwell steam locomotive" : "Rockwell rail car "+i).transform;
            car.SetParent(transform,false);
            cars[i] = car;
            Detail(car,"Rail deck",PrimitiveType.Cube,new Vector3(0,.52f,0),new Vector3(1.55f,.29f,4.35f),ink);
            for (int side=-1;side<=1;side+=2)
            for (int axle=-1;axle<=1;axle+=2)
                Detail(car,"Steel wheel",PrimitiveType.Cylinder,new Vector3(side*.66f,.29f,axle*1.35f),
                    new Vector3(.49f,.11f,.49f),ink,Quaternion.Euler(0,0,90));
            if (i == 0)
            {
                Detail(car,"Boiler",PrimitiveType.Cylinder,new Vector3(0,1.05f,.52f),
                    new Vector3(1.22f,1.46f,1.22f),ink,Quaternion.Euler(90,0,0));
                Detail(car,"Locomotive cab",PrimitiveType.Cube,new Vector3(0,1.30f,-1.34f),new Vector3(1.53f,1.64f,1.37f),red);
                Detail(car,"Cab roof",PrimitiveType.Cube,new Vector3(0,2.14f,-1.34f),new Vector3(1.72f,.16f,1.64f),ink);
                Detail(car,"Chimney",PrimitiveType.Cylinder,new Vector3(0,1.86f,1.53f),new Vector3(.32f,.27f,.32f),ink);
                Detail(car,"Engine lamp",PrimitiveType.Sphere,new Vector3(0,1.04f,2.04f),Vector3.one*.32f,cream);
            }
            else
            {
                Detail(car,"Carriage body",PrimitiveType.Cube,new Vector3(0,1.13f,0),
                    new Vector3(1.46f,1.03f,3.8f),i==1?red:new Color(.37f,.48f,.43f));
                Detail(car,"Carriage roof",PrimitiveType.Cube,new Vector3(0,1.69f,0),new Vector3(1.58f,.18f,4f),ink);
                for(int side=-1;side<=1;side+=2)
                for(int bay=-1;bay<=1;bay++)
                    Detail(car,"Carriage window",PrimitiveType.Cube,new Vector3(side*.74f,1.28f,bay*.98f),
                        new Vector3(.035f,.43f,.63f),cream);
            }
            SetupCarLods(car);
        }
    }

    private static void SetupCarLods(Transform car)
    {
        var detailed = car.GetComponentsInChildren<MeshRenderer>();
        var silhouette = new List<Renderer>(detailed.Length);
        foreach (var renderer in detailed)
        {
            string part = renderer.name;
            if (part != "Carriage window" && part != "Engine lamp")
                silhouette.Add(renderer);
        }
        var lod = car.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(.17f,detailed), new LOD(.015f,silhouette.ToArray()) });
        lod.RecalculateBounds();
    }

    private void Detail(Transform parent,string label,PrimitiveType shape,Vector3 position,Vector3 scale,
        Color tint,Quaternion? rotation=null)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = label;
        part.transform.SetParent(parent,false);
        part.transform.SetLocalPositionAndRotation(position,rotation ?? Quaternion.identity);
        part.transform.localScale = scale;
        part.GetComponent<Collider>().enabled = false;
        ColorRenderer(part.GetComponent<Renderer>(),tint);
    }

    private void ColorRenderer(Renderer renderer,Color tint)
    {
        renderer.sharedMaterial=trainToon?trainToon:surface;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor",tint);
        renderer.SetPropertyBlock(properties);
    }

    private void Update()
    {
        if (RouteLength <= 0f) return;
        travelled = Mathf.Repeat(travelled+bridge.Advance(travelled,RouteLength,Speed*Time.deltaTime),RouteLength);
        PositionTrain();
    }

    private void PositionTrain()
    {
        for (int i = 0; i < cars.Length; i++)
        {
            float at = Mathf.Repeat(travelled-i*CarSpacing,RouteLength);
            int segment = Array.BinarySearch(distances,at);
            if (segment < 0) segment = ~segment-1;
            segment = Mathf.Clamp(segment,0,Samples-1);
            Vector3 start=route[segment], end=route[segment+1];
            float t=Mathf.InverseLerp(distances[segment],distances[segment+1],at);
            cars[i].SetLocalPositionAndRotation(Vector3.Lerp(start,end,t),Quaternion.LookRotation(Vector3.Lerp(end-route[(segment+Samples-1)%Samples],route[(segment+2)%Samples]-start,t)));
        }
    }

    private void OnDestroy()
    {
        if(trainToon) Destroy(trainToon);
        foreach(var mesh in meshes) Destroy(mesh);
    }
}
