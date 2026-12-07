# Technical specifications

Imported triangle counts in Unity 6000.5.6f1, including body, four wheel assemblies, four calipers and underside. Source counts differ slightly because Unity removes degenerate triangles.

| Vehicle | LOD0 | LOD1 | LOD2 |
|---|---:|---:|---:|
| Aurora_Sport | 14834 | 7312 | 3091 |
| Metro_Hatch | 11080 | 5524 | 2402 |
| Executive_Sedan | 11544 | 5756 | 2506 |
| Trail_SUV | 12184 | 6076 | 2642 |
| Ranger_Pickup | 12544 | 6256 | 2722 |
| Nano_EV | 11116 | 5526 | 2386 |
| Heritage_Wagon | 11676 | 5822 | 2536 |
| Parcel_Van | 12336 | 6136 | 2652 |
| Vela_Fastback | 13208 | 6580 | 2858 |
| Apex_Muscle | 13292 | 6630 | 2888 |

10 unique FBX models, 30 visual prefabs (three colours per model), 3 LODs each. 27 meshes per FBX / 9 per LOD. Four wheels and four calipers independently bound. Two shared 256x256 PNG textures (albedo, metallic/smoothness), 16 materials including paints and showcase ground. 10 definitions and 1 catalog. Three runtime helper classes, two Editor tools. No runtime package dependency.

Scale 1 unit = 1 metre. +Z front, +Y up, +X right. Root transform zero/identity/one. Wheel pivots at axle centres; local X rolling and local Y steering. Dimensions/wheelbase/radius in Data/VehicleCatalog.asset.

Two approximate BoxColliders per vehicle. No Rigidbody, WheelCollider, driving controller, animation, skeleton or damage models. Doors/bonnet/tailgate fixed. All roofs closed, opaque glass, no modeled interiors. Underside details are visual, not a simulation rig.

Verified editor Unity 6000.5.6f1; URP 17.5.0 and Built-in editions. HDRP, other Unity versions and target-platform performance unverified. Rebuild tools do not install dependencies or configure project pipelines. Materials/property blocks control appearance; SetLights does not create lights.
