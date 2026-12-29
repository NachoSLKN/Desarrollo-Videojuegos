using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HitmanToolbar
{
    [MenuItem("HITMAN/Documentación/Abrir README")]
    private static void OpenReadme()
    {
        Object readme = AssetDatabase.LoadAssetAtPath<Object>(
            "Assets/README.md"
        );

        if (readme == null)
        {
            Debug.LogWarning(
                "No se ha encontrado README.md en Assets/README.md"
            );

            return;
        }

        AssetDatabase.OpenAsset(readme);
    }

    [MenuItem("HITMAN/Documentación/Abrir Design Document")]
    private static void OpenDesignDocument()
    {
        Object designDocument = AssetDatabase.LoadAssetAtPath<Object>(
            "Assets/Design.md"
        );

        if (designDocument == null)
        {
            Debug.LogWarning(
                "No se ha encontrado Design.md en Assets/Design.md"
            );

            return;
        }

        AssetDatabase.OpenAsset(designDocument);
    }

    [MenuItem("HITMAN/Selección/Seleccionar Player")]
    private static void SelectPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogWarning(
                "No se ha encontrado ningún objeto con el tag Player."
            );

            return;
        }

        Selection.activeGameObject = player;
        EditorGUIUtility.PingObject(player);
    }

    [MenuItem("HITMAN/Selección/Seleccionar Guardias")]
    private static void SelectGuards()
    {
        Guard[] guards = Object.FindObjectsByType<Guard>(
            FindObjectsSortMode.None
        );

        if (guards.Length == 0)
        {
            Debug.LogWarning(
                "No se han encontrado guardias en la escena."
            );

            return;
        }

        Object[] guardObjects = new Object[guards.Length];

        for (int i = 0; i < guards.Length; i++)
        {
            guardObjects[i] = guards[i].gameObject;
        }

        Selection.objects = guardObjects;

        Debug.Log(
            $"Guardias seleccionados: {guards.Length}"
        );
    }

    [MenuItem("HITMAN/Información/Mostrar escena actual")]
    private static void ShowCurrentScene()
    {
        Scene currentScene =
            SceneManager.GetActiveScene();

        Debug.Log(
            $"Escena actual: {currentScene.name}"
        );
    }

    [MenuItem("HITMAN/Información/Mostrar ruta del proyecto")]
    private static void ShowProjectPath()
    {
        Debug.Log(
            $"Ruta del proyecto: {Application.dataPath}"
        );
    }
}