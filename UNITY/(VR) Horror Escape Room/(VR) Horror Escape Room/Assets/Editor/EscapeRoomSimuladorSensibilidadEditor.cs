#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

/// <summary>
/// Aplica una sola vez x3 al prefab seleccionado del XR Interaction Simulator.
/// Nunca altera el simulador en Play ni multiplica cada vez que se inicia.
/// Crea un prefab NUEVO para no modificar el sample original.
/// </summary>
public static class EscapeRoomSimuladorSensibilidadEditor
{
    [MenuItem("Escape Room XR/Crear simulador x3 desde prefab seleccionado")]
    private static void CrearSimuladorX3()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Sal del modo Play antes de crear el simulador x3.");
            return;
        }
        GameObject prefab = Selection.activeObject as GameObject;
        string ruta = prefab != null ? AssetDatabase.GetAssetPath(prefab) : null;
        if (prefab == null || string.IsNullOrEmpty(ruta) || !PrefabUtility.IsPartOfPrefabAsset(prefab))
        {
            EditorUtility.DisplayDialog("Escape Room XR", "Selecciona en Project el prefab XR Interaction Simulator (no su instancia en Hierarchy).", "Aceptar");
            return;
        }
        string destino = "Assets/XRInteractionSimulator_EscapeRoom_x3.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(destino) != null)
        {
            EditorUtility.DisplayDialog("Escape Room XR", "Ya existe XRInteractionSimulator_EscapeRoom_x3.prefab. No se ha vuelto a multiplicar. Para rehacerlo, elimina o renombra primero ese archivo.", "Aceptar");
            return;
        }
        GameObject contenido = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            XRInteractionSimulator sim = contenido.GetComponentInChildren<XRInteractionSimulator>(true);
            if (sim == null)
            {
                EditorUtility.DisplayDialog("Escape Room XR", "El prefab seleccionado no contiene XRInteractionSimulator.", "Aceptar");
                return;
            }
            sim.translateXSpeed *= 3f;
            sim.translateYSpeed *= 3f;
            sim.translateZSpeed *= 3f;
            sim.rotateXSensitivity *= 3f;
            sim.rotateYSensitivity *= 3f;
            sim.mouseScrollRotateSensitivity *= 3f;
            // No tocamos bodyTranslateMultiplier: duplicaria el factor x3.
            PrefabUtility.SaveAsPrefabAsset(contenido, destino);
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(destino);
            Debug.Log("Escape Room XR: prefab x3 creado en " + destino + ". Asignalo en Project Settings > XR Plug-in Management > XR Interaction Toolkit > XR Interaction Simulator prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contenido);
        }
    }
}
#endif
