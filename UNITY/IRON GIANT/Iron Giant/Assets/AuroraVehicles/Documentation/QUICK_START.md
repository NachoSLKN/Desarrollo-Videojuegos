# Quick start

For complete offline documentation, read `CityFleet_UserGuide.pdf` in the package Documentation folder. It includes setup instructions, the script reference and troubleshooting.

## Import and placement

1. Import the URP edition into an existing URP project, or the Built-in edition into a Built-in project. Use one edition per project.
2. Open `Assets/Scenes/ThirdPartyDemos/AuroraVehicles/VehicleShowcase.unity` to view all ten vehicles.
3. Drag any vehicle from `Assets/AuroraVehicles/Prefabs` into your scene. Each model has default, Pearl and Graphite colour prefabs.

Verified with Unity 6000.5.6f1 and URP 17.5.0. HDRP and other editor versions have not been verified.

## Wheels and visual controls

Scale is one unit per metre. +Z is forward, +Y is up and the left wheels have negative X. The root pivot is at ground level.

`Wheels/Steer_FL` and `Steer_FR` rotate around local Y for front steering. Each `Spin_*` rotates around local X to roll its tire and rim. Calipers steer with their wheel but remain outside the rolling transform. Move `Steer_*` vertically to display suspension travel. Bind these transforms to your own controller.

The `VehicleVisuals` component provides `SetWheel(index, steeringDegrees, rollingDegrees, suspensionMetres)`, `SetPaint(color)`, `SetLights(headlights, brakes)` and `ResetWheels()`. Wheel order is FL, FR, RL, RR. `SetLights` changes emission only; add real Light components separately if required.

Use the Inspector wheel-pose preview and reset it before saving unless the pose is intentional. Edit the Paint field for per-instance colour changes. Read `README.md` for code examples and material property-block performance considerations.

## Sockets and catalog

Named transforms under `Sockets` provide camera, light, exhaust, tow and roof-cargo attachment locations. For example, `GetSocket("Camera_Chase")` returns the suggested chase-camera point. Your own camera code controls tracking and orientation.

`Data/VehicleCatalog.asset` references ten vehicle definitions with prefab, dimensions, wheelbase, wheel radius and wheel-centre data.

## Geometry and limitations

Every vehicle includes three LOD levels, four independent wheels, four calipers, two approximate BoxColliders and a modeled underside. The SUV includes an underside protection plate; the pickup includes an underside spare tire. These are visual details rather than a simulated suspension rig.

All cabins have closed roofs and opaque glass. Interiors, opening doors/bonnets/tailgates, driving scripts, Rigidbody and WheelCollider components are not included. Palette UVs support solid colours; detailed liveries require additional UV or decal work. Use the prepared prefabs, since a raw FBX instance displays all three LOD levels together.

The models are Aurora Sport, Metro Hatch, Executive Sedan, Trail SUV, Ranger Pickup, Nano EV, Heritage Wagon, Parcel Van, Vela Fastback and Apex Muscle.
