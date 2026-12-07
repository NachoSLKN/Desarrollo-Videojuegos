using UnityEngine;
namespace AuroraVehicles
{
    [CreateAssetMenu(menuName = "Aurora Vehicles/Vehicle Catalog")]
    public sealed class VehicleCatalog : ScriptableObject { public VehicleDefinition[] vehicles; }
}
