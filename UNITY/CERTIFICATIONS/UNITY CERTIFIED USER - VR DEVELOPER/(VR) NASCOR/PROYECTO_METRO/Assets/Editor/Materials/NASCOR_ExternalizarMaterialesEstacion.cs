// NASCOR VR - Externalizar materiales incrustados de los modelos de la estacion.
// Unity 6.3 LTS. Colocar este archivo en Assets/Editor.
// Genera copias .mat editables y las vincula al importador de cada modelo.
// No cambia los materiales que ya tienen una referencia externa.
// No asigna texturas por similitud de nombres ni modifica la escena directamente.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class NASCOR_ExternalizarMaterialesEstacion
{
    private const string CarpetaOrigen = "Assets/Art/Station";
    private const string CarpetaDestino = "Assets/Art/Station/Materials_Extraidos";

    [MenuItem("Herramientas/NASCOR VR/Materiales estacion/1 - Analizar sin cambios")]
    private static void Analizar()
    {
        if (!ComprobarCarpeta()) return;

        int modelos = 0;
        int pendientes = 0;
        int yaVinculados = 0;
        var informe = new System.Text.StringBuilder();

        foreach (string ruta in ObtenerRutasDeModelos())
        {
            var importer = AssetImporter.GetAtPath(ruta) as ModelImporter;
            if (importer == null) continue;
            modelos++;

            var remaps = importer.GetExternalObjectMap();
            int pendientesModelo = 0;
            foreach (Material material in MaterialesInternos(ruta))
            {
                var id = new AssetImporter.SourceAssetIdentifier(material);
                UnityEngine.Object externo;
                if (remaps.TryGetValue(id, out externo) && externo != null)
                    yaVinculados++;
                else
                {
                    pendientes++;
                    pendientesModelo++;
                }
            }

            if (pendientesModelo > 0)
                informe.AppendLine(ruta + ": " + pendientesModelo + " material(es) pendiente(s)");
        }

        Debug.Log("[NASCOR / ESTACION] ANALISIS (sin cambios)\n" +
                  "Modelos: " + modelos + "\n" +
                  "Materiales pendientes: " + pendientes + "\n" +
                  "Ya vinculados: " + yaVinculados + "\n" + informe);

        EditorUtility.DisplayDialog("NASCOR - Analisis de materiales",
            "Modelos encontrados: " + modelos + "\n" +
            "Materiales por externalizar: " + pendientes + "\n" +
            "Materiales ya vinculados: " + yaVinculados + "\n\n" +
            "Detalles en Console. No se ha modificado nada.", "Entendido");
    }

    [MenuItem("Herramientas/NASCOR VR/Materiales estacion/2 - Crear y vincular materiales editables")]
    private static void Externalizar()
    {
        if (!ComprobarCarpeta()) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("NASCOR", "Sal de Play antes de modificar materiales.", "Aceptar");
            return;
        }

        if (!EditorUtility.DisplayDialog("NASCOR - Externalizar materiales",
            "Se crearan copias .mat editables de los materiales incrustados en modelos de:\n" +
            CarpetaOrigen + "\n\nDestino:\n" + CarpetaDestino +
            "\n\nSe actualizaran las referencias de importacion de los modelos. " +
            "Haz antes una copia del proyecto o un commit de Git.\n\nContinuar?",
            "Continuar", "Cancelar")) return;

        CrearCarpeta(CarpetaDestino);

        int creados = 0;
        int omitidos = 0;
        int fallos = 0;
        int modelosModificados = 0;
        var rutas = ObtenerRutasDeModelos();
        try
        {
            for (int i = 0; i < rutas.Count; i++)
            {
                string ruta = rutas[i];
                EditorUtility.DisplayProgressBar("NASCOR - Materiales", ruta,
                    rutas.Count == 0 ? 1f : (float)i / rutas.Count);

                var importer = AssetImporter.GetAtPath(ruta) as ModelImporter;
                if (importer == null) continue;

                var materiales = MaterialesInternos(ruta);
                var remaps = importer.GetExternalObjectMap();
                bool hayCambios = false;

                // Carpeta distinta para cada archivo del modelo; evita nombres repetidos.
                string nombreModelo = LimpiarNombre(Path.GetFileNameWithoutExtension(ruta));
                string carpetaModelo = CarpetaDestino + "/" + nombreModelo;
                // Si hay dos modelos con mismo nombre, incluimos un identificador estable.
                string identificadorRuta = AssetDatabase.AssetPathToGUID(ruta);
                if (identificadorRuta.Length >= 8)
                    carpetaModelo += "_" + identificadorRuta.Substring(0, 8);

                foreach (Material material in materiales)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(material);
                    UnityEngine.Object externo;
                    if (remaps.TryGetValue(id, out externo) && externo != null)
                    {
                        omitidos++;
                        continue;
                    }

                    try
                    {
                        CrearCarpeta(carpetaModelo);
                        string nombre = LimpiarNombre(material.name);
                        string rutaMat = AssetDatabase.GenerateUniqueAssetPath(
                            carpetaModelo + "/" + nombre + ".mat");

                        // Clona el shader, las propiedades y los mapas que ya tuviera.
                        var copia = new Material(material);
                        copia.name = material.name;
                        AssetDatabase.CreateAsset(copia, rutaMat);

                        // Usa la copia en las instancias importadas de este modelo.
                        importer.AddRemap(id, copia);
                        hayCambios = true;
                        creados++;
                        Debug.Log("[NASCOR] " + material.name + " -> " + rutaMat);
                    }
                    catch (Exception ex)
                    {
                        fallos++;
                        Debug.LogError("[NASCOR] Error al externalizar " + material.name +
                                       " de " + ruta + ": " + ex.Message);
                    }
                }

                if (hayCambios)
                {
                    importer.SaveAndReimport();
                    modelosModificados++;
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        string resultado = "Materiales .mat creados: " + creados + "\n" +
                           "Materiales ya vinculados: " + omitidos + "\n" +
                           "Modelos remapeados: " + modelosModificados + "\n" +
                           "Errores: " + fallos + "\n\n" +
                           "Destino: " + CarpetaDestino;
        Debug.Log("[NASCOR / ESTACION] " + resultado);
        EditorUtility.DisplayDialog("NASCOR - Proceso terminado", resultado, "Aceptar");
    }

    private static bool ComprobarCarpeta()
    {
        if (AssetDatabase.IsValidFolder(CarpetaOrigen)) return true;
        EditorUtility.DisplayDialog("NASCOR", "No existe la carpeta: " + CarpetaOrigen,
                                    "Aceptar");
        return false;
    }

    private static List<string> ObtenerRutasDeModelos()
    {
        var rutas = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in AssetDatabase.FindAssets("", new[] { CarpetaOrigen }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(ruta) is ModelImporter)
                rutas.Add(ruta);
        }
        return new List<string>(rutas);
    }

    private static List<Material> MaterialesInternos(string ruta)
    {
        var lista = new List<Material>();
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(ruta))
        {
            Material material = asset as Material;
            if (material != null && AssetDatabase.IsSubAsset(material) &&
                AssetDatabase.GetAssetPath(material) == ruta)
                lista.Add(material);
        }
        return lista;
    }

    private static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int separador = ruta.LastIndexOf('/');
        string padre = ruta.Substring(0, separador);
        string nombre = ruta.Substring(separador + 1);
        if (!AssetDatabase.IsValidFolder(padre)) CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, nombre);
    }

    private static string LimpiarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "Material";
        foreach (char caracter in Path.GetInvalidFileNameChars())
            nombre = nombre.Replace(caracter, '_');
        return nombre.Replace('/', '_').Replace('\\', '_').Trim();
    }
}

