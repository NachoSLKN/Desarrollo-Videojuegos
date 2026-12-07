using UnityEngine;
namespace AuroraVehicles
{
    [CreateAssetMenu(menuName = "Aurora Vehicles/Vehicle Definition")]
    public sealed class VehicleDefinition : ScriptableObject
    {
        public GameObject prefab;
        [Tooltip("Unity axes: width X, height Y, length Z. Metres.")] public Vector3 dimensions;
        public float wheelRadius, wheelbase;
        [Tooltip("FL, FR, RL, RR in prefab local space.")] public Vector3[] wheelCentres;
    }
}
