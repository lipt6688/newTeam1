#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vampire;

/// <summary>Automation hooks for MCP / manual repro of Game Over → Restart.</summary>
public static class SKVPlayModeTools
{
    private const string MenuRoot = "Tools/SKV/";

    [MenuItem(MenuRoot + "Request Restart (Play Mode) _F12", priority = 0)]
    public static void RequestRestartFromMenu()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[SKV] Enter Play Mode first, then use " + MenuRoot + "Request Restart.");
            return;
        }

        RestartSceneLoader.RequestRestart();
        Debug.Log("[SKV] RestartSceneLoader.RequestRestart() invoked.");
    }

    [MenuItem(MenuRoot + "Request Restart (Play Mode) _F12", true)]
    public static bool RequestRestartFromMenuValidate()
    {
        return Application.isPlaying;
    }

    /// <summary>Editor-only sanity check (no Play): restart code expects 00_Main to be in Build Settings.</summary>
    [MenuItem(MenuRoot + "Validate 00_Main in Build Settings (no Play)", priority = 10)]
    public static void ValidateMainSceneInBuild()
    {
        const string path = "Assets/Scenes/00_Main.unity";
        int idx = SceneUtility.GetBuildIndexByScenePath(path);
        if (idx < 0)
        {
            Debug.LogError("[SKV] Add " + path + " to File → Build Settings so Game Over → Restart can load it.");
            return;
        }

        Debug.Log($"[SKV] OK: {path} is in build at index {idx}. sceneCountInBuildSettings={SceneManager.sceneCountInBuildSettings}");
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            Debug.Log($"  [{i}] {SceneUtility.GetScenePathByBuildIndex(i)}");
    }
}
#endif
