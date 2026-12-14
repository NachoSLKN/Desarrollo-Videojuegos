using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AuroraVehicles.Editor
{
    /// <summary>Builds ready-to-use visual prefabs. Never changes a project's packages.</summary>
    public static class VehiclePackBuilder
    {
        public const string Root = "Assets/AuroraVehicles";
        static readonly string[] Cars = { "Aurora_Sport", "Metro_Hatch", "Executive_Sedan", "Trail_SUV", "Ranger_Pickup", "Nano_EV", "Heritage_Wagon", "Parcel_Van", "Vela_Fastback", "Apex_Muscle" };
        static readonly Vector3[] Paints = { new Vector3(.46f,.012f,.023f), new Vector3(.015f,.32f,.39f),
            new Vector3(.075f,.11f,.26f), new Vector3(.12f,.24f,.105f), new Vector3(.62f,.26f,.035f),
            new Vector3(.32f,.48f,.04f), new Vector3(.36f,.16f,.085f), new Vector3(.63f,.67f,.72f), new Vector3(.105f,.15f,.44f), new Vector3(.075f,.095f,.125f) };
        static readonly float[] Radii = { .444f, .34f, .365f, .435f, .445f, .30f, .355f, .40f, .37f, .405f };
        static readonly string[] WheelNames = { "FL", "FR", "RL", "RR" };

        [MenuItem("Tools/Aurora Vehicles/Rebuild URP Prefabs")]
        public static void BuildUrp() { if (Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build(true); }

        [MenuItem("Tools/Aurora Vehicles/Rebuild Built-in Prefabs")]
        public static void BuildBuiltIn() { if (Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build(false); }

        public static void BuildBatch()
        {
            try
            {
                Build(true);
                InspectAndValidate();
                AssetDatabase.ExportPackage(Root, Path.GetFullPath("../AuroraVehicles_URP.unitypackage"), ExportPackageOptions.Recurse);
                Debug.Log("AURORA_PACK_BUILD_OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(bool urp)
        {
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) throw new InvalidOperationException("The selected pipeline's Lit shader is unavailable. Install/configure that pipeline before rebuilding.");
            foreach (string dir in new[] { "Materials", "Prefabs", "Scenes", "Data" }) Directory.CreateDirectory(Root + "/" + dir);
            AssetDatabase.Refresh();
            ConfigureTextures();
            var baseMaterials = CreateMaterials(shader, urp);
            for (int c = 0; c < Cars.Length; c++)
            {
                string path = Root + "/Models/" + Cars[c] + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.globalScale = 1;
                importer.useFileScale = true;
                importer.bakeAxisConversion = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.generateSecondaryUV = true;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "AV_Paint"), AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Paint_"+Cars[c]+".mat"));
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "AV_Surface"), baseMaterials[0]);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "AV_Headlight"), baseMaterials[1]);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "AV_Taillight"), baseMaterials[2]);
                importer.SaveAndReimport();
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject root = new GameObject(Cars[c]);
                var body = Child(root.transform, "Body");
                var wheels = Child(root.transform, "Wheels");
                var levels = new List<Renderer>[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
                var instance = UnityEngine.Object.Instantiate(model);
                instance.name = "ImportWork";
                var meshes = instance.GetComponentsInChildren<MeshFilter>();
                foreach (var mf in meshes.Where(m => m.name.Contains("_Body_")))
                    AddMesh(mf, body, Vector3.zero, levels, baseMaterials, c, urp);
                foreach (var suffix in WheelNames)
                {
                    var source = meshes.Single(m => m.name == Cars[c] + "_Wheel_" + suffix + "_LOD0");
                    var steer = Child(wheels, "Steer_" + suffix);
                    steer.localPosition = source.transform.position;
                    var spin = Child(steer, "Spin_" + suffix);
                    foreach (var mf in meshes.Where(m => m.name.Contains("_Wheel_" + suffix + "_")))
                        AddMesh(mf, spin, Vector3.zero, levels, baseMaterials, c, urp);
                    foreach (var mf in meshes.Where(m => m.name.Contains("_Caliper_" + suffix + "_")))
                        AddMesh(mf, steer, Vector3.zero, levels, baseMaterials, c, urp);
                }
                UnityEngine.Object.DestroyImmediate(instance);
                var lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.55f, levels[0].ToArray()), new LOD(.22f, levels[1].ToArray()), new LOD(.025f, levels[2].ToArray()) });
                lod.RecalculateBounds();
                AddColliders(root, c);
                AddIntegration(root, c);
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + Cars[c] + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
                foreach (string variant in new[] { "Pearl", "Graphite" })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + Cars[c] + ".prefab");
                    var v = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    v.name = Cars[c] + "_" + variant;
                    var paint = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Paint_" + variant + ".mat");
                    foreach (var r in v.GetComponentsInChildren<MeshRenderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int j = 0; j < mats.Length; j++) if (mats[j].name.StartsWith("Paint_")) mats[j] = paint;
                        r.sharedMaterials = mats;
                    }
                    v.GetComponent<VehicleVisuals>().SetPaint(paint.GetColor(urp ? "_BaseColor" : "_Color"));
                    PrefabUtility.SaveAsPrefabAsset(v, Root + "/Prefabs/" + v.name + ".prefab");
                    UnityEngine.Object.DestroyImmediate(v);
                }
            }
            AssetDatabase.SaveAssets();
            CreateCatalog();
            CreateShowcase(baseMaterials[3], urp);
            AssetDatabase.Refresh();
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void AddIntegration(GameObject root, int car)
        {
            var visual = root.AddComponent<VehicleVisuals>();
            for (int i = 0; i < 4; i++)
            {
                var steer = root.transform.Find("Wheels/Steer_" + WheelNames[i]);
                visual.wheels[i] = new VehicleVisuals.Wheel {steering=steer, spin=steer.Find("Spin_"+WheelNames[i]), restPosition=steer.localPosition};
            }
            Bounds b = root.transform.Find("Body/Body_LOD0").GetComponent<Renderer>().bounds;
            visual.sockets=Child(root.transform,"Sockets");
            Socket(visual.sockets,"Camera_Chase",new Vector3(0,b.max.y+.9f,b.min.z-3));
            Socket(visual.sockets,"Camera_Roof",new Vector3(0,b.max.y+.15f,0));
            Socket(visual.sockets,"Roof_Cargo",new Vector3(0,b.max.y+.03f,-.3f));
            foreach (int side in new[]{-1,1})
            {
                Socket(visual.sockets,"Headlight_"+(side<0?"L":"R"),new Vector3(side*b.size.x*.29f,Radii[car]+.35f,b.max.z));
                Socket(visual.sockets,"Taillight_"+(side<0?"L":"R"),new Vector3(side*b.size.x*.34f,Radii[car]+.35f,b.min.z),true);
            }
            Socket(visual.sockets,"Exhaust_Main",new Vector3(b.size.x*.27f,.36f,b.min.z),true);
            Socket(visual.sockets,"Tow_Front",new Vector3(0,Radii[car],b.max.z));
            Socket(visual.sockets,"Tow_Rear",new Vector3(0,Radii[car],b.min.z),true);
            visual.SetPaint(new Color(Paints[car].x,Paints[car].y,Paints[car].z,1));
        }
        static void Socket(Transform parent,string name,Vector3 position,bool rear=false)
        {
            var t=Child(parent,name);t.localPosition=position;
            if(rear)t.localRotation=Quaternion.Euler(0,180,0);
        }
        static void CreateCatalog()
        {
            var definitions=new VehicleDefinition[Cars.Length];
            for(int i=0;i<Cars.Length;i++)
            {
                string path=Root+"/Data/"+Cars[i]+".asset";
                var d=AssetDatabase.LoadAssetAtPath<VehicleDefinition>(path);
                if(!d){d=ScriptableObject.CreateInstance<VehicleDefinition>();AssetDatabase.CreateAsset(d,path);}
                d.prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+Cars[i]+".prefab");
                var renderers=d.prefab.GetComponent<LODGroup>().GetLODs()[0].renderers;
                Bounds b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
                d.dimensions=b.size;d.wheelRadius=Radii[i];
                d.wheelCentres=d.prefab.GetComponent<VehicleVisuals>().wheels.Select(w=>w.restPosition).ToArray();
                d.wheelbase=Mathf.Abs(d.wheelCentres[0].z-d.wheelCentres[2].z);
                EditorUtility.SetDirty(d);definitions[i]=d;
            }
            string catalogPath=Root+"/Data/VehicleCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<VehicleCatalog>(catalogPath);
            if(!catalog){catalog=ScriptableObject.CreateInstance<VehicleCatalog>();AssetDatabase.CreateAsset(catalog,catalogPath);}
            catalog.vehicles=definitions;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        }

        static void ConfigureTextures()
        {
            foreach (string name in new[] { "Vehicle_Albedo", "Vehicle_MetallicSmoothness" })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(Root + "/Textures/" + name + ".png");
                imp.sRGBTexture = name == "Vehicle_Albedo";
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = false;
                imp.mipmapEnabled = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        static Material WriteMaterial(string name, Shader shader, Vector3 color, bool urp, bool emission = false)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = material == null;
            if (fresh) material = new Material(shader) { name = name };
            material.shader = shader;
            material.shaderKeywords=Array.Empty<string>();
            material.SetColor(urp ? "_BaseColor" : "_Color", new Color(color.x,color.y,color.z,1));
            material.SetTexture(urp ? "_BaseMap" : "_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Vehicle_Albedo.png"));
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Vehicle_MetallicSmoothness.png"));
            material.SetFloat("_Metallic", 1);
            material.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", 1);
            material.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
            material.SetFloat("_SmoothnessTextureChannel", 0);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Vehicle_Albedo.png"));
                material.SetColor("_EmissionColor", Color.white * .35f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (fresh) AssetDatabase.CreateAsset(material, path);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material[] CreateMaterials(Shader shader, bool urp)
        {
            for (int i=0;i<Cars.Length;i++) WriteMaterial("Paint_"+Cars[i],shader,Paints[i],urp);
            WriteMaterial("Paint_Pearl",shader,new Vector3(.8f,.83f,.86f),urp);
            WriteMaterial("Paint_Graphite",shader,new Vector3(.045f,.055f,.07f),urp);
            return new[] { WriteMaterial("Surface",shader,Vector3.one,urp),
                WriteMaterial("Headlights",shader,Vector3.one,urp,true), WriteMaterial("Taillights",shader,Vector3.one,urp,true),
                WriteMaterial("ShowcaseGround",shader,new Vector3(.26f,.30f,.35f),urp) };
        }

        static void AddMesh(MeshFilter source, Transform parent, Vector3 position, List<Renderer>[] lods, Material[] mats, int car, bool urp)
        {
            int level = int.Parse(source.name.Substring(source.name.Length - 1));
            var obj = new GameObject(source.name.Substring(Cars[car].Length+1));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            var sourceRenderer = source.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=sourceRenderer.sharedMaterials;
            lods[level].Add(renderer);
        }

        static void AddColliders(GameObject root, int index)
        {
            var meshes = root.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.EndsWith("LOD0")).ToArray();
            Bounds bounds = meshes[0].GetComponent<Renderer>().bounds;
            foreach (var mf in meshes.Skip(1)) bounds.Encapsulate(mf.GetComponent<Renderer>().bounds);
            var colliders = Child(root.transform,"Colliders");
            var body=Child(colliders,"Chassis").gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0, Radii[index]+.13f, bounds.center.z);
            body.size = new Vector3(bounds.size.x*.77f,.43f,bounds.size.z*.92f);
            var cabin=Child(colliders,"Cabin").gameObject.AddComponent<BoxCollider>();
            cabin.center = new Vector3(0, bounds.max.y-.25f, index==4 ? .5f : -.1f);
            cabin.size = new Vector3(bounds.size.x*.65f,.50f,index==4 ? 1.45f : bounds.size.z*.40f);
        }

        static void CreateShowcase(Material groundMat, bool urp)
        {
            groundMat.SetTexture(urp ? "_BaseMap" : "_MainTex",null);
            groundMat.SetTexture("_MetallicGlossMap",null);
            groundMat.DisableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
            groundMat.SetFloat("_Metallic",0);
            groundMat.SetFloat(urp ? "_Smoothness" : "_Glossiness",.15f);
            EditorUtility.SetDirty(groundMat);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.5f,.55f,.62f);
            for(int i=0;i<Cars.Length;i++)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+Cars[i]+".prefab");
                var car=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                car.transform.position=new Vector3((i%5-2)*3.4f,0,(i/5-.5f)*6.6f);
            }
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name="Showcase Ground";
            ground.transform.position=new Vector3(0,-.11f,0); ground.transform.localScale=new Vector3(24,.2f,16);
            ground.GetComponent<MeshRenderer>().sharedMaterial=groundMat;
            var key=new GameObject("Key Light").AddComponent<Light>(); key.type=LightType.Directional; key.intensity=2.1f;
            key.transform.rotation=Quaternion.Euler(42,-30,0); key.shadows=LightShadows.Soft;
            var fill=new GameObject("Fill Light").AddComponent<Light>(); fill.type=LightType.Directional; fill.intensity=.8f;
            fill.transform.rotation=Quaternion.Euler(30,160,0);
            var cam=new GameObject("Showcase Camera").AddComponent<Camera>(); cam.tag="MainCamera";
            cam.transform.position=new Vector3(13,17,23); cam.transform.LookAt(new Vector3(0,.6f,0));
            cam.fieldOfView=43; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.09f,.12f,.17f);
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/ThirdPartyDemos/AuroraVehicles/VehicleShowcase.unity");
        }

        public static void InspectAndValidate()
        {
            var report=new List<string>();
            foreach(string car in Cars)
            {
                var p=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+car+".prefab");
                if(p.transform.localPosition!=Vector3.zero || p.transform.localRotation!=Quaternion.identity || p.transform.localScale!=Vector3.one)
                    throw new Exception("Prefab root transform invalid: "+car);
                var group=p.GetComponent<LODGroup>();
                var visual=p.GetComponent<VehicleVisuals>();
                if(!visual || visual.wheels.Length!=4 || visual.wheels.Any(w=>w==null || !w.spin || !w.steering) || !visual.GetSocket("Camera_Chase")) throw new Exception("Visual bindings missing: "+car);
                if(group==null || group.GetLODs().Length!=3) throw new Exception("Three LODs required: "+car);
                int[] totals=new int[3];
                var body=p.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Body_LOD0");
                if(body.sharedMaterials.Length<3 || !body.sharedMaterials.Any(m=>m.name=="Surface")) throw new Exception("Body atlas material mapping invalid: "+car);
                for(int l=0;l<3;l++)
                    foreach(var r in group.GetLODs()[l].renderers)
                    {
                        if(r==null) throw new Exception("Missing LOD renderer: "+car);
                        var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                        if(mesh==null || mesh.vertexCount==0) throw new Exception("Empty mesh: "+car);
                        if(mesh.uv.Length==0) throw new Exception("UVs missing: "+car);
                        totals[l]+= (int)Enumerable.Range(0,mesh.subMeshCount).Sum(j=> (long)mesh.GetIndexCount(j))/3;
                        if(r.sharedMaterials.Any(m=>m==null || m.shader==null)) throw new Exception("Missing material: "+car);
                    }
                foreach(string wheel in WheelNames)
                {
                    var steer=p.transform.Find("Wheels/Steer_"+wheel);
                    var spin=steer.Find("Spin_"+wheel);
                    var mf=spin.GetComponentsInChildren<MeshFilter>().Single(m=>m.name.EndsWith("LOD0"));
                    if(mf.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>m.name.StartsWith("Paint_"))) throw new Exception("Paint must not tint wheels: "+car+" "+wheel);
                    if(mf.sharedMesh.bounds.center.magnitude>.09f) throw new Exception("Wheel pivot is off-centre: "+car+" "+wheel+" "+mf.sharedMesh.bounds.center);
                    if(wheel.StartsWith("F") && steer.localPosition.z<=0) throw new Exception("Front axis must be +Z: "+car+" "+steer.localPosition);
                    if(wheel.EndsWith("L") && steer.localPosition.x>=0) throw new Exception("Left wheel must be -X: "+car+" "+steer.localPosition);
                    report.Add(car+" "+wheel+" pivot="+steer.localPosition.ToString("F4"));
                }
                if(!(totals[0]>totals[1] && totals[1]>totals[2] && totals[2]>0)) throw new Exception("LOD triangle counts invalid: "+car);
                report.Add(car+" triangles="+string.Join("/",totals));
            }
            string reportPath=Path.GetFullPath("../Reports/unity_validation.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllLines(reportPath,report);
        }
    }
}
