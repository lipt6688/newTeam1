using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vampire
{
    /// <summary>
    /// Game Over Restart: tear down persistent UI (runtime HUD canvas, shop), clear UIManager singleton, then reload the scene.
    /// </summary>
    public static class RestartSceneLoader
    {
        /// <summary>
        /// WeaponShopCanvas is DontDestroyOnLoad; the fullscreen shop dim (alpha ~0.78) survives LoadScene and draws above the world and HUD — looks like a blue/dim void with no text.
        /// </summary>
        public static void TeardownPersistentFullscreenUi()
        {
            GameObject shopCanvas = GameObject.Find("WeaponShopCanvas");
            if (shopCanvas != null)
                Object.Destroy(shopCanvas);

            // GameplayHintOverlay is DontDestroyOnLoad; its fullscreen dim panel (sorting ~8000) survives LoadScene
            // and can sit above RuntimeHud (~5000) + world — looks like a blue/dark void with no usable HUD.
            GameObject hint = GameObject.Find("GameplayHintOverlay");
            if (hint != null)
                Object.Destroy(hint);
        }

        public static void RequestRestart()
        {
            GameObject host = new GameObject("RestartSceneLoader");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<RestartSceneRunner>();
        }
    }

    internal sealed class RestartSceneRunner : MonoBehaviour
    {
        private void Awake()
        {
            StartCoroutine(RestartRoutine());
        }

        private IEnumerator RestartRoutine()
        {
            // Capture while the gameplay scene is still the active scene (before LoadScene tears it down).
            Scene reloadTarget = SceneManager.GetActiveScene();
            int reloadBuildIndex = reloadTarget.buildIndex;
            string reloadScenePath = reloadTarget.path;

            Time.timeScale = 1f;
            WorldLevelRuntime.Reset();
            DropCounterBoard.ResetSessionCounters();
            GamePause.ResetAfterRestart();

            UIManager ui = UIManager.instance;
            if (ui != null)
            {
                ui.ResetRuntimeState();
                // Must run while RuntimeHud still exists: EnsureGameOverBackdrop only parents to RuntimeHud (never random Canvas like WeaponShop).
                ui.HideGameOverUiImmediate();
                // Destroy() is deferred — clear singleton before load so Awake order cannot see a stale reference.
                ui.UnregisterSingletonBeforeDestroy();
            }

            RestartSceneLoader.TeardownPersistentFullscreenUi();

            if (ui != null)
                Destroy(ui.gameObject);

            GameObject runtimeHud = GameObject.Find("RuntimeHudOverlayCanvas");
            if (runtimeHud != null)
                Destroy(runtimeHud);

            GameObject coinSys = GameObject.Find("CoinSystems");
            if (coinSys != null)
                Destroy(coinSys);

            yield return null;

            // Drop scene-bound singletons before unload so new scene Awakes never see stale references
            // (deterministic fix when "Enter Play Mode" skips domain reload, or destroy order is odd).
            LevelManager.PrepareForSceneReload();
            CameraController.PrepareForSceneReload();

            SceneManager.sceneLoaded += OnPostRestartSceneLoaded;
            LoadRestartTargetScene(reloadScenePath, reloadBuildIndex);
        }

        /// <summary>
        /// Reload gameplay. Never trust <see cref="Scene.buildIndex"/> from <see cref="SceneManager.GetActiveScene"/> alone:
        /// multi-scene Build Settings can put an empty/bootstrap scene at index 0 and gameplay at 1 — using the wrong
        /// index reloads a camera-only scene (stable blue void + missing LevelManager/Player).
        /// This project’s play scene is <c>Assets/Scenes/00_Main.unity</c>; load it whenever it is in the build.
        /// </summary>
        private static void LoadRestartTargetScene(string scenePath, int buildIndex)
        {
            const string gameplayScenePath = "Assets/Scenes/00_Main.unity";
            int inBuildCount = SceneManager.sceneCountInBuildSettings;
            if (inBuildCount <= 0)
            {
                Debug.LogError("[SKV.Restart] No scenes in Build Settings; cannot restart.");
                return;
            }

            if (SceneUtility.GetBuildIndexByScenePath(gameplayScenePath) >= 0)
            {
                SceneManager.LoadScene(gameplayScenePath, LoadSceneMode.Single);
                return;
            }

            if (!string.IsNullOrEmpty(scenePath) && SceneUtility.GetBuildIndexByScenePath(scenePath) >= 0)
            {
                SceneManager.LoadScene(scenePath, LoadSceneMode.Single);
                return;
            }

            if (buildIndex >= 0 && buildIndex < inBuildCount)
            {
                SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
                return;
            }

            string firstPath = SceneUtility.GetScenePathByBuildIndex(0);
            if (!string.IsNullOrEmpty(firstPath))
            {
                Debug.LogWarning($"[SKV.Restart] No gameplay path match; loading first build scene: {firstPath}");
                SceneManager.LoadScene(firstPath, LoadSceneMode.Single);
                return;
            }

            SceneManager.LoadScene(0, LoadSceneMode.Single);
        }

        private void OnPostRestartSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnPostRestartSceneLoaded;

            GameObject fix = new GameObject("RestartPostLoadFixup");
            fix.AddComponent<RestartPostLoadFixup>();

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Runs in the newly loaded scene: wait for LevelManager/InfiniteBackground init, then snap camera and force chunk fill.
    /// </summary>
    internal sealed class RestartPostLoadFixup : MonoBehaviour
    {
        private IEnumerator Start()
        {
            // Game Over leaves timeScale at 0; RestartRoutine sets 1 before LoadScene, but be defensive.
            Time.timeScale = 1f;

            // Let Awake/Start on the new scene finish so LevelManager / Player exist before we poll.
            yield return null;
            yield return new WaitForEndOfFrame();

            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline)
            {
                LevelManager lm = ResolveLevelManagerForFixup();
                if (lm != null && lm.IsLevelReady)
                    break;
                yield return null;
            }

            Time.timeScale = 1f;

            // Walk scene roots: FindObjectOfType can miss objects when DDOL + active scene mix or tooling changes active scene.
            LevelManager manager = ResolveLevelManagerForFixup();
            if (manager != null)
            {
                if (!manager.IsLevelReady)
                    Debug.LogWarning("[SKV.Restart] LevelManager present but IsLevelReady=false — Recover may no-op.");
                manager.RecoverWorldRenderingAfterRestart();
                yield return null;
                manager.RecoverWorldRenderingAfterRestart();
            }
            else
            {
                GameObject playerGo = FindPlayerRootForFixup();
                if (playerGo == null)
                    Debug.LogWarning("[SKV.Restart] No LevelManager and no Player — camera/tile resync skipped.");
                else
                {
                    CameraController.SnapToTargetGlobal();
                    InfiniteBackground ib = Object.FindObjectOfType<InfiniteBackground>();
                    if (ib != null)
                        ib.ResyncAllChunksAroundPlayer(playerGo.transform);
                    yield return null;
                    CameraController.SnapToTargetGlobal();
                    ib = Object.FindObjectOfType<InfiniteBackground>();
                    if (ib != null)
                        ib.ResyncAllChunksAroundPlayer(playerGo.transform);
                }
            }

            Destroy(gameObject);
        }

        private static LevelManager ResolveLevelManagerForFixup()
        {
            if (LevelManager.Instance != null)
                return LevelManager.Instance;

            Scene active = SceneManager.GetActiveScene();
            LevelManager lm = FindFirstComponentInSceneRoots<LevelManager>(active, true);
            if (lm != null)
                return lm;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || s == active)
                    continue;
                lm = FindFirstComponentInSceneRoots<LevelManager>(s, true);
                if (lm != null)
                    return lm;
            }

            return Object.FindObjectOfType<LevelManager>(true);
        }

        private static GameObject FindPlayerRootForFixup()
        {
            GameObject go = FindPlayerRootIncludingInactive();
            if (go != null)
                return go;

            Scene active = SceneManager.GetActiveScene();
            go = FindTaggedPlayerInScene(active);
            if (go != null)
                return go;

            PlayerHealth ph = FindFirstComponentInSceneRoots<PlayerHealth>(active, true);
            if (ph != null)
                return ph.gameObject;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || s == active)
                    continue;
                go = FindTaggedPlayerInScene(s);
                if (go != null)
                    return go;
                ph = FindFirstComponentInSceneRoots<PlayerHealth>(s, true);
                if (ph != null)
                    return ph.gameObject;
            }

            return null;
        }

        private static T FindFirstComponentInSceneRoots<T>(Scene scene, bool includeInactive) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null)
                    continue;
                T found = includeInactive ? roots[i].GetComponentInChildren<T>(true) : roots[i].GetComponentInChildren<T>();
                if (found != null)
                    return found;
            }

            return null;
        }

        private static GameObject FindTaggedPlayerInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null)
                    continue;
                if (root.CompareTag("Player"))
                    return root;
                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] != null && children[i].CompareTag("Player"))
                        return children[i].gameObject;
                }
            }

            return null;
        }

        /// <summary>Tag search misses inactive roots; death flow may disable the Player object before reload.</summary>
        private static GameObject FindPlayerRootIncludingInactive()
        {
            GameObject active = GameObject.FindGameObjectWithTag("Player");
            if (active != null)
                return active;
            PlayerHealth ph = Object.FindObjectOfType<PlayerHealth>(true);
            if (ph != null)
                return ph.gameObject;
            PlayerMovement pm = Object.FindObjectOfType<PlayerMovement>(true);
            if (pm != null)
                return pm.gameObject;
            Character ch = Object.FindObjectOfType<Character>(true);
            return ch != null ? ch.gameObject : null;
        }
    }
}
