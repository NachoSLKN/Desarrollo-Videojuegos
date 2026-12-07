using System;
using UnityEngine;

namespace AuroraVehicles
{
    /// <summary>Visual integration only. Wheel order: FL, FR, RL, RR. Angles in degrees, travel in metres.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class VehicleVisuals : MonoBehaviour
    {
        [Serializable] public class Wheel
        {
            public Transform steering, spin;
            public Vector3 restPosition;
        }
        public Wheel[] wheels = new Wheel[4];
        public Transform sockets;
        [SerializeField] Color paint = Color.white;
        public Color Paint => paint;
        MaterialPropertyBlock block;
        void OnEnable() => SetPaint(paint);

        public void SetWheel(int index, float steeringDegrees, float rollingDegrees, float suspensionMetres = 0)
        {
            if (index < 0 || index >= wheels.Length) throw new ArgumentOutOfRangeException(nameof(index));
            var w = wheels[index];
            if (w == null || !w.steering || !w.spin) return;
            w.steering.localPosition = w.restPosition + Vector3.up * suspensionMetres;
            w.steering.localRotation = Quaternion.Euler(0, steeringDegrees, 0);
            w.spin.localRotation = Quaternion.Euler(rollingDegrees, 0, 0);
        }
        public void ResetWheels() { for (int i = 0; i < wheels.Length; i++) SetWheel(i, 0, 0); }
        public Transform GetSocket(string socketName) => sockets ? sockets.Find(socketName) : null;
        public void SetPaint(Color color)
        {
            paint = color;
            Apply("Paint_", "_BaseColor", color, "_Color");
        }
        public void SetLights(float headlights, float brakes)
        {
            Apply("Headlights", "_EmissionColor", Color.white * Mathf.Max(0, headlights));
            Apply("Taillights", "_EmissionColor", Color.white * Mathf.Max(0, brakes));
        }
        void Apply(string materialPrefix, string property, Color color, string additionalProperty = null)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i] || !materials[i].name.StartsWith(materialPrefix, StringComparison.Ordinal)) continue;
                    block.Clear(); renderer.GetPropertyBlock(block, i);
                    block.SetColor(property, color);
                    if (additionalProperty != null) block.SetColor(additionalProperty, color);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
