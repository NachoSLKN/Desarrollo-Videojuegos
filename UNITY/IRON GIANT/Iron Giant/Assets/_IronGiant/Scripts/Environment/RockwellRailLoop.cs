using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class RockwellRailLoop : MonoBehaviour
{
    private const int Samples = 240;
    private const int GapStart = 39;
    private const int GapSegments = 3;
    private const float Speed = 7f;
    private const float CarSpacing = 5.2f;
    private readonly Vector3[] route = new Vector3[Samples+1];
    private readonly float[] distances = new float[Samples+1];
    private readonly Transform[] cars = new Transform[3];
    private readonly List<Mesh> meshes = new();
    private Material surface;
    private float travelled;
    public float Travelled => travelled;
    public float RouteLength => distances[Samples];
    public Transform TrackBreakLandmark { get; private set; }

    public void Build(Vector3 origin, RockwellCoastalScenery coast, Material material)
    {
        surface = material;
        transform.position = origin;
        for (int i = 0; i <= Samples; i++)
        {
            float angle = i % Samples * (Mathf.PI * 2f / Samples);
            float x = -26f + 70f * Mathf.Cos(angle);
            float z = 84f * Mathf.Sin(angle);
            // Keep the west curve clear of the new avenue and leave room for the northern blocks.
            if (Terrain.activeTerrain && Terrain.activeTerrain.terrainData.size.x == 625f)
            {
                x += 10f * Mathf.SmoothStep(0,1,(-x-73f)/20f);
                z += 8f * Mathf.SmoothStep(0,1,(z-60f)/20f);
            }
            route[i] = new Vector3(x, coast.FloorHeight(x,z) + .17f, z);
            if (i > 0) distances[i] = distances[i-1] + Vector3.Distance(route[i-1],route[i]);
        }
        BuildTrack();
        BuildTrain();
        travelled = RouteLength * .93f;
        PositionTrain();
    }

    private void BuildTrack()
    {
        var iron = new List<Vector3>();
        var ironTriangles = new List<int>();
        var timber = new List<Vector3>();
        var timberTriangles = new List<int>();
        for (int i = 0; i < Samples; i++)
        {
            if (i >= GapStart && i < GapStart + GapSegments) continue;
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
        TrackMesh("Rail loop with cosmetic break",iron,ironTriangles,new Color(.42f,.43f,.43f));
        TrackMesh("Wooden rail sleepers",timber,timberTriangles,new Color(.32f,.22f,.17f));

        var gap = new GameObject("Cosmetic track break");
        TrackBreakLandmark=gap.transform;
        gap.transform.SetParent(transform,false);
        gap.transform.localPosition = (route[GapStart]+route[GapStart+GapSegments])*.5f;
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
            if (part != "Carriage window" && part != "Engine lamp" && part != "Chimney")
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
        renderer.sharedMaterial=surface;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor",tint);
        renderer.SetPropertyBlock(properties);
    }

    private void Update()
    {
        if (RouteLength <= 0f) return;
        travelled = Mathf.Repeat(travelled+Speed*Time.deltaTime,RouteLength);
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
            cars[i].SetLocalPositionAndRotation(Vector3.Lerp(start,end,t),Quaternion.LookRotation(end-start));
        }
    }

    private void OnDestroy()
    {
        foreach(var mesh in meshes) Destroy(mesh);
    }
}
