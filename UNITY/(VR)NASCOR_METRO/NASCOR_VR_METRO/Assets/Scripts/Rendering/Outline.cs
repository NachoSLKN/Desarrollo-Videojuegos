// QuickOutline de Chris Nolet (2018). Adaptacion de manejo de recursos y URP para NASCOR VR.
// Conserva el nombre de clase, el enum Mode y los campos serializados del componente original.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class Outline : MonoBehaviour
{
    private static readonly HashSet<Mesh> registeredMeshes = new HashSet<Mesh>();

    public enum Mode
    {
        OutlineAll,
        OutlineVisible,
        OutlineHidden,
        OutlineAndSilhouette,
        SilhouetteOnly
    }

    public Mode OutlineMode
    {
        get => outlineMode;
        set { outlineMode = value; needsUpdate = true; }
    }

    public Color OutlineColor
    {
        get => outlineColor;
        set { outlineColor = value; needsUpdate = true; }
    }

    public float OutlineWidth
    {
        get => outlineWidth;
        set { outlineWidth = value; needsUpdate = true; }
    }

    [Serializable]
    private class ListVector3 { public List<Vector3> data; }

    [SerializeField] private Mode outlineMode;
    [SerializeField] private Color outlineColor = Color.white;
    [SerializeField, Range(0f, 10f)] private float outlineWidth = 2f;

    [Header("Optional")]
    [SerializeField, Tooltip("Precompute enabled: precomputes normals in editor. Otherwise computed at runtime, if the imported mesh is readable.")]
    private bool precomputeOutline;
    [SerializeField, HideInInspector] private List<Mesh> bakeKeys = new List<Mesh>();
    [SerializeField, HideInInspector] private List<ListVector3> bakeValues = new List<ListVector3>();

    private Renderer[] renderers;
    private Material outlineMaskMaterial;
    private Material outlineFillMaterial;
    private bool needsUpdate;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMeshCache() { registeredMeshes.Clear(); }

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();

        Material maskAsset = Resources.Load<Material>("Materials/OutlineMask");
        Material fillAsset = Resources.Load<Material>("Materials/OutlineFill");

        // Permite funcionar incluso antes de que se creen los assets .mat,
        // siempre que los shaders incluidos en este paquete esten importados.
        if (maskAsset != null)
            outlineMaskMaterial = new Material(maskAsset);
        else
        {
            Shader maskShader = Shader.Find("NASCOR/Outline/MaskURP");
            if (maskShader != null) outlineMaskMaterial = new Material(maskShader);
        }

        if (fillAsset != null)
            outlineFillMaterial = new Material(fillAsset);
        else
        {
            Shader fillShader = Shader.Find("NASCOR/Outline/FillURP");
            if (fillShader != null) outlineFillMaterial = new Material(fillShader);
        }

        if (outlineMaskMaterial == null || outlineFillMaterial == null)
        {
            Debug.LogError("[NASCOR Outline] Faltan los shaders o los materiales de Outline. " +
                           "Importa el paquete completo y usa Herramientas > NASCOR VR > Reparar materiales Outline.", this);
            ReleaseMaterials();
            enabled = false; // Evita fallar en OnEnable, Update y OnDisable.
            return;
        }

        outlineMaskMaterial.name = "OutlineMask (Instance)";
        outlineFillMaterial.name = "OutlineFill (Instance)";
        outlineMaskMaterial.hideFlags = HideFlags.DontSave;
        outlineFillMaterial.hideFlags = HideFlags.DontSave;

        LoadSmoothNormals();
        initialized = true;
        needsUpdate = true;
    }

    private void OnEnable()
    {
        if (!initialized || renderers == null || outlineMaskMaterial == null || outlineFillMaterial == null)
            return;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            var mats = r.sharedMaterials.ToList();
            if (!mats.Contains(outlineMaskMaterial)) mats.Add(outlineMaskMaterial);
            if (!mats.Contains(outlineFillMaterial)) mats.Add(outlineFillMaterial);
            r.materials = mats.ToArray();
        }
    }

    private void OnValidate()
    {
        needsUpdate = true;
        if (bakeKeys == null) bakeKeys = new List<Mesh>();
        if (bakeValues == null) bakeValues = new List<ListVector3>();
        if ((!precomputeOutline && bakeKeys.Count != 0) || bakeKeys.Count != bakeValues.Count)
        {
            bakeKeys.Clear();
            bakeValues.Clear();
        }
        if (precomputeOutline && bakeKeys.Count == 0) Bake();
    }

    private void Update()
    {
        if (!initialized || !needsUpdate) return;
        needsUpdate = false;
        UpdateMaterialProperties();
    }

    private void OnDisable()
    {
        if (!initialized || renderers == null) return;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            var mats = r.sharedMaterials.ToList();
            mats.Remove(outlineMaskMaterial);
            mats.Remove(outlineFillMaterial);
            r.materials = mats.ToArray();
        }
    }

    private void OnDestroy() { ReleaseMaterials(); }

    private void ReleaseMaterials()
    {
        if (outlineMaskMaterial != null) Destroy(outlineMaskMaterial);
        if (outlineFillMaterial != null) Destroy(outlineFillMaterial);
        outlineMaskMaterial = null;
        outlineFillMaterial = null;
    }

    private void Bake()
    {
        HashSet<Mesh> baked = new HashSet<Mesh>();
        foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = f.sharedMesh;
            if (mesh == null || !mesh.isReadable || !baked.Add(mesh)) continue;
            bakeKeys.Add(mesh);
            bakeValues.Add(new ListVector3 { data = SmoothNormals(mesh) });
        }
    }

    private void LoadSmoothNormals()
    {
        foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = f.sharedMesh;
            if (mesh == null || !registeredMeshes.Add(mesh)) continue;
            if (!mesh.isReadable)
            {
                Debug.LogWarning($"[NASCOR Outline] La malla '{mesh.name}' no permite lectura. " +
                                 "Usare sus normales originales (activa Read/Write en el importador para esquinas mas suaves).", f);
                continue;
            }
            int index = bakeKeys.IndexOf(mesh);
            List<Vector3> smooth = (index >= 0 && index < bakeValues.Count && bakeValues[index] != null)
                ? bakeValues[index].data : SmoothNormals(mesh);
            mesh.SetUVs(3, smooth); // UV4 / TEXCOORD3: normales suavizadas, como QuickOutline.
            Renderer r = f.GetComponent<Renderer>();
            if (r != null) CombineSubmeshes(mesh, r.sharedMaterials);
        }

        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh mesh = r.sharedMesh;
            if (mesh == null || !registeredMeshes.Add(mesh)) continue;
            if (!mesh.isReadable) continue;
            mesh.uv4 = new Vector2[mesh.vertexCount];
            CombineSubmeshes(mesh, r.sharedMaterials);
        }
    }

    private static List<Vector3> SmoothNormals(Mesh mesh)
    {
        var groups = mesh.vertices
            .Select((vertex, index) => new KeyValuePair<Vector3, int>(vertex, index))
            .GroupBy(x => x.Key);
        var result = new List<Vector3>(mesh.normals);
        foreach (var group in groups)
        {
            if (group.Count() == 1) continue;
            Vector3 average = Vector3.zero;
            foreach (var pair in group) average += result[pair.Value];
            average.Normalize();
            foreach (var pair in group) result[pair.Value] = average;
        }
        return result;
    }

    private static void CombineSubmeshes(Mesh mesh, Material[] materials)
    {
        if (mesh == null || !mesh.isReadable || mesh.subMeshCount == 1 || mesh.subMeshCount > materials.Length)
            return;
        mesh.subMeshCount++;
        mesh.SetTriangles(mesh.triangles, mesh.subMeshCount - 1);
    }

    private void UpdateMaterialProperties()
    {
        if (outlineFillMaterial == null || outlineMaskMaterial == null) return;
        outlineFillMaterial.SetColor("_OutlineColor", outlineColor);
        switch (outlineMode)
        {
            case Mode.OutlineAll:
                outlineMaskMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                outlineFillMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                break;
            case Mode.OutlineVisible:
                outlineMaskMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                outlineFillMaterial.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                break;
            case Mode.OutlineHidden:
                outlineMaskMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                outlineFillMaterial.SetFloat("_ZTest", (float)CompareFunction.Greater);
                outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                break;
            case Mode.OutlineAndSilhouette:
                outlineMaskMaterial.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                outlineFillMaterial.SetFloat("_ZTest", (float)CompareFunction.Always);
                outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                break;
            case Mode.SilhouetteOnly:
                outlineMaskMaterial.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                outlineFillMaterial.SetFloat("_ZTest", (float)CompareFunction.Greater);
                outlineFillMaterial.SetFloat("_OutlineWidth", 0f);
                break;
        }
    }
}
