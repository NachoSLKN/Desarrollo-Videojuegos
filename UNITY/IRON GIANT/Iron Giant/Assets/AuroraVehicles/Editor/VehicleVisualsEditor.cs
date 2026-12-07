using UnityEditor;
using UnityEngine;
namespace AuroraVehicles.Editor
{
    [CustomEditor(typeof(VehicleVisuals))]
    public sealed class VehicleVisualsEditor : UnityEditor.Editor
    {
        float steering, rolling, travel;
        public override void OnInspectorGUI()
        {
            var vehicle = (VehicleVisuals)target;
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) { vehicle.SetPaint(vehicle.Paint); EditorUtility.SetDirty(vehicle); }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Wheel pose preview", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            steering = EditorGUILayout.Slider("Front steering", steering, -45, 45);
            rolling = EditorGUILayout.Slider("Rolling", rolling, -180, 180);
            travel = EditorGUILayout.Slider("Suspension travel (m)", travel, -.15f, .15f);
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("Reset wheel pose")) { steering = rolling = travel = 0; changed = true; }
            if (!changed) return;
            foreach (var w in vehicle.wheels)
            {
                if (w == null || !w.steering || !w.spin) continue;
                Undo.RecordObjects(new Object[] {w.steering, w.spin}, "Preview vehicle wheels");
            }
            for (int i = 0; i < vehicle.wheels.Length; i++) vehicle.SetWheel(i, i < 2 ? steering : 0, rolling, travel);
        }
    }
}
