// Crea automaticamente los recursos que QuickOutline espera cargar desde Resources/Materials.
// No sobrescribe materiales preexistentes.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class NASCOR_OutlineResourcesEditor
{
    private const string Folder = "Assets/Resources/Materials";
    private const string MaskShaderName = "NASCOR/Outline/MaskURP";
    private const string FillShaderName = "NASCOR/Outline/FillURP";

    static NASCOR_OutlineResourcesEditor()
    {
        EditorApplication.delayCall += ComprobarSinModificarExistentes;
    }

    private static void ComprobarSinModificarExistentes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        RepararMateriales();
    }

    [MenuItem("Herramientas/NASCOR VR/Reparar materiales Outline")]
    public static void RepararMateriales()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Resources", "Materials");

        CrearSiFalta(Folder + "/OutlineMask.mat", MaskShaderName);
        CrearSiFalta(Folder + "/OutlineFill.mat", FillShaderName);
        AssetDatabase.SaveAssets();
    }

    private static void CrearSiFalta(string path, string shaderName)
    {
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existente != null)
        {
            if (existente.shader == null || existente.shader.name != shaderName)
                Debug.LogWarning("[NASCOR Outline] Ya existe '" + path +
                                 "' con otro shader. No se ha sobrescrito; revisalo si el contorno se ve rosa.");
            return;
        }

        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError("[NASCOR Outline] Falta importar shader: " + shaderName +
                           ". Asegurate de copiar toda la carpeta NASCOR_Outline/Shaders.");
            return;
        }
        AssetDatabase.CreateAsset(new Material(shader), path);
        Debug.Log("[NASCOR Outline] Material creado: " + path);
    }
}
#endif
