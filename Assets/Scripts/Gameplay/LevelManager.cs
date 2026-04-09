using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vampire
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [SerializeField] private LevelBlueprint levelBlueprint;
        [SerializeField] private Character playerCharacter;
        [SerializeField] private EntityManager entityManager;
        [SerializeField] private AbilityManager abilityManager;
        [SerializeField] private AbilitySelectionDialog abilitySelectionDialog;
        [SerializeField] private InfiniteBackground infiniteBackground;
        [SerializeField] private WorldMapCoordinator worldMapCoordinator;
        [SerializeField] private WorldMapConfig worldMapConfig;
        [SerializeField] private Inventory inventory;
        [SerializeField] private StatsManager statsManager;
        [SerializeField] private GameOverDialog gameOverDialog;
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private bool requireThemeSelectionBeforeStart = false;
        [SerializeField] private bool randomizeStartupTerrain = true;
        [Header("Startup Boss")]
        [SerializeField] private BossMonsterBlueprint startupFireBossBlueprint;
        [SerializeField] private BossMonsterBlueprint startupGrassBossBlueprint;
        [SerializeField] private BossMonsterBlueprint startupIceBossBlueprint;
        [Header("Combat Tuning")]
        [SerializeField, Range(1f, 4f)] private float regularMonsterHpScale = 1.08f;
        [SerializeField] private float regularMonsterMinHp = 16f;
        [SerializeField, Range(1f, 5f)] private float bossMonsterHpScale = 1f;
        [SerializeField] private float bossMonsterMinHp = 180f;
        [SerializeField, Min(0.1f)] private float minRegularMonsterSpawnRate = 0.55f;
        [SerializeField, Min(1f)] private float bossUiProximityRadius = 20f;
        [SerializeField, Min(0f)] private float kingCityEntryDetectionPadding = 1.5f;
        private float levelTime = 0;
        private float timeSinceLastMonsterSpawned;
        private float timeSinceLastChestSpawned;
        private bool miniBossSpawned = false;
        private bool finalBossSpawned = false;
        private bool startupFireBossSpawned = false;
        private bool startupGrassBossSpawned = false;
        private bool startupIceBossSpawned = false;
        private float currentCityBossRetryTimer = 0f;
        private bool playerInAnyKingCity;
        private MonsterWorldKind? playerKingCityWorld;
        private readonly HashSet<MonsterWorldKind> bossWorldLevelLockedWorlds = new HashSet<MonsterWorldKind>();
        private BossMonster startupFireBossMonster;
        private BossMonster startupGrassBossMonster;
        private BossMonster startupIceBossMonster;
        private bool isInitialized;
        private bool waitingForThemeSelection;
        private bool settlementShown;
        private int startupSpawnNonce;
        private int startupThemeIndex;
        private int runtimeWorldSeed;
        private readonly List<(int poolIndex, int blueprintIndex)> regularMonsterSpawnCandidates = new List<(int poolIndex, int blueprintIndex)>();
        private readonly List<(int poolIndex, int blueprintIndex)> rangedAllWorldsScratch = new List<(int poolIndex, int blueprintIndex)>();

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }
            else
            {
                // Destroy() is end-of-frame: another LevelManager may still "own" Instance this frame,
                // so the new component self-destructs and both can be gone → restart sees no LevelManager (blue void).
                DestroyImmediate(this);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Call immediately before <see cref="SceneManager.LoadScene"/> in full scene reload paths.
        /// Clears stale static Instance (e.g. Enter Play Mode without domain reload, or odd destroy order)
        /// so the newly loaded scene's LevelManager Awake always wins.
        /// </summary>
        public static void PrepareForSceneReload()
        {
            Instance = null;
        }

        private void ResetRuntimeSessionState()
        {
            levelTime = 0f;
            timeSinceLastMonsterSpawned = 0f;
            timeSinceLastChestSpawned = 0f;

            miniBossSpawned = false;
            finalBossSpawned = false;
            startupFireBossSpawned = false;
            startupGrassBossSpawned = false;
            startupIceBossSpawned = false;

            currentCityBossRetryTimer = 0f;
            playerInAnyKingCity = false;
            playerKingCityWorld = null;

            startupFireBossMonster = null;
            startupGrassBossMonster = null;
            startupIceBossMonster = null;

            waitingForThemeSelection = false;
            isInitialized = false;
            settlementShown = false;
            startupSpawnNonce = 0;
            startupThemeIndex = 0;
            runtimeWorldSeed = 0;

            bossWorldLevelLockedWorlds.Clear();
            regularMonsterSpawnCandidates.Clear();
        }

        public void Init(LevelBlueprint levelBlueprint)
        {
            if (isInitialized)
                return;

            if (levelBlueprint == null)
            {
                Debug.LogError("LevelManager.Init: levelBlueprint 为空。请检查 EnemyManager / Resources 是否能加载 Level 蓝图。");
                return;
            }

            if (playerCharacter == null)
            {
                Debug.LogError("LevelManager.Init: 找不到带 Tag「Player」的角色。场景里需要有一个 Player，且 Character 组件会由运行时添加。");
                return;
            }

            this.levelBlueprint = levelBlueprint;
            levelTime = 0;
            WorldLevelRuntime.Reset();
            DropCounterBoard.ResetSessionCounters();
            
            if (entityManager != null) entityManager.Init(this.levelBlueprint, playerCharacter, inventory, statsManager, infiniteBackground, abilitySelectionDialog);
            // Initialize the ability manager
            if (abilityManager != null) abilityManager.Init(this.levelBlueprint, entityManager, playerCharacter, abilityManager);
            if (abilitySelectionDialog != null) abilitySelectionDialog.Init(abilityManager, entityManager, playerCharacter);
            // Initialize the character
            if (playerCharacter != null) {
                playerCharacter.Init(entityManager, abilityManager, statsManager);
                playerCharacter.OnDeath.AddListener(GameOver);
            }
            // Spawn initial gems
            if (entityManager != null) entityManager.SpawnGemsAroundPlayer(this.levelBlueprint.initialExpGemCount, this.levelBlueprint.initialExpGemType);
            // Spawn a singular chest
            if (entityManager != null) entityManager.SpawnChest(levelBlueprint.chestBlueprint);
            // Initialize the infinite background
            if (infiniteBackground != null)
            {
                if (worldMapCoordinator != null && worldMapConfig != null)
                {
                    runtimeWorldSeed = ResolveRuntimeWorldSeed();
                    worldMapConfig.worldSeed = runtimeWorldSeed;

                    // Configure + Rebuild first so king-city positions are valid, then move the player,
                    // then generate infinite tiles around the *teleported* position. Doing Init before
                    // teleport fills chunks at the scene spawn; the next frame recenters and trims them,
                    // leaving mostly empty tiles until chunks catch up (black void + missing sprites).
                    worldMapCoordinator.Configure(worldMapConfig, infiniteBackground);
                    worldMapCoordinator.Rebuild();
                    TryPlacePlayerAtStartupTerrain(startupThemeIndex);
                    infiniteBackground.Init(this.levelBlueprint.backgroundTexture, playerCharacter.transform, runtimeWorldSeed, worldMapCoordinator);

                    var hud = FindObjectOfType<KingCityCoordinateHud>();
                    if (hud == null)
                        hud = gameObject.AddComponent<KingCityCoordinateHud>();
                    hud.Init(worldMapCoordinator);
                }
                else
                {
                    infiniteBackground.Init(this.levelBlueprint.backgroundTexture, playerCharacter.transform);
                }
            }
            // Initialize inventory
            if (inventory != null) inventory.Init();

            // Spawn all king-city bosses once so they always exist in the world.
            SpawnStartupKingCityBosses();

            isInitialized = true;
        }

        /// <summary>True after <see cref="Init"/> completed successfully (world + UI bootstrap).</summary>
        public bool IsLevelReady => isInitialized;

        /// <summary>
        /// Called after Game Over → Restart scene reload: fixes blue void when camera / tile queue desync.
        /// </summary>
        public void RecoverWorldRenderingAfterRestart()
        {
            if (!isInitialized || playerCharacter == null || infiniteBackground == null)
                return;

            if (entityManager != null)
                entityManager.RefreshCameraAndScreenBounds();

            if (worldMapCoordinator != null && worldMapConfig != null)
                TryPlacePlayerAtStartupTerrain(startupThemeIndex);

            CameraController.SnapToTargetGlobal();
            infiniteBackground.ResyncAllChunksAroundPlayer(playerCharacter.transform);
        }

        // Start is called before the first frame update
        void Start()
        {
            ResetRuntimeSessionState();

            Time.timeScale = 1f;
            if (gameOverDialog != null)
                gameOverDialog.Close();

            startupThemeIndex = randomizeStartupTerrain ? Random.Range(0, 3) : 0;
            StartWithTheme(startupThemeIndex);
        }

        // Update is called once per frame
        void Update()
        {
            if (!isInitialized)
                return;

            UpdateKingCityPlayerState();
            EnsureCurrentKingCityBossSpawned();
            UpdateBossHealthBar();

            // Time
            levelTime += Time.deltaTime;
            WorldLevelRuntime.Tick(Time.deltaTime);
            if (gameTimer != null) gameTimer.SetTime(levelTime);
            // Monster spawning timer
            if (!playerInAnyKingCity && levelTime < levelBlueprint.levelTime)
            {
                timeSinceLastMonsterSpawned += Time.deltaTime;
                float spawnRate = GetRegularMonsterSpawnRate();
                float monsterSpawnDelay = spawnRate > 0 ? 1.0f/spawnRate : float.PositiveInfinity;
                if (timeSinceLastMonsterSpawned >= monsterSpawnDelay)
                {
                    if (TryPickRegularMonsterForCurrentWorld(out int resolvedPoolIndex, out MonsterBlueprint monsterBlueprint))
                    {
                        float hpBuff = ComputeSpawnHpBuff(monsterBlueprint, 0f, false);
                        entityManager.SpawnMonsterRandomPosition(resolvedPoolIndex, monsterBlueprint, hpBuff);
                    }
                    timeSinceLastMonsterSpawned = Mathf.Repeat(timeSinceLastMonsterSpawned, monsterSpawnDelay);
                }
            }
            // Chest spawning timer
            timeSinceLastChestSpawned += Time.deltaTime;
            if (timeSinceLastChestSpawned >= levelBlueprint.chestSpawnDelay)
            {
                for (int i = 0; i < levelBlueprint.chestSpawnAmount; i++)
                {
                    entityManager.SpawnChest(levelBlueprint.chestBlueprint);
                }
                timeSinceLastChestSpawned = Mathf.Repeat(timeSinceLastChestSpawned, levelBlueprint.chestSpawnDelay);
            }
        }

        public void GameOver()
        {
            if (settlementShown)
                return;

            settlementShown = true;
            Time.timeScale = 0;
            int coinCount = PlayerPrefs.GetInt("Coins");
            if (statsManager != null) PlayerPrefs.SetInt("Coins", coinCount + statsManager.CoinsGained);
            if (UIManager.instance != null)
                UIManager.instance.MarkGameOverSettlementShown();
            if (gameOverDialog != null)
            {
                bool uiManagerGameOverActive = UIManager.instance != null && UIManager.instance.IsGameOver;
                if (!uiManagerGameOverActive)
                    gameOverDialog.Open(false, statsManager);
            }
        }

        public void LevelPassed(Monster finalBossKilled)
        {
            TryShowVictorySettlement(false);
        }

        public bool TryShowVictorySettlement(bool triggeredByDebugShortcut)
        {
            if (settlementShown)
                return false;

            settlementShown = true;

            int coinCount = PlayerPrefs.GetInt("Coins");
            if (statsManager != null)
                PlayerPrefs.SetInt("Coins", coinCount + statsManager.CoinsGained);

            if (UIManager.instance != null)
            {
                UIManager.instance.ShowVictory(GetClearTimeLabel());
            }
            else
            {
                Time.timeScale = 0f;
                Debug.LogWarning("Victory settlement triggered but no UIManager is available.");
            }

            if (triggeredByDebugShortcut)
                Debug.Log("Victory settlement triggered by ESC debug shortcut.");

            return true;
        }

        private string GetClearTimeLabel()
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(levelTime));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"通关用时：{minutes}:{seconds:00}";
        }

        public void Restart()
        {
            RestartSceneLoader.RequestRestart();
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(0);
        }

        private void StartWithTheme(int themeIndex)
        {
            // Entering Play repeatedly in the editor can leave runtime flags stale.
            // Re-open startup flow if we already completed a previous run.
            if (isInitialized)
                ResetRuntimeSessionState();

            startupThemeIndex = themeIndex;

            if (infiniteBackground != null)
                infiniteBackground.SetThemeByIndex(themeIndex);

            Time.timeScale = 1f;
            waitingForThemeSelection = false;
            Init(levelBlueprint);
        }

        private void TryPlacePlayerAtStartupTerrain(int themeIndex)
        {
            if (playerCharacter == null || worldMapCoordinator == null)
                return;

            MonsterWorldKind world = ThemeIndexToWorld(themeIndex);
            Vector2 spawn = Vector2.zero;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                Vector2 candidate = worldMapCoordinator.GetRandomSpawnInKingCityRing(world, startupSpawnNonce++);
                if (!float.IsFinite(candidate.x) || !float.IsFinite(candidate.y))
                    continue;
                if (candidate == Vector2.zero)
                    continue;

                if (worldMapCoordinator.IsInsideAnyKingCityInterior(candidate, 0.35f))
                    continue;

                if (IsStartupPlayerSpawnClear(candidate))
                {
                    spawn = candidate;
                    break;
                }
            }

            if (spawn == Vector2.zero)
                spawn = worldMapCoordinator.GetRandomSpawnInKingCityRing(world, startupSpawnNonce++);

            if (spawn == Vector2.zero)
                spawn = worldMapCoordinator.GetKingCityCenterWorld(world);

            Vector3 p = playerCharacter.transform.position;
            Vector3 target = new Vector3(spawn.x, spawn.y, p.z);
            playerCharacter.transform.position = target;

            Rigidbody2D rb = playerCharacter.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = new Vector2(target.x, target.y);
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            CameraController.SnapToTargetGlobal();
        }

        private static bool IsStartupPlayerSpawnClear(Vector2 worldPos)
        {
            float r = 0.48f;
            int mask = LayerMask.GetMask("Wall", "Walls", "Obstacle", "Obstacles", "RuntimeKingCityWalls");
            if (mask == 0)
                return true;
            Collider2D hit = Physics2D.OverlapCircle(worldPos, r, mask);
            return hit == null;
        }

        
        private static int ResolveRuntimeWorldSeed()
        {
            return Random.Range(1, int.MaxValue);
        }
        private static MonsterWorldKind ThemeIndexToWorld(int themeIndex)
        {
            switch (themeIndex)
            {
                case 1:
                    return MonsterWorldKind.Grass;
                case 2:
                    return MonsterWorldKind.Ice;
                default:
                    return MonsterWorldKind.Fire;
            }
        }

        private float ComputeSpawnHpBuff(MonsterBlueprint blueprint, float hpMultiplierFromTable, bool boss)
        {
            if (blueprint == null)
                return 0f;

            float tableScale = 1f + Mathf.Max(0f, hpMultiplierFromTable);
            float baseHpWithTable = blueprint.hp * tableScale;

            float scale = boss ? bossMonsterHpScale : regularMonsterHpScale;
            float minHp = boss ? bossMonsterMinHp : regularMonsterMinHp;

            float targetHp = Mathf.Max(baseHpWithTable * scale, minHp);
            return Mathf.Max(0f, targetHp - blueprint.hp);
        }

        public float GetRegularMonsterSpawnHpBuff(MonsterBlueprint blueprint)
        {
            return ComputeSpawnHpBuff(blueprint, 0f, false);
        }

        /// <summary>Picks a non-boss monster blueprint matching the tile world at <paramref name="worldPos"/> (with loose fallback).</summary>
        public bool TryPickRegularMonsterForWorldAtPosition(Vector2 worldPos, out int poolIndex, out MonsterBlueprint blueprint)
        {
            poolIndex = 0;
            blueprint = null;

            if (levelBlueprint == null || levelBlueprint.monsters == null || levelBlueprint.monsters.Length == 0)
                return false;

            MonsterWorldKind world = worldMapCoordinator != null
                ? worldMapCoordinator.GetWorldAtWorldPosition(worldPos)
                : MonsterWorldKind.Fire;

            for (int attempt = 0; attempt < 56; attempt++)
            {
                int p = Random.Range(0, levelBlueprint.monsters.Length);
                MonsterBlueprint[] arr = levelBlueprint.monsters[p].monsterBlueprints;
                if (arr == null || arr.Length == 0)
                    continue;

                MonsterBlueprint bp = arr[Random.Range(0, arr.Length)];
                if (bp == null || bp is BossMonsterBlueprint)
                    continue;

                if (bp.homeWorld != world)
                    continue;

                blueprint = bp;
                if (!TryResolvePoolIndexForBlueprint(levelBlueprint, bp, out poolIndex))
                    poolIndex = p;
                return true;
            }

            for (int attempt = 0; attempt < 72; attempt++)
            {
                int p = Random.Range(0, levelBlueprint.monsters.Length);
                MonsterBlueprint[] arr = levelBlueprint.monsters[p].monsterBlueprints;
                if (arr == null || arr.Length == 0)
                    continue;

                MonsterBlueprint bp = arr[Random.Range(0, arr.Length)];
                if (bp == null || bp is BossMonsterBlueprint)
                    continue;

                blueprint = bp;
                if (!TryResolvePoolIndexForBlueprint(levelBlueprint, bp, out poolIndex))
                    poolIndex = p;
                return true;
            }

            return false;
        }

        private float GetRegularMonsterSpawnRate()
        {
            float tNormalized = levelBlueprint != null && levelBlueprint.levelTime > 0f
                ? Mathf.Clamp01(levelTime / levelBlueprint.levelTime)
                : 0f;

            float tableSpawnRate = 0f;
            if (levelBlueprint != null && levelBlueprint.monsterSpawnTable != null)
                tableSpawnRate = levelBlueprint.monsterSpawnTable.GetSpawnRate(tNormalized);

            if (!float.IsFinite(tableSpawnRate))
                tableSpawnRate = 0f;

            return Mathf.Max(minRegularMonsterSpawnRate, tableSpawnRate);
        }

        private static bool TryResolvePoolIndexForBlueprint(LevelBlueprint level, MonsterBlueprint blueprint, out int poolIndex)
        {
            poolIndex = 0;
            if (level == null || blueprint == null || level.monsters == null)
                return false;

            for (int i = 0; i < level.monsters.Length; i++)
            {
                var arr = level.monsters[i].monsterBlueprints;
                if (arr == null)
                    continue;
                for (int j = 0; j < arr.Length; j++)
                {
                    if (arr[j] == blueprint)
                    {
                        poolIndex = i;
                        return true;
                    }
                }
            }

            return false;
        }

        private bool TryPickRegularMonsterForCurrentWorld(out int resolvedPoolIndex, out MonsterBlueprint monsterBlueprint)
        {
            resolvedPoolIndex = 0;
            monsterBlueprint = null;

            if (levelBlueprint == null || levelBlueprint.monsters == null || levelBlueprint.monsters.Length == 0)
                return false;

            MonsterWorldKind? worldFilter = null;
            if (worldMapCoordinator != null && playerCharacter != null)
                worldFilter = worldMapCoordinator.GetWorldAtWorldPosition(playerCharacter.transform.position);

            CollectRegularSpawnCandidates(worldFilter, regularMonsterSpawnCandidates);
            if (regularMonsterSpawnCandidates.Count == 0 && worldFilter.HasValue)
                CollectRegularSpawnCandidates(null, regularMonsterSpawnCandidates);

            CollectRangedCandidatesAllWorlds(rangedAllWorldsScratch);

            List<(int poolIndex, int blueprintIndex)> pickFrom;
            if (rangedAllWorldsScratch.Count > 0 && Random.value < 0.78f)
                pickFrom = rangedAllWorldsScratch;
            else
            {
                if (regularMonsterSpawnCandidates.Count == 0)
                    return false;
                pickFrom = regularMonsterSpawnCandidates;
            }

            var selected = pickFrom[Random.Range(0, pickFrom.Count)];
            if (selected.poolIndex < 0 || selected.poolIndex >= levelBlueprint.monsters.Length)
                return false;

            MonsterBlueprint[] blueprints = levelBlueprint.monsters[selected.poolIndex].monsterBlueprints;
            if (blueprints == null || selected.blueprintIndex < 0 || selected.blueprintIndex >= blueprints.Length)
                return false;

            monsterBlueprint = blueprints[selected.blueprintIndex];
            if (monsterBlueprint == null || monsterBlueprint is BossMonsterBlueprint)
                return false;

            if (!TryResolvePoolIndexForBlueprint(levelBlueprint, monsterBlueprint, out resolvedPoolIndex))
                resolvedPoolIndex = selected.poolIndex;

            return true;
        }

        private static bool IsRangedFamilyBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null)
                return false;
            return blueprint is RangedMonsterBlueprint
                || blueprint is ThrowingMonsterBlueprint
                || blueprint is BoomerangMonsterBlueprint;
        }

        /// <summary>远程/投掷/回旋镖 — 从关卡里<strong>所有世界</strong>的池子收集，保证三世界远程都能进随机池。</summary>
        private void CollectRangedCandidatesAllWorlds(List<(int poolIndex, int blueprintIndex)> output)
        {
            output.Clear();
            if (levelBlueprint == null || levelBlueprint.monsters == null)
                return;

            for (int p = 0; p < levelBlueprint.monsters.Length; p++)
            {
                MonsterBlueprint[] arr = levelBlueprint.monsters[p].monsterBlueprints;
                if (arr == null)
                    continue;
                for (int b = 0; b < arr.Length; b++)
                {
                    MonsterBlueprint bp = arr[b];
                    if (bp == null || bp is BossMonsterBlueprint)
                        continue;
                    if (IsRangedFamilyBlueprint(bp))
                        output.Add((p, b));
                }
            }
        }

        private void CollectRegularSpawnCandidates(MonsterWorldKind? worldFilter, List<(int poolIndex, int blueprintIndex)> output)
        {
            output.Clear();
            if (levelBlueprint == null || levelBlueprint.MonsterIndexMap == null)
                return;

            foreach (var entry in levelBlueprint.MonsterIndexMap)
            {
                int poolIndex = entry.Value.Item1;
                int blueprintIndex = entry.Value.Item2;
                if (poolIndex < 0 || poolIndex >= levelBlueprint.monsters.Length)
                    continue;

                MonsterBlueprint[] blueprints = levelBlueprint.monsters[poolIndex].monsterBlueprints;
                if (blueprints == null || blueprintIndex < 0 || blueprintIndex >= blueprints.Length)
                    continue;

                MonsterBlueprint blueprint = blueprints[blueprintIndex];
                if (blueprint == null || blueprint is BossMonsterBlueprint)
                    continue;

                if (worldFilter.HasValue && blueprint.homeWorld != worldFilter.Value)
                    continue;

                output.Add((poolIndex, blueprintIndex));
            }
        }

        private void SpawnStartupFireBoss()
        {
            if (startupFireBossMonster != null || entityManager == null || levelBlueprint == null)
                return;

            BossMonsterBlueprint bossBlueprint = startupFireBossBlueprint;
            if (bossBlueprint == null && levelBlueprint.finalBoss != null)
            {
                bossBlueprint = levelBlueprint.finalBoss.bossBlueprint;
            }
            if (bossBlueprint == null)
                return;

            Vector2 spawnPosition;
            if (worldMapCoordinator != null)
            {
                spawnPosition = worldMapCoordinator.GetKingCityCenterWorld(MonsterWorldKind.Fire);
            }
            else if (!entityManager.TryGetKingCitySpawnPosition(MonsterWorldKind.Fire, out spawnPosition))
            {
                spawnPosition = playerCharacter != null ? (Vector2)playerCharacter.transform.position : Vector2.zero;
            }

            float hpBuff = ComputeSpawnHpBuff(bossBlueprint, 0f, true);
            Monster startupBoss = entityManager.SpawnMonster(levelBlueprint.monsters.Length, spawnPosition, bossBlueprint, hpBuff);

            if (startupBoss == null)
            {
                Debug.LogWarning($"SpawnStartupFireBoss failed. worldLevel={WorldLevelRuntime.CurrentLevel:0.0}, spawnPos=({spawnPosition.x:0.0},{spawnPosition.y:0.0}), blueprint={(bossBlueprint != null ? bossBlueprint.name : "null")}");
                return;
            }

            if (startupBoss is BossMonster boss && worldMapCoordinator != null)
            {
                Rect fireCityInner = worldMapCoordinator.GetKingCityInnerRectWorld(MonsterWorldKind.Fire, 2f);
                boss.SetLeashRect(fireCityInner);
                Rect fireCityActivation = worldMapCoordinator.GetKingCityInnerRectWorld(MonsterWorldKind.Fire, 0f);
                boss.SetChaseActivationRect(fireCityActivation);
            }

            if (startupBoss is BossMonster fireBoss)
            {
                startupFireBossMonster = fireBoss;
                startupBoss.OnKilled.AddListener(OnStartupBossKilled);
            }

            Debug.Log($"Startup Fire Boss spawned at ({startupBoss.transform.position.x:0.0}, {startupBoss.transform.position.y:0.0})");
            startupFireBossSpawned = true;
        }

        private void SpawnStartupKingCityBosses()
        {
            SpawnStartupFireBoss();

            BossMonsterBlueprint grassBoss = ResolveStartupBossBlueprint(MonsterWorldKind.Grass);
            BossMonsterBlueprint iceBoss = ResolveStartupBossBlueprint(MonsterWorldKind.Ice);

            SpawnStartupKingCityBoss(MonsterWorldKind.Grass, grassBoss, false, ref startupGrassBossSpawned);
            SpawnStartupKingCityBoss(MonsterWorldKind.Ice, iceBoss, true, ref startupIceBossSpawned);
        }

        private void SpawnStartupKingCityBoss(MonsterWorldKind world, BossMonsterBlueprint bossBlueprint, bool markAsFinalBoss, ref bool spawned)
        {
            if (entityManager == null || levelBlueprint == null)
                return;

            if (GetBossForWorld(world) != null)
            {
                spawned = true;
                return;
            }

            if (bossBlueprint == null)
            {
                bossBlueprint = ResolveStartupBossBlueprint(world);
                if (bossBlueprint == null)
                {
                    spawned = false;
                    return;
                }
            }

            Vector2 spawnPosition;
            if (worldMapCoordinator != null)
            {
                spawnPosition = worldMapCoordinator.GetKingCityCenterWorld(world);
            }
            else if (!entityManager.TryGetKingCitySpawnPosition(world, out spawnPosition))
            {
                spawnPosition = playerCharacter != null ? (Vector2)playerCharacter.transform.position : Vector2.zero;
            }

            float hpBuff = ComputeSpawnHpBuff(bossBlueprint, 0f, true);
            Monster startupBoss = entityManager.SpawnMonster(levelBlueprint.monsters.Length, spawnPosition, bossBlueprint, hpBuff);
            if (startupBoss == null)
            {
                Debug.LogWarning($"SpawnStartupKingCityBoss failed. world={world}, worldLevel={WorldLevelRuntime.CurrentLevel:0.0}, spawnPos=({spawnPosition.x:0.0},{spawnPosition.y:0.0}), blueprint={(bossBlueprint != null ? bossBlueprint.name : "null")}");
                return;
            }

            if (startupBoss is BossMonster boss && worldMapCoordinator != null)
            {
                Rect cityInner = worldMapCoordinator.GetKingCityInnerRectWorld(world, 2f);
                if (world == MonsterWorldKind.Ice)
                {
                    // Keep Ice King inside city, but ensure enough room to move even if map bounds are tight.
                    const float minSide = 18f;
                    const float expand = 10f;
                    float cx = cityInner.center.x;
                    float cy = cityInner.center.y;
                    float w = Mathf.Max(minSide, cityInner.width + expand * 2f);
                    float h = Mathf.Max(minSide, cityInner.height + expand * 2f);
                    cityInner = Rect.MinMaxRect(cx - w * 0.5f, cy - h * 0.5f, cx + w * 0.5f, cy + h * 0.5f);
                }
                boss.SetLeashRect(cityInner);
                if (world != MonsterWorldKind.Ice)
                {
                    Rect cityActivation = worldMapCoordinator.GetKingCityInnerRectWorld(world, 0f);
                    boss.SetChaseActivationRect(cityActivation);
                }
            }

            if (startupBoss is BossMonster kingCityBoss)
            {
                if (world == MonsterWorldKind.Grass)
                    startupGrassBossMonster = kingCityBoss;
                else if (world == MonsterWorldKind.Ice)
                    startupIceBossMonster = kingCityBoss;

                startupBoss.OnKilled.AddListener(OnStartupBossKilled);
            }

            if (world == MonsterWorldKind.Grass)
                miniBossSpawned = true;

            if (markAsFinalBoss)
            {
                finalBossSpawned = true;
            }

            spawned = GetBossForWorld(world) != null;
            Debug.Log($"Startup {world} Boss spawned at ({startupBoss.transform.position.x:0.0}, {startupBoss.transform.position.y:0.0})");
        }

        private BossMonsterBlueprint ResolveStartupBossBlueprint(MonsterWorldKind world)
        {
            BossMonsterBlueprint direct = null;
            switch (world)
            {
                case MonsterWorldKind.Fire:
                    direct = startupFireBossBlueprint;
                    break;
                case MonsterWorldKind.Grass:
                    direct = startupGrassBossBlueprint;
                    break;
                case MonsterWorldKind.Ice:
                    direct = startupIceBossBlueprint;
                    break;
            }

            if (direct != null)
                return direct;

            BossMonsterBlueprint fromMini = (levelBlueprint != null && levelBlueprint.miniBosses != null && levelBlueprint.miniBosses.Length > 0)
                ? levelBlueprint.miniBosses[0].bossBlueprint
                : null;
            BossMonsterBlueprint fromFinal = levelBlueprint != null && levelBlueprint.finalBoss != null
                ? levelBlueprint.finalBoss.bossBlueprint
                : null;

            return fromMini ?? fromFinal;
        }

        private void OnGUI()
        {
            // Theme selection is intentionally disabled.
        }

        private void EnsureCurrentKingCityBossSpawned()
        {
            CleanupInactiveBossReferences();

            if (playerKingCityWorld.HasValue && GetBossForWorld(playerKingCityWorld.Value) != null && UIManager.instance != null)
                UpdateBossHealthBar();
        }

        private void TrySpawnKingCityBossForWorld(MonsterWorldKind world)
        {
            CleanupInactiveBossReferences();
            switch (world)
            {
                case MonsterWorldKind.Fire:
                    SpawnStartupFireBoss();
                    break;
                case MonsterWorldKind.Grass:
                    SpawnStartupKingCityBoss(MonsterWorldKind.Grass, ResolveStartupBossBlueprint(MonsterWorldKind.Grass), false, ref startupGrassBossSpawned);
                    break;
                case MonsterWorldKind.Ice:
                    SpawnStartupKingCityBoss(MonsterWorldKind.Ice, ResolveStartupBossBlueprint(MonsterWorldKind.Ice), true, ref startupIceBossSpawned);
                    break;
            }
        }

        private void UpdateKingCityPlayerState()
        {
            if (worldMapCoordinator == null)
            {
                if (infiniteBackground != null)
                    worldMapCoordinator = infiniteBackground.GetComponent<WorldMapCoordinator>() ?? infiniteBackground.GetComponentInParent<WorldMapCoordinator>();
                if (worldMapCoordinator == null)
                    worldMapCoordinator = FindObjectOfType<WorldMapCoordinator>();
            }

            bool inCity = false;
            MonsterWorldKind? currentWorld = null;
            if (worldMapCoordinator != null && playerCharacter != null)
            {
                Vector2 p = playerCharacter.transform.position;
                for (int i = 0; i < 3; i++)
                {
                    MonsterWorldKind world = (MonsterWorldKind)i;
                    Rect cityRect = worldMapCoordinator.GetKingCityInnerRectWorld(world, 0f);
                    cityRect = ExpandRect(cityRect, kingCityEntryDetectionPadding);
                    if (!cityRect.Contains(p))
                        continue;

                    inCity = true;
                    currentWorld = world;
                    break;
                }
            }

            if (inCity == playerInAnyKingCity && currentWorld == playerKingCityWorld)
                return;

            playerInAnyKingCity = inCity;
            playerKingCityWorld = currentWorld;
            currentCityBossRetryTimer = 0f;
            if (entityManager != null)
                entityManager.SetPlayerInKingCity(playerInAnyKingCity);

            if (playerKingCityWorld.HasValue)
                ApplyBossWorldLevelOnCityEntry(playerKingCityWorld.Value);
        }

        private void ApplyBossWorldLevelOnCityEntry(MonsterWorldKind world)
        {
            if (bossWorldLevelLockedWorlds.Contains(world))
                return;

            BossMonster boss = GetBossForWorld(world);
            if (boss == null)
                return;

            BossMonsterBlueprint bossBlueprint = ResolveStartupBossBlueprint(world);
            if (bossBlueprint == null)
                return;

            float hpBuff = ComputeSpawnHpBuff(bossBlueprint, 0f, true);
            boss.ApplyWorldLevelHealth(hpBuff, true);
            bossWorldLevelLockedWorlds.Add(world);
        }

        private static Rect ExpandRect(Rect rect, float padding)
        {
            if (padding <= 0f)
                return rect;

            return Rect.MinMaxRect(
                rect.xMin - padding,
                rect.yMin - padding,
                rect.xMax + padding,
                rect.yMax + padding
            );
        }

        private void CleanupInactiveBossReferences()
        {
            if (!IsBossReferenceValid(startupFireBossMonster))
            {
                startupFireBossMonster = null;
                startupFireBossSpawned = false;
            }

            if (!IsBossReferenceValid(startupGrassBossMonster))
            {
                startupGrassBossMonster = null;
                startupGrassBossSpawned = false;
            }

            if (!IsBossReferenceValid(startupIceBossMonster))
            {
                startupIceBossMonster = null;
                startupIceBossSpawned = false;
            }
        }

        private static bool IsBossReferenceValid(BossMonster boss)
        {
            return boss != null && boss.gameObject != null && boss.gameObject.activeInHierarchy;
        }

        private void UpdateBossHealthBar()
        {
            if (UIManager.instance == null)
                return;

            if (!playerInAnyKingCity || !playerKingCityWorld.HasValue)
            {
                UIManager.instance.SetBossHpVisible(false);
                return;
            }

            BossMonster cityBoss = null;
            MonsterWorldKind bossWorld = playerKingCityWorld.Value;
            cityBoss = GetBossForWorld(bossWorld);

            if (cityBoss == null || cityBoss.gameObject == null || !cityBoss.gameObject.activeInHierarchy)
            {
                UIManager.instance.SetBossHpVisible(false);
                return;
            }

            UIManager.instance.UpdateBossHp(GetBossLabel(bossWorld), cityBoss.HP, cityBoss.MaxHP);
            UIManager.instance.SetBossHpVisible(true);
        }

        private bool TryGetNearbyBossForUi(out BossMonster boss, out MonsterWorldKind world)
        {
            boss = null;
            world = MonsterWorldKind.Fire;

            if (playerCharacter == null)
                return false;

            Vector2 playerPos = playerCharacter.transform.position;
            float maxDistanceSqr = bossUiProximityRadius * bossUiProximityRadius;
            float bestDistanceSqr = float.MaxValue;

            TryPickNearbyBoss(startupFireBossMonster, MonsterWorldKind.Fire, playerPos, maxDistanceSqr, ref boss, ref world, ref bestDistanceSqr);
            TryPickNearbyBoss(startupGrassBossMonster, MonsterWorldKind.Grass, playerPos, maxDistanceSqr, ref boss, ref world, ref bestDistanceSqr);
            TryPickNearbyBoss(startupIceBossMonster, MonsterWorldKind.Ice, playerPos, maxDistanceSqr, ref boss, ref world, ref bestDistanceSqr);

            return boss != null;
        }

        private static void TryPickNearbyBoss(
            BossMonster candidate,
            MonsterWorldKind candidateWorld,
            Vector2 playerPos,
            float maxDistanceSqr,
            ref BossMonster selected,
            ref MonsterWorldKind selectedWorld,
            ref float bestDistanceSqr)
        {
            if (candidate == null || candidate.gameObject == null || !candidate.gameObject.activeInHierarchy)
                return;

            float distanceSqr = ((Vector2)candidate.transform.position - playerPos).sqrMagnitude;
            if (distanceSqr > maxDistanceSqr || distanceSqr >= bestDistanceSqr)
                return;

            selected = candidate;
            selectedWorld = candidateWorld;
            bestDistanceSqr = distanceSqr;
        }

        private BossMonster GetBossForWorld(MonsterWorldKind world)
        {
            switch (world)
            {
                case MonsterWorldKind.Fire: return IsBossReferenceValid(startupFireBossMonster) ? startupFireBossMonster : null;
                case MonsterWorldKind.Grass: return IsBossReferenceValid(startupGrassBossMonster) ? startupGrassBossMonster : null;
                case MonsterWorldKind.Ice: return IsBossReferenceValid(startupIceBossMonster) ? startupIceBossMonster : null;
                default: return null;
            }
        }

        private static string GetBossLabel(MonsterWorldKind world)
        {
            switch (world)
            {
                case MonsterWorldKind.Fire: return "Fire King City Boss";
                case MonsterWorldKind.Grass: return "Grass King City Boss";
                case MonsterWorldKind.Ice: return "Ice King City Boss";
                default: return "BOSS";
            }
        }

        private void OnStartupBossKilled(Monster deadBoss)
        {
            if (deadBoss == startupFireBossMonster)
                startupFireBossMonster = null;
            if (deadBoss == startupGrassBossMonster)
                startupGrassBossMonster = null;
            if (deadBoss == startupIceBossMonster)
                startupIceBossMonster = null;

            UpdateBossHealthBar();
        }
    }
}



