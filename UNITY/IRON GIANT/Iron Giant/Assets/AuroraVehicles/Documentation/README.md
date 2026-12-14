# Aurora Vehicles

Offline documentation: [City Fleet User Guide](CityFleet_UserGuide.pdf) includes a contents page, a numbered setup tutorial, the script API reference and troubleshooting.

Ten stylized vehicles: sports coupe, hatchback, sedan, SUV, pickup, micro EV, station wagon, panel van, closed fastback coupe and muscle coupe. The package contains models and visual prefabs. No driving controller, vehicle physics, audio or input dependencies are included.

## Quick start

1. Import `AuroraVehicles_URP.unitypackage` into a Unity 6 project that already uses Universal Render Pipeline. Use the separate Built-in package for a Built-in project; import one pipeline edition, not both.
2. Open `Assets/Scenes/ThirdPartyDemos/AuroraVehicles/VehicleShowcase.unity` to view all ten models.
3. Drag any prefab from `Assets/AuroraVehicles/Prefabs` into your scene. Each vehicle has its default paint, a Pearl variant and a Graphite variant: 30 prefabs, representing 10 unique vehicle models.

Development and verification editor: Unity 6000.5.6f1, URP 17.5.0. Other editor versions, HDRP and target-platform performance have not been verified.

## Wheel hierarchy

Each prefab has the following hierarchy (FL = front left, FR = front right, RL = rear left, RR = rear right):

```
Vehicle
  Body
    Body_LOD0 / Body_LOD1 / Body_LOD2
  Wheels
    Steer_FL
      Spin_FL
        Wheel_FL_LOD0 / Wheel_FL_LOD1 / Wheel_FL_LOD2
      Caliper_FL_LOD0 / Caliper_FL_LOD1 / Caliper_FL_LOD2
    Steer_FR / Steer_RL / Steer_RR   [same structure]
  Colliders
    Chassis
    Cabin
```

Set `Steer_FL.localRotation` and `Steer_FR.localRotation` to a Y-axis rotation for steering. Rotate each `Spin_*` around local X to roll its tire and rim together. The caliper is outside `Spin_*`, so it turns with steering and stays still during rolling. Suspension can move each `Steer_*` vertically. Bind these transforms to your own controller or WheelCollider system as needed. Do not rotate each LOD separately.

The prefab root is at ground level, with position and rotation zero, scale one, +Z forward, +Y up, +X right. All dimensions are metres. The left wheel has negative X. Axle origins are centred on the tire; asymmetric rim lips can offset the mesh bounding-box centre slightly.

## Materials and colours

Change or duplicate `Materials/Paint_<Vehicle>.mat` to recolour a car. Pearl and Graphite are shared paint materials used by prefab variants. The shared `Surface` atlas material supplies rubber, metal, trim, smoked windows, brake calipers and bed lining. Front and rear lights use separate emissive materials. Glass is deliberately opaque; vehicles have no modeled interior.

Two shared 256 x 256 PNG textures are included: an sRGB albedo palette and a linear metallic/smoothness palette (red = metallic, alpha = smoothness). UV0 addresses palette cells, with margins to protect against texture bleeding. Unity generates secondary lightmap UVs during import. These palette UVs suit solid-colour customization; detailed decals or liveries require a new UV layout or a decal workflow.

## LODs and collision

The root LODGroup manages all body, wheel and caliper renderers together. Default screen-height thresholds are 0.55, 0.22 and 0.025; tune them for your camera. Renderer changes leave wheel transform bindings intact. FBX files contain all three LOD levels. Use the supplied prefabs: raw FBX instances show the three LOD levels together until an LODGroup is configured.

Two BoxColliders approximate the chassis and cabin. They are for general scene collision and require adjustment for specialized vehicle physics. No Rigidbody or WheelCollider is added. Cars are not marked Static, so the same prefab remains suitable for moving vehicles. Mark a placed instance Static only if it will stay parked.

## Pipeline conversion

`Tools > Aurora Vehicles > Rebuild URP Prefabs` or `Rebuild Built-in Prefabs` regenerates package materials, prefabs and the showcase for the selected installed pipeline. The tool asks to save modified scenes before replacing the active scene. It does not install packages or change your render-pipeline settings. Rebuilding overwrites generated assets; back up customized materials and prefabs first.

## Model limitations

All ten vehicles include a modeled underside: a dark floorpan, frame rails, crossmembers, axle shafts, suspension links and exhaust. The SUV has an underside protection plate; the pickup also carries a horizontal spare tire. These are visual body details rather than a mechanically simulated suspension rig.

Doors, bonnet and tailgate are part of the fixed body mesh. They do not open. There are no skeletons, damage meshes, transparent glass or driving-controller scripts. Four wheel assemblies and four brake calipers are independent per vehicle. The pickup has a modeled open cargo bed; the SUV has a roof rack. Models have no real manufacturer logos.

See `TECHNICAL.md` for imported triangle counts and dimensions.

## Integration helpers

Every prefab has a `VehicleVisuals` component. It does not run physics or read input. Wheel order is FL, FR, RL, RR; steering/rolling angles are degrees, suspension travel is metres relative to the supplied rest position. Positive local-X roll moves a +Z-forward car. Calipers turn with steering, independently of wheel rolling.

```csharp
using AuroraVehicles;
// Obtain from your instantiated vehicle:
VehicleVisuals visuals = vehicle.GetComponent<VehicleVisuals>();
visuals.SetWheel(0, steeringDegrees: 20, rollingDegrees: 90, suspensionMetres: .03f);
visuals.SetPaint(new UnityEngine.Color(.1f, .4f, .8f));
visuals.SetLights(headlights: 2, brakes: 1);
UnityEngine.Transform chase = visuals.GetSocket("Camera_Chase");
visuals.ResetWheels();
```

`SetPaint` and `SetLights` use per-material property blocks across all LODs; shared material assets remain unchanged. Headlights/brakes control emission only, not real Light components. Add your own lights at the supplied sockets. Per-instance property blocks can affect SRP batching; shared paint materials suit large traffic populations. Call the setters when a value changes, rather than repeatedly for unchanged values.

The component's Inspector includes an Undo-enabled wheel pose preview, reset button and editable Paint colour. Paint is restored on enable in Edit and Play mode; the component has no Update loop. Preview rotations are scene/prefab edits: reset before saving unless the pose is intentional. Default colours also match the assigned materials.

`Sockets` contains Camera_Chase, Camera_Roof, Roof_Cargo, Headlight_L/R, Taillight_L/R, Exhaust_Main, Tow_Front/Rear. Positions are convenient visual attachment suggestions, not mechanically exact specifications. Socket +Z points outward; cameras may need their own offsets and look-at logic.

`Data/VehicleCatalog.asset` references all ten `VehicleDefinition` assets. Each definition contains its default prefab, dimensions (width X / height Y / length Z), wheelbase, wheel radius and four wheel centres in metres. Assign the catalog to your own traffic/spawn system. Pearl and Graphite variants remain available separately in Prefabs.
