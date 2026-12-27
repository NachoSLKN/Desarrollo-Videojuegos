// NASCOR - Asignador de texturas a materiales
// Compatible con Unity 2021 LTS y Unity 6. Herramienta solo de Editor.
// Uso: Herramientas > NASCOR VR > Asignador de texturas.
// NO crea materiales ni cambia shaders. Busca coincidencias de nombres.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class NASCOR_AsignadorTexturas : EditorWindow
{
    private enum Tipo { Albedo, Normal, Metalico, Oclusion, Emision, Ignorar }

    private class Entrada
    {
        public Texture2D textura;
        public string ruta;
        public string clave;
        public Tipo tipo;
    }

    private class Cambio
    {
        public Material material;
        public string propiedad;
        public Entrada entrada;
    }

    private readonly List<Cambio> cambios = new List<Cambio>();
    private string carpeta = "Assets";
    private bool soloHuecos = true;
    private bool incluirMetalico = false;
    private bool importarNormales = true;
    private string informe = "Pulsa 'Analizar' para buscar coincidencias sin modificar los archivos.";
    private Vector2 scroll;
    private int numMateriales;
    private int numTexturas;
    private int ambiguos;

    [MenuItem("Herramientas/NASCOR VR/Asignador de texturas")]
    private static void Abrir()
    {
        GetWindow<NASCOR_AsignadorTexturas>("NASCOR - Texturas");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("ASIGNADOR AUTOMATICO DE TEXTURAS", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Busca texturas cuyos nombres coincidan con los materiales. " +
            "Muestra una vista previa antes de aplicar nada. Por seguridad, NO asigna " +
            "Roughness ni mapas empaquetados (ORM/MaskMap) automaticamente.",
            MessageType.Info);

        EditorGUILayout.LabelField("Carpeta que se va a analizar:", carpeta);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Buscar en todo Assets")) { carpeta = "Assets"; LimpiarAnalisis(); }
        if (GUILayout.Button("Usar carpeta seleccionada"))
        {
            string ruta = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (File.Exists(ruta)) ruta = Path.GetDirectoryName(ruta).Replace('\\', '/');
            if (!string.IsNullOrEmpty(ruta) && AssetDatabase.IsValidFolder(ruta))
            {
                carpeta = ruta;
                LimpiarAnalisis();
            }
            else EditorUtility.DisplayDialog("NASCOR", "Selecciona una carpeta en el panel Project.", "Aceptar");
        }
        EditorGUILayout.EndHorizontal();

        soloHuecos = EditorGUILayout.ToggleLeft("Solo rellenar huecos (recomendado)", soloHuecos);
        incluirMetalico = EditorGUILayout.ToggleLeft("Incluir mapas Metallic (opcional)", incluirMetalico);
        importarNormales = EditorGUILayout.ToggleLeft("Importar mapas Normal como Normal Map", importarNormales);

        EditorGUILayout.Space();
        if (GUILayout.Button("1. ANALIZAR (no cambia nada)", GUILayout.Height(30))) Analizar();

        using (new EditorGUI.DisabledScope(cambios.Count == 0))
        {
            if (GUILayout.Button("2. APLICAR " + cambios.Count + " ASIGNACIONES", GUILayout.Height(30))) Aplicar();
        }

        EditorGUILayout.LabelField(
            "Materiales: " + numMateriales + " | Texturas: " + numTexturas +
            " | Asignaciones: " + cambios.Count + " | Ambiguedades: " + ambiguos);
        EditorGUILayout.Space();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(informe, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private void LimpiarAnalisis()
    {
        cambios.Clear();
        informe = "Seleccion modificada. Pulsa Analizar de nuevo.";
        numMateriales = numTexturas = ambiguos = 0;
    }

    private static string Tokenizar(string nombre)
    {
        // Divide nombres PascalCase: WoodBaseColor -> Wood_Base_Color
        string s = Regex.Replace(nombre, @"([a-z0-9])([A-Z])", "$1_$2");
        s = s.ToLowerInvariant();
        s = Regex.Replace(s, @"\s*\((instance|clone)\)", "");
        s = Regex.Replace(s, @"[^a-z0-9]+", "_").Trim('_');
        return Regex.Replace(s, @"_+", "_");
    }

    private static string ClaveMaterial(string nombre)
    {
        string s = Tokenizar(nombre);
        s = Regex.Replace(s, @"^(mat|material|mtl|mi|m)_", "");
        s = Regex.Replace(s, @"_(mat|material|mtl)$", "");
        s = s.Replace("_", "");
        return s;
    }

    private static readonly KeyValuePair<string, Tipo>[] Sufijos =
    {
        new KeyValuePair<string, Tipo>("metallic_roughness", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("ambient_occlusion", Tipo.Oclusion),
        new KeyValuePair<string, Tipo>("base_color", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("normal_map", Tipo.Normal),
        new KeyValuePair<string, Tipo>("normal_gl", Tipo.Normal),
        new KeyValuePair<string, Tipo>("normal_dx", Tipo.Normal),
        new KeyValuePair<string, Tipo>("metalness", Tipo.Metalico),
        new KeyValuePair<string, Tipo>("roughness", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("smoothness", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("emissive", Tipo.Emision),
        new KeyValuePair<string, Tipo>("emission", Tipo.Emision),
        new KeyValuePair<string, Tipo>("occlusion", Tipo.Oclusion),
        new KeyValuePair<string, Tipo>("basecolor", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("diffuse", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("albedo", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("normal", Tipo.Normal),
        new KeyValuePair<string, Tipo>("metallic", Tipo.Metalico),
        new KeyValuePair<string, Tipo>("rough", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("color", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("maskmap", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("mask", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("orm", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("arm", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("rma", Tipo.Ignorar),
        new KeyValuePair<string, Tipo>("nrm", Tipo.Normal),
        new KeyValuePair<string, Tipo>("nor", Tipo.Normal),
        new KeyValuePair<string, Tipo>("metal", Tipo.Metalico),
        new KeyValuePair<string, Tipo>("emit", Tipo.Emision),
        new KeyValuePair<string, Tipo>("ao", Tipo.Oclusion),
        new KeyValuePair<string, Tipo>("col", Tipo.Albedo),
        new KeyValuePair<string, Tipo>("diff", Tipo.Albedo),
    };

    private static Entrada LeerTextura(Texture2D t, string ruta)
    {
        string nombre = Tokenizar(t.name);
        Tipo tipo = Tipo.Albedo;
        string baseNombre = nombre;
        // Si nombre coincide exactamente, se asume textura de color.
        foreach (var sufijo in Sufijos)
        {
            if (!nombre.EndsWith("_" + sufijo.Key, StringComparison.Ordinal)) continue;
            baseNombre = nombre.Substring(0, nombre.Length - sufijo.Key.Length - 1);
            tipo = sufijo.Value;
            break;
        }
        // Nombres que no indican una superficie identificable no son fiables.
        if (string.IsNullOrEmpty(baseNombre)) return null;
        return new Entrada {
            textura = t,
            ruta = ruta,
            clave = baseNombre.Replace("_", ""),
            tipo = tipo
        };
    }

    private static string Propiedad(Material material, Tipo tipo)
    {
        // Orden: URP, HDRP, Standard/Legacy.
        string[] nombres;
        switch (tipo)
        {
            case Tipo.Albedo: nombres = new[] { "_BaseMap", "_BaseColorMap", "_MainTex" }; break;
            case Tipo.Normal: nombres = new[] { "_BumpMap", "_NormalMap" }; break;
            case Tipo.Metalico: nombres = new[] { "_MetallicGlossMap" }; break;
            case Tipo.Oclusion: nombres = new[] { "_OcclusionMap" }; break;
            case Tipo.Emision: nombres = new[] { "_EmissionMap", "_EmissiveColorMap" }; break;
            default: return null;
        }
        foreach (string n in nombres) if (material.HasProperty(n)) return n;
        return null;
    }

    private void Analizar()
    {
        cambios.Clear(); ambiguos = 0;
        var texPorClave = new Dictionary<string, List<Entrada>>();
        var salida = new StringBuilder();
        string[] guidsTexturas = AssetDatabase.FindAssets("t:Texture2D", new[] { carpeta });
        string[] guidsMateriales = AssetDatabase.FindAssets("t:Material", new[] { carpeta });
        numTexturas = guidsTexturas.Length;
        numMateriales = guidsMateriales.Length;

        foreach (string guid in guidsTexturas)
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            if (!tex) continue;
            Entrada e = LeerTextura(tex, ruta);
            if (e == null || e.tipo == Tipo.Ignorar) continue;
            string clave = e.clave + "|" + e.tipo;
            if (!texPorClave.ContainsKey(clave)) texPorClave.Add(clave, new List<Entrada>());
            texPorClave[clave].Add(e);
        }

        Tipo[] orden = { Tipo.Albedo, Tipo.Normal, Tipo.Oclusion, Tipo.Emision, Tipo.Metalico };
        int sinCoincidencia = 0;
        foreach (string guid in guidsMateriales)
        {
            string rutaMat = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (!m || AssetDatabase.IsSubAsset(m)) continue; // Materiales incrustados en modelos: extraer primero.
            string claveMat = ClaveMaterial(m.name);
            if (claveMat.Length < 2 || claveMat == "default" || claveMat == "material") continue;
            int coincidencias = 0;
            foreach (Tipo tipo in orden)
            {
                if (tipo == Tipo.Metalico && !incluirMetalico) continue;
                string propiedad = Propiedad(m, tipo);
                if (propiedad == null) continue;
                if (soloHuecos && m.GetTexture(propiedad) != null) continue;
                List<Entrada> encontrados;
                if (!texPorClave.TryGetValue(claveMat + "|" + tipo, out encontrados)) continue;
                if (encontrados.Count != 1)
                {
                    ambiguos++;
                    salida.AppendLine("AMBIGUO: " + m.name + " / " + tipo + " (" + encontrados.Count + " texturas). No se asigna.");
                    continue;
                }
                cambios.Add(new Cambio { material = m, propiedad = propiedad, entrada = encontrados[0] });
                coincidencias++;
                salida.AppendLine("[PREVISTA] " + m.name + " -> " + propiedad + " <- " + encontrados[0].ruta);
            }
            if (coincidencias == 0) sinCoincidencia++;
        }
        salida.AppendLine();
        salida.AppendLine("Resumen: " + cambios.Count + " asignaciones posibles. " + ambiguos + " ambiguas. " + sinCoincidencia + " materiales sin cambios propuestos.");
        salida.AppendLine("IMPORTANTE: los mapas Roughness y ORM/MaskMap se dejan sin tocar porque requieren conversion o empaquetado.");
        informe = salida.ToString();
        Debug.Log("[NASCOR] Analisis finalizado. Asignaciones: " + cambios.Count);
        Repaint();
    }

    private void Aplicar()
    {
        if (!EditorUtility.DisplayDialog("NASCOR VR - Confirmacion",
            "Se van a modificar " + cambios.Count + " propiedades de materiales. " +
            "Puedes deshacer los cambios en materiales con Ctrl+Z. " +
            "Si activaste importar normales, tambien cambiaran ajustes de importacion de esas texturas.",
            "Aplicar", "Cancelar")) return;

        int aplicados = 0;
        int omitidos = 0;
        foreach (Cambio c in cambios)
        {
            if (!c.material || !c.material.HasProperty(c.propiedad)) { omitidos++; continue; }
            if (soloHuecos && c.material.GetTexture(c.propiedad) != null) { omitidos++; continue; }

            if (c.entrada.tipo == Tipo.Normal && importarNormales)
            {
                var importer = AssetImporter.GetAtPath(c.entrada.ruta) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(c.entrada.ruta);
            if (!tex) { omitidos++; continue; }
            Undo.RecordObject(c.material, "NASCOR - Asignar texturas");
            c.material.SetTexture(c.propiedad, tex);
            if (c.entrada.tipo == Tipo.Normal) c.material.EnableKeyword("_NORMALMAP");
            if (c.entrada.tipo == Tipo.Metalico)
            {
                c.material.EnableKeyword("_METALLICGLOSSMAP");
                c.material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (c.entrada.tipo == Tipo.Emision)
            {
                c.material.EnableKeyword("_EMISSION");
                if (c.material.HasProperty("_EmissionColor") && c.material.GetColor("_EmissionColor").maxColorComponent == 0f)
                    c.material.SetColor("_EmissionColor", Color.white);
            }
            EditorUtility.SetDirty(c.material);
            aplicados++;
        }
        AssetDatabase.SaveAssets();
        cambios.Clear();
        informe = "APLICADAS: " + aplicados + " propiedades. OMITIDAS: " + omitidos + ".\n" +
                  "Revisa la escena. Si sigue gris, puede faltar una textura, el material estar incrustado en FBX, " +
                  "o el shader/pipeline ser incompatible.";
        Debug.Log("[NASCOR] Asignaciones aplicadas: " + aplicados + ". Omitidas: " + omitidos);
        EditorUtility.DisplayDialog("NASCOR VR", "Asignaciones aplicadas: " + aplicados + ".\nOmitidas: " + omitidos, "Aceptar");
    }
}
