using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Serializes navigation through the comic loading scene.</summary>
public static class SceneTransition
{
    private const string LoadingScene = "LoadingScreen";
    private static bool loadingStarted;
    public static string TargetScene { get; private set; }
    public static bool IsLoading => TargetScene != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        TargetScene = null;
        loadingStarted = false;
    }

    public static void Load(string sceneName) => TryLoad(sceneName);

    public static bool CanLoad(string sceneName)
    {
        return !IsLoading && IsValidDestination(sceneName) &&
            Application.CanStreamedLevelBeLoaded(LoadingScene);
    }

    public static bool TryLoad(string sceneName)
    {
        if (IsLoading) return false;
        if (!CanLoad(sceneName))
        {
            Debug.LogError($"SceneTransition: invalid destination or missing LoadingScreen ({sceneName}).");
            return false;
        }

        TargetScene = sceneName;
        SceneManager.sceneLoaded += OnSceneLoaded;
        try
        {
            if (SceneManager.GetActiveScene().name != LoadingScene)
                SceneManager.LoadScene(LoadingScene);
            return true;
        }
        catch (Exception error)
        {
            Reset();
            Debug.LogException(error);
            return false;
        }
    }

    internal static AsyncOperation BeginDestination(string fallback)
    {
        if (loadingStarted || SceneManager.GetActiveScene().name != LoadingScene) return null;
        if (!IsLoading && !TryLoad(fallback)) return null;
        loadingStarted = true;
        try
        {
            var operation = SceneManager.LoadSceneAsync(TargetScene);
            if (operation != null) return operation;
            Debug.LogError($"SceneTransition: unable to start loading {TargetScene}.");
        }
        catch (Exception error) { Debug.LogException(error); }

        Reset();
        return null;
    }

    private static bool IsValidDestination(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) &&
            !string.Equals(SceneName(sceneName), LoadingScene, StringComparison.OrdinalIgnoreCase) &&
            Application.CanStreamedLevelBeLoaded(sceneName);
    }

    private static string SceneName(string path) => Path.GetFileNameWithoutExtension(path);

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsLoading && string.Equals(scene.name, SceneName(TargetScene), StringComparison.OrdinalIgnoreCase))
            Reset();
    }
}