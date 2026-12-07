#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Configura el loader de Standalone y el simulador de XR Interaction Toolkit.
public static class GestorXRModosEditor
{
    private const string OpenXR = "UnityEngine.XR.OpenXR.OpenXRLoader";
    private const string Mock = "Unity.XR.MockHMD.MockHMDLoader";
    private const BuildTargetGroup Target = BuildTargetGroup.Standalone;

    [MenuItem("Gestor XR/1 - Simulador (teclado y raton)")]
    private static void Simulador()
    {
        if (!Ready(out var xr, out var manager)) return;
        if (!TrySimulatorSettings(out var simulator)) return;
        if (!Remove(manager, OpenXR) || !Remove(manager, Mock)) return;
        SetSimulator(simulator, true);
        xr.InitManagerOnStart = false;
        Save(xr, manager);
        Debug.Log("[Gestor XR] Simulador activado para el Editor.");
    }

    [MenuItem("Gestor XR/2 - Meta Quest Link (OpenXR)")]
    private static void QuestLink()
    {
        if (!Ready(out var xr, out var manager)) return;
        if (!Remove(manager, Mock)) return;
        if (!XRPackageMetadataStore.AssignLoader(manager, OpenXR, Target))
        {
            Debug.LogError("[Gestor XR] No se pudo activar OpenXR. Instala OpenXR Plugin, verifica Standalone y vuelve a intentarlo.");
            OpenXRSettings();
            return;
        }
        if (TrySimulatorSettings(out var simulator)) SetSimulator(simulator, false);
        xr.InitManagerOnStart = true;
        Save(xr, manager);
        Debug.Log("[Gestor XR] OpenXR activado para Meta Quest Link.");
    }

    [MenuItem("Gestor XR/3 - Mock HMD (opcional)")]
    private static void MockHMD()
    {
        if (!Ready(out var xr, out var manager)) return;
        if (!Remove(manager, OpenXR)) return;
        if (!XRPackageMetadataStore.AssignLoader(manager, Mock, Target))
        {
            Debug.LogError("[Gestor XR] Mock HMD no disponible. Instala el paquete Mock HMD si es compatible, o usa XR Interaction Simulator.");
            OpenXRSettings();
            return;
        }
        if (TrySimulatorSettings(out var simulator)) SetSimulator(simulator, false);
        xr.InitManagerOnStart = true;
        Save(xr, manager);
        Debug.Log("[Gestor XR] Mock HMD activado. Es distinto de XR Interaction Simulator.");
    }

    [MenuItem("Gestor XR/4 - Ver estado")]
    private static void Status()
    {
        if (!Ready(out var xr, out var manager)) return;
        var names = manager.activeLoaders.Where(x => x != null).Select(x => x.GetType().FullName).ToArray();
        EditorUtility.DisplayDialog("Gestor XR - Standalone", "Inicio XR automatico: " + (xr.InitManagerOnStart ? "SI" : "NO") + "\nLoaders: " + (names.Length == 0 ? "ninguno" : string.Join(", ", names)) + "\n\nSimulador automatico: " + (TrySimulatorSettings(out var simulator) && simulator.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue ? "SI" : "NO"), "Cerrar");
    }

    [MenuItem("Gestor XR/Abrir XR Plug-in Management")]
    private static void OpenXRSettings() => SettingsService.OpenProjectSettings("Project/XR Plug-in Management");

    [MenuItem("Gestor XR/Abrir ajustes XR Interaction Toolkit")]
    private static void OpenToolkitSettings() => SettingsService.OpenProjectSettings("Project/XR Plug-in Management/XR Interaction Toolkit");

    [MenuItem("Gestor XR/Seleccionar movimiento continuo")]
    private static void SelectMovement()
    {
        var rig = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None).SingleOrDefault();
        var provider = rig ? rig.GetComponentInChildren<ContinuousMoveProvider>() : null;
        if (provider)
        {
            Selection.activeObject = provider.gameObject;
            EditorGUIUtility.PingObject(provider);
        }
        else
            Debug.LogWarning("[Gestor XR] Abre una escena con un unico XR Origin activo.");
    }

    private static bool TrySimulatorSettings(out SerializedObject settings)
    {
        var asset = AssetDatabase.LoadMainAssetAtPath("Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset");
        settings = asset ? new SerializedObject(asset) : null;
        if (settings != null) return true;
        Debug.LogWarning("[Gestor XR] No se encontro la configuracion del simulador XRI.");
        return false;
    }

    private static void SetSimulator(SerializedObject settings, bool enabled)
    {
        if (enabled)
        {
            const string simulatorPath = "Assets/Samples/XR Interaction Toolkit/3.3.1/XR Interaction Simulator/XR Interaction Simulator.prefab";
            var prefab = settings.FindProperty("m_SimulatorPrefab");
            if (!prefab.objectReferenceValue)
            {
                var simulator = AssetDatabase.LoadAssetAtPath<GameObject>(simulatorPath);
                if (!simulator || !simulator.GetComponentInChildren<XRInteractionSimulator>(true))
                {
                    Debug.LogError("[Gestor XR] Falta el prefab XR Interaction Simulator.");
                    return;
                }
                prefab.objectReferenceValue = simulator;
            }
        }

        settings.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue = enabled;
        settings.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
        settings.ApplyModifiedProperties();
    }

    private static bool Ready(out XRGeneralSettings xr, out XRManagerSettings manager)
    {
        xr = null; manager = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Gestor XR] Cambia de modo fuera de Play.");
            return false;
        }
        xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(Target);
        manager = xr != null ? xr.Manager : null;
        if (manager != null) return true;
        Debug.LogWarning("[Gestor XR] Falta la configuracion XR para Standalone. Abre Project Settings > XR Plug-in Management y configura la pestaña Standalone. No se ha cambiado nada.");
        OpenXRSettings();
        return false;
    }

    private static bool Remove(XRManagerSettings manager, string loader)
    {
        if (!manager.activeLoaders.Any(x => x != null && x.GetType().FullName == loader)) return true;
        if (XRPackageMetadataStore.RemoveLoader(manager, loader, Target)) return true;
        Debug.LogError("[Gestor XR] No se pudo desactivar " + loader + ". Revisa XR Plug-in Management.");
        return false;
    }

    private static void Save(XRGeneralSettings xr, XRManagerSettings manager)
    {
        EditorUtility.SetDirty(xr);
        EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
    }
}
#endif
