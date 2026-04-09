using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

namespace Vampire
{
    public class WorldMapCoordinator : MonoBehaviour
    {
        [SerializeField] private WorldMapConfig config;
        [SerializeField, Range(1, 8)] private int portalsPerDestination = 4;

        private InfiniteBackground infiniteBackground;
        private Grid grid;

        private Tilemap wallTilemap;
        private Tile wallTile;
        private Tilemap wildWallTilemap;
        private Tilemap riverTilemap;
        private Tile riverWaterTile;
        private Tile wildAccentWallTile;
        private Transform spawnerRoot;

        private int mazeW;
        private int mazeH;
        private int portalSpawnNonce;
        private Transform portalRoot;

        private readonly Vector2[] kingCityCentersWorld = new Vector2[3];

        public WorldMapConfig Config => config;

        public void Configure(WorldMapConfig worldMapConfig, InfiniteBackground background)
        {
            config = worldMapConfig;
            infiniteBackground = background;
            grid = infiniteBackground != null ? infiniteBackground.WorldGrid : null;
        }

        public Vector2 GetKingCityCenterWorld(MonsterWorldKind world)
        {
            return kingCityCentersWorld[(int)world];
        }

        public Rect GetKingCityInnerRectWorld(MonsterWorldKind world, float extraInsetCells = 0f)
        {
            Vector2 center = kingCityCentersWorld[(int)world];
            float cell = infiniteBackground != null ? Mathf.Max(0.01f, infiniteBackground.TileCellScale) : 1f;

            float extX = mazeW * cell * 0.5f;
            float extY = mazeH * cell * 0.5f;
            float inset = (1f + Mathf.Max(0f, extraInsetCells)) * cell;

            float xMin = center.x - extX + inset;
            float xMax = center.x + extX - inset;
            float yMin = center.y - extY + inset;
            float yMax = center.y + extY - inset;

            if (xMax <= xMin)
            {
                float mid = (xMin + xMax) * 0.5f;
                xMin = mid - 0.25f;
                xMax = mid + 0.25f;
            }
            if (yMax <= yMin)
            {
                float mid = (yMin + yMax) * 0.5f;
                yMin = mid - 0.25f;
                yMax = mid + 0.25f;
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        public bool IsInsideKingCityInterior(MonsterWorldKind world, Vector2 position, float extraInsetCells = 0f)
        {
            return GetKingCityInnerRectWorld(world, extraInsetCells).Contains(position);
        }

        public bool IsInsideAnyKingCityInterior(Vector2 position, float extraInsetCells = 0f)
        {
            return
                IsInsideKingCityInterior(MonsterWorldKind.Fire, position, extraInsetCells) ||
                IsInsideKingCityInterior(MonsterWorldKind.Grass, position, extraInsetCells) ||
                IsInsideKingCityInterior(MonsterWorldKind.Ice, position, extraInsetCells);
        }

        public void Rebuild()
        {
            if (config == null || infiniteBackground == null)
                return;

            config.UpgradeLegacyWildTerrainIfNeeded();
            config.SanitizeWildGenerationFields();

            grid = infiniteBackground.WorldGrid;
            if (grid == null)
                return;

            mazeW = Mathf.Max(11, config.mazeWidthCells | 1);
            mazeH = Mathf.Max(11, config.mazeHeightCells | 1);

            for (int i = 0; i < 3; i++)
            {
                Vector2 island = GetIslandCenter((MonsterWorldKind)i);
                Vector2 offset = StableUnitOffset(config.worldSeed + i * 9973) * config.kingCityOffsetFromIsland;
                kingCityCentersWorld[i] = island + offset;
            }

            EnsureWallTilemap();
            wallTilemap.ClearAllTiles();

            EnsureWildWallTilemap();
            EnsureRiverTilemap();
            EnsureSpawnerRoot();
            wildWallTilemap.ClearAllTiles();
            riverTilemap.ClearAllTiles();

            BuildKingCityForWorld(MonsterWorldKind.Fire, kingCityCentersWorld[0], config.worldSeed + 101234);
            BuildKingCityForWorld(MonsterWorldKind.Grass, kingCityCentersWorld[1], config.worldSeed + 202567);
            BuildKingCityForWorld(MonsterWorldKind.Ice, kingCityCentersWorld[2], config.worldSeed + 303891);

            BuildWildRivers();
            BuildWildWallSegments();
            BuildWildMonsterSpawners();

            BuildWorldPortals();
        }

        /// <summary>
        /// 主题查询（世界坐标，通常为格子中心）。供 InfiniteBackground 在 chunk 内用局部基向量批量调用，避免每格 CellToWorld。
        /// </summary>
        public InfiniteBackground.MapVisualTheme GetThemeAtWorldPosition(Vector2 worldCenter)
        {
            if (config == null)
                return InfiniteBackground.MapVisualTheme.LavaDungeon;
            return ThemeForWorld(GetWorldAtWorldPosition(worldCenter));
        }

        public InfiniteBackground.MapVisualTheme GetThemeForCell(int cellX, int cellY)
        {
            if (grid == null || config == null)
                return InfiniteBackground.MapVisualTheme.LavaDungeon;

            Vector3 world = grid.CellToWorld(new Vector3Int(cellX, cellY, 0)) + grid.cellSize * 0.5f;
            return GetThemeAtWorldPosition(new Vector2(world.x, world.y));
        }

        public MonsterWorldKind GetWorldAtWorldPosition(Vector2 world)
        {
            if (config == null)
                return MonsterWorldKind.Fire;

            float scale = Mathf.Max(1f, config.islandInfluenceScale);
            Vector2[] centers = { config.fireIslandCenter, config.grassIslandCenter, config.iceIslandCenter };

            int best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float d = ((world - centers[i]) / scale).sqrMagnitude;
                float n = Hash01(Mathf.FloorToInt(world.x * 0.31f), Mathf.FloorToInt(world.y * 0.29f), config.worldSeed + i * 1337);
                float score = d - n * Mathf.Max(0f, config.islandEdgeNoise) * 0.002f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return (MonsterWorldKind)best;
        }

        public Vector2 GetRandomSpawnInKingCityRing(MonsterWorldKind world, int nonce)
        {
            if (config == null || infiniteBackground == null)
                return Vector2.zero;

            int idx = (int)world;
            Vector2 center = kingCityCentersWorld[idx];
            float cell = Mathf.Max(0.01f, infiniteBackground.TileCellScale);

            float extX = mazeW * cell * 0.5f;
            float extY = mazeH * cell * 0.5f;
            float halfExtent = Mathf.Max(extX, extY);

            float inner = halfExtent + config.spawnRingInnerCellOffset * cell;
            float outer = inner + config.spawnRingThicknessCells * cell;
            outer = Mathf.Max(inner + 0.1f, outer);

            for (int attempt = 0; attempt < 24; attempt++)
            {
                float ang = Hash01(nonce + attempt, idx * 31, config.worldSeed + 5555) * Mathf.PI * 2f;
                float t = Hash01(idx + 17, (nonce + attempt) * 5 + 3, config.worldSeed + 6661);
                float r = Mathf.Lerp(inner, outer, t);
                Vector2 p = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (GetWorldAtWorldPosition(p) == world)
                    return p;
            }

            float fallbackAng = Hash01(7, idx + nonce, config.worldSeed) * Mathf.PI * 2f;
            return center + new Vector2(Mathf.Cos(fallbackAng), Mathf.Sin(fallbackAng)) * inner;
        }

        /// <summary>
        /// 玩家开局用：在王城迷宫**内部地板**范围内随机一点（多格内缩，避免贴墙出生到地图未加载的环带或墙外虚空）。
        /// </summary>
        public Vector2 GetRandomSpawnInsideKingCityFloor(MonsterWorldKind world, int nonce)
        {
            if (config == null || infiniteBackground == null)
                return Vector2.zero;

            Rect r = GetKingCityInnerRectWorld(world, 3f);
            Vector2 center = kingCityCentersWorld[(int)world];

            for (int attempt = 0; attempt < 48; attempt++)
            {
                float u = Hash01(nonce + attempt * 3, 11, config.worldSeed + 12001);
                float v = Hash01(13, nonce + attempt * 7, config.worldSeed + 12002);
                Vector2 p = new Vector2(
                    Mathf.Lerp(r.xMin, r.xMax, u),
                    Mathf.Lerp(r.yMin, r.yMax, v));

                if (GetWorldAtWorldPosition(p) == world)
                    return p;
            }

            return new Vector2((r.xMin + r.xMax) * 0.5f, (r.yMin + r.yMax) * 0.5f);
        }

        private Vector2 GetIslandCenter(MonsterWorldKind world)
        {
            switch (world)
            {
                case MonsterWorldKind.Grass: return config.grassIslandCenter;
                case MonsterWorldKind.Ice: return config.iceIslandCenter;
                default: return config.fireIslandCenter;
            }
        }

        private static InfiniteBackground.MapVisualTheme ThemeForWorld(MonsterWorldKind w)
        {
            switch (w)
            {
                case MonsterWorldKind.Grass: return InfiniteBackground.MapVisualTheme.GrasslandRuins;
                case MonsterWorldKind.Ice: return InfiniteBackground.MapVisualTheme.SnowRuins;
                default: return InfiniteBackground.MapVisualTheme.LavaDungeon;
            }
        }

        private static Vector2 StableUnitOffset(int seed)
        {
            float x = Hash01(0, 0, seed) * 2f - 1f;
            float y = Hash01(1, 1, seed + 1) * 2f - 1f;
            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.right;
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = seed;
                h ^= x * 374761393;
                h = (h << 13) | (int)((uint)h >> 19);
                h = h * 1274126177;
                h ^= y * 668265263;
                uint u = (uint)h;
                return (u & 0x00FFFFFFu) / 16777215f;
            }
        }

        private void EnsureWallTilemap()
        {
            if (wallTilemap != null)
                return;

            Transform parent = grid.transform;
            Transform existing = parent.Find("RuntimeKingCityWalls");
            GameObject go = existing != null ? existing.gameObject : new GameObject("RuntimeKingCityWalls");
            go.transform.SetParent(parent, false);

            wallTilemap = go.GetComponent<Tilemap>();
            if (wallTilemap == null)
                wallTilemap = go.AddComponent<Tilemap>();

            if (go.GetComponent<TilemapRenderer>() == null)
                go.AddComponent<TilemapRenderer>();

            var renderer = go.GetComponent<TilemapRenderer>();
            TilemapRenderer ground = GameObject.Find("Tilemaps/Ground")?.GetComponent<TilemapRenderer>();
            if (ground != null)
            {
                renderer.sortingLayerID = ground.sortingLayerID;
                renderer.sortingOrder = ground.sortingOrder + 5;
            }

            TilemapCollider2D col = go.GetComponent<TilemapCollider2D>();
            if (col == null)
                col = go.AddComponent<TilemapCollider2D>();
            col.usedByComposite = true;

            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb == null)
                rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;

            CompositeCollider2D comp = go.GetComponent<CompositeCollider2D>();
            if (comp == null)
                comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;

            go.tag = "Wall";

            wallTile = CreateWallTile();

            var hpHolder = go.GetComponent<KingCityWallRoot>();
            if (hpHolder == null)
                hpHolder = go.AddComponent<KingCityWallRoot>();
            hpHolder.WallHp = config != null ? config.wallDisplayHp : 999999;
        }

        private void BuildKingCityForWorld(MonsterWorldKind world, Vector2 centerWorld, int mazeSeed)
        {
            Vector3Int centerCell = grid.WorldToCell(new Vector3(centerWorld.x, centerWorld.y, 0f));
            int ox = centerCell.x - mazeW / 2;
            int oy = centerCell.y - mazeH / 2;

            int gateHalfWidth = 1; // 3-cell small gate
            int gateCenterX = mazeW / 2;

            for (int y = 0; y < mazeH; y++)
            for (int x = 0; x < mazeW; x++)
            {
                bool isPerimeter = (x == 0) || (x == mazeW - 1) || (y == 0) || (y == mazeH - 1);
                if (!isPerimeter)
                    continue;

                bool isSouthGate = (y == 0) && Mathf.Abs(x - gateCenterX) <= gateHalfWidth;
                if (isSouthGate)
                    continue;

                wallTilemap.SetTile(new Vector3Int(ox + x, oy + y, 0), wallTile);
            }
        }

        private static Tile CreateWallTile()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float edge = Mathf.Min(Mathf.Min(px, size - 1 - px), Mathf.Min(py, size - 1 - py));
                Color c = edge <= 1
                    ? new Color(0.18f, 0.16f, 0.14f, 1f)
                    : new Color(0.32f, 0.30f, 0.28f, 1f);
                tex.SetPixel(px, py, c);
            }
            tex.Apply();

            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            t.colliderType = Tile.ColliderType.Grid;
            return t;
        }

        private static Tile CreateRiverWaterTile()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float edge = Mathf.Min(Mathf.Min(px, size - 1 - px), Mathf.Min(py, size - 1 - py));
                Color deep = new Color(0.12f, 0.42f, 0.72f, 1f);
                Color mid = new Color(0.22f, 0.58f, 0.88f, 1f);
                Color foam = new Color(0.55f, 0.82f, 0.98f, 1f);
                Color c = edge <= 1
                    ? foam
                    : Color.Lerp(deep, mid, 0.4f + ((px + py) & 1) * 0.18f);
                tex.SetPixel(px, py, c);
            }
            tex.Apply();

            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            t.colliderType = Tile.ColliderType.Grid;
            return t;
        }

        private Tile GetOrCreateWildAccentWallTile()
        {
            if (wildAccentWallTile != null)
                return wildAccentWallTile;
            wildAccentWallTile = CreateWildAccentWallTile();
            return wildAccentWallTile;
        }

        /// <summary>Brighter than king maze walls so long wild segments read clearly on the map.</summary>
        private static Tile CreateWildAccentWallTile()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float edge = Mathf.Min(Mathf.Min(px, size - 1 - px), Mathf.Min(py, size - 1 - py));
                Color rust = new Color(0.62f, 0.35f, 0.20f, 1f);
                Color brick = new Color(0.52f, 0.46f, 0.40f, 1f);
                Color c = edge <= 1 ? rust : brick;
                tex.SetPixel(px, py, c);
            }
            tex.Apply();

            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            t.colliderType = Tile.ColliderType.Grid;
            return t;
        }

        private void EnsureWildWallTilemap()
        {
            if (wildWallTilemap != null)
                return;

            Transform parent = grid.transform;
            Transform existing = parent.Find("RuntimeWildWalls");
            GameObject go = existing != null ? existing.gameObject : new GameObject("RuntimeWildWalls");
            go.transform.SetParent(parent, false);
            wildWallTilemap = go.GetComponent<Tilemap>();
            if (wildWallTilemap == null)
                wildWallTilemap = go.AddComponent<Tilemap>();
            if (go.GetComponent<TilemapRenderer>() == null)
                go.AddComponent<TilemapRenderer>();
            TilemapRenderer renderer = go.GetComponent<TilemapRenderer>();
            TilemapRenderer ground = GameObject.Find("Tilemaps/Ground")?.GetComponent<TilemapRenderer>();
            if (ground != null)
            {
                renderer.sortingLayerID = ground.sortingLayerID;
                renderer.sortingOrder = ground.sortingOrder + 6;
            }
            wildWallTilemap.color = new Color(1f, 0.95f, 0.88f, 1f);

            TilemapCollider2D col = go.GetComponent<TilemapCollider2D>();
            if (col == null)
                col = go.AddComponent<TilemapCollider2D>();
            col.usedByComposite = true;
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb == null)
                rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;
            CompositeCollider2D comp = go.GetComponent<CompositeCollider2D>();
            if (comp == null)
                comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            go.tag = "Wall";

            var hpHolder = go.GetComponent<KingCityWallRoot>();
            if (hpHolder == null)
                hpHolder = go.AddComponent<KingCityWallRoot>();
            hpHolder.WallHp = config != null ? config.wallDisplayHp : 999999;
        }

        private void EnsureRiverTilemap()
        {
            if (riverTilemap != null)
                return;

            Transform parent = grid.transform;
            Transform existing = parent.Find("RuntimeRiverObstacles");
            GameObject go = existing != null ? existing.gameObject : new GameObject("RuntimeRiverObstacles");
            go.transform.SetParent(parent, false);
            riverTilemap = go.GetComponent<Tilemap>();
            if (riverTilemap == null)
                riverTilemap = go.AddComponent<Tilemap>();
            if (go.GetComponent<TilemapRenderer>() == null)
                go.AddComponent<TilemapRenderer>();
            TilemapRenderer renderer = go.GetComponent<TilemapRenderer>();
            TilemapRenderer ground = GameObject.Find("Tilemaps/Ground")?.GetComponent<TilemapRenderer>();
            if (ground != null)
            {
                renderer.sortingLayerID = ground.sortingLayerID;
                renderer.sortingOrder = ground.sortingOrder + 5;
            }
            riverTilemap.color = new Color(0.72f, 0.95f, 1f, 1f);

            TilemapCollider2D col = go.GetComponent<TilemapCollider2D>();
            if (col == null)
                col = go.AddComponent<TilemapCollider2D>();
            col.usedByComposite = true;
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb == null)
                rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;
            CompositeCollider2D comp = go.GetComponent<CompositeCollider2D>();
            if (comp == null)
                comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            go.tag = "Wall";

            if (riverWaterTile == null)
                riverWaterTile = CreateRiverWaterTile();
        }

        private void EnsureSpawnerRoot()
        {
            Transform parent = grid != null ? grid.transform : transform;
            Transform existing = parent.Find("RuntimeMonsterSpawners");
            if (existing != null)
            {
                for (int i = existing.childCount - 1; i >= 0; i--)
                    Destroy(existing.GetChild(i).gameObject);
                spawnerRoot = existing;
                return;
            }

            GameObject root = new GameObject("RuntimeMonsterSpawners");
            root.transform.SetParent(parent, false);
            spawnerRoot = root.transform;
        }

        private Vector2 AverageIslandCenter()
        {
            if (config == null)
                return Vector2.zero;
            return (config.fireIslandCenter + config.grassIslandCenter + config.iceIslandCenter) / 3f;
        }

        /// <summary>Spread features around each theme island (not only the global average), so players see them near start.</summary>
        private Vector2 PickWildFeatureAnchor(int salt)
        {
            if (config == null)
                return Vector2.zero;
            float t = Hash01(salt, 91, config.worldSeed + 44017);
            if (t < 0.34f)
                return GetIslandCenter(MonsterWorldKind.Fire);
            if (t < 0.68f)
                return GetIslandCenter(MonsterWorldKind.Grass);
            if (t < 0.92f)
                return GetIslandCenter(MonsterWorldKind.Ice);
            return AverageIslandCenter();
        }

        private bool TryPickRandomWildGridCell(int seedSalt, out int cx, out int cy)
        {
            Vector2 anchor = PickWildFeatureAnchor(seedSalt ^ 31337);
            float ext = config != null ? Mathf.Max(48f, config.wildFeatureExtentFromIslands) : 120f;
            return TryPickRandomWildGridCellNearAnchor(seedSalt, anchor, ext, out cx, out cy);
        }

        private bool TryPickRandomWildGridCellNearAnchor(int seedSalt, Vector2 anchorWorld, float extent, out int cx, out int cy)
        {
            cx = cy = 0;
            if (config == null || grid == null)
                return false;

            float ext = Mathf.Max(40f, extent);

            for (int a = 0; a < 160; a++)
            {
                float u = Hash01(seedSalt, a * 3 + 11, config.worldSeed + 8801);
                float v = Hash01(a * 7 + 5, seedSalt + 13, config.worldSeed + 8803);
                Vector2 p = anchorWorld + new Vector2((u - 0.5f) * 2f * ext, (v - 0.5f) * 2f * ext);
                Vector3Int cell = grid.WorldToCell(new Vector3(p.x, p.y, 0f));
                Vector2 center = (Vector2)grid.CellToWorld(cell) + (Vector2)grid.cellSize * 0.5f;

                if (IsInsideAnyKingCityInterior(center, 1f))
                    continue;

                cx = cell.x;
                cy = cell.y;
                return true;
            }

            return false;
        }

        private bool IsFootprintBlockedForWildSpawner(Vector2 world)
        {
            float probe = infiniteBackground != null ? Mathf.Max(0.14f, infiniteBackground.TileCellScale * 0.58f) : 0.22f;
            Collider2D[] hits = Physics2D.OverlapCircleAll(world, probe * 2.6f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D h = hits[i];
                if (h == null || h.isTrigger)
                    continue;

                string n = h.gameObject.name.ToLowerInvariant();
                if (n.Contains("portal"))
                    continue;

                if (h.CompareTag("Wall"))
                    return true;
                if (n.Contains("runtimekingcitywalls") || n.Contains("runtimewildwalls") || n.Contains("runtime") && n.Contains("river"))
                    return true;
            }

            return false;
        }

        private void BuildWildRivers()
        {
            if (riverTilemap == null || riverWaterTile == null || config == null || grid == null)
                return;

            int bands = Mathf.Max(0, config.wildRiverBandCount);
            float ext = Mathf.Max(48f, config.wildFeatureExtentFromIslands);

            for (int b = 0; b < bands; b++)
            {
                int salt = config.worldSeed + b * 151861;
                Vector2 anchor = PickWildFeatureAnchor(salt);
                if (!TryPickRiverStartCellAvoidingKingExits(salt, anchor, ext, out int cx, out int cy))
                    continue;

                float runF = Mathf.Lerp(config.wildRiverMinRunCells, config.wildRiverMaxRunCells, Hash01(b, 17, config.worldSeed + 9059));
                int run = Mathf.RoundToInt(runF);
                int hw = Mathf.Clamp(config.wildRiverHalfWidthCells, 0, 2);
                int bridgeEvery = Mathf.Max(8, config.wildRiverBridgeSpacingCells);

                bool horizontal = Hash01(b, 19, config.worldSeed + 9067) < 0.5f;
                int dx = horizontal ? (Hash01(b, 23, config.worldSeed + 9071) < 0.5f ? 1 : -1) : 0;
                int dy = horizontal ? 0 : (Hash01(b, 29, config.worldSeed + 9079) < 0.5f ? 1 : -1);

                int bendAccum = 0;
                int nextBendStep = (int)(4f + Hash01(b, 51, config.worldSeed + 3141) * 9f);

                for (int s = 0; s < run; s++)
                {
                    // Slow meander (not chunky jitter) so the strip stays “long and thin”.
                    if (s >= nextBendStep)
                    {
                        nextBendStep = s + (int)(5f + Hash01(b, s, config.worldSeed + 9199) * 11f);
                        int step = Hash01(b, s * 17 + 3, config.worldSeed + 9089) < 0.5f ? -1 : 1;
                        bendAccum = Mathf.Clamp(bendAccum + step, -2, 2);
                    }

                    int perp = Mathf.Clamp(bendAccum + Mathf.RoundToInt(Mathf.Sin(s * 0.047f + b) * 0.85f), -2, 2);

                    bool bridgeHere = bridgeEvery > 0 && s > 2 && s < run - 3 && (s % bridgeEvery == 0);

                    if (!bridgeHere)
                    {
                        for (int w = -hw; w <= hw; w++)
                        {
                            int wx = cx + (horizontal ? perp : w);
                            int wy = cy + (horizontal ? w : perp);
                            PaintRiverCell(wx, wy);
                        }
                    }

                    cx += dx;
                    cy += dy;

                    if (!IsRoughlyInWildExtent(cx, cy, anchor, ext * 1.45f))
                        break;
                }
            }
        }

        /// <summary>River start must sit on a legal water cell; avoids king interiors and south-gate exits (no teleport mid-river).</summary>
        private bool TryPickRiverStartCellAvoidingKingExits(int seedSalt, Vector2 anchorWorld, float extent, out int cx, out int cy)
        {
            for (int a = 0; a < 140; a++)
            {
                int pickSalt = seedSalt ^ (a * 152893 + 1337);
                if (!TryPickRandomWildGridCellNearAnchor(pickSalt, anchorWorld, extent, out cx, out cy))
                    continue;

                Vector2 c = CellCenterWorld(cx, cy);
                if (IsRiverBlockedNearKingCity(c))
                    continue;

                return true;
            }

            cx = cy = 0;
            return false;
        }

        private Vector2 CellCenterWorld(int cellX, int cellY)
        {
            return (Vector2)grid.CellToWorld(new Vector3Int(cellX, cellY, 0)) + (Vector2)grid.cellSize * 0.5f;
        }

        /// <summary>Keeps rivers from sealing or crossing the south gate approach / portal tongue for each king city.</summary>
        private bool IsRiverBlockedNearKingCity(Vector2 worldCenter)
        {
            if (IsInsideAnyKingCityInterior(worldCenter, 1.35f))
                return true;

            float cell = infiniteBackground != null ? Mathf.Max(0.01f, infiniteBackground.TileCellScale) : 1f;
            float extX = mazeW * cell * 0.5f;
            float extY = mazeH * cell * 0.5f;
            float padX = cell * 7f;
            float apronSouth = cell * 12f;
            float apronNorth = cell * 6f;

            for (int i = 0; i < 3; i++)
            {
                Vector2 kc = kingCityCentersWorld[i];
                Vector2 gateOut = GetKingCitySouthGateOutside((MonsterWorldKind)i);

                float gatePull = cell * 17f;
                if ((worldCenter - gateOut).sqrMagnitude <= gatePull * gatePull)
                    return true;

                float xMin = kc.x - extX - padX;
                float xMax = kc.x + extX + padX;
                float yMin = gateOut.y - apronSouth;
                float yMax = kc.y - extY + apronNorth;
                if (worldCenter.x >= xMin && worldCenter.x <= xMax && worldCenter.y >= yMin && worldCenter.y <= yMax)
                    return true;
            }

            return false;
        }

        private bool IsRoughlyInWildExtent(int wx, int cy, Vector2 anchorWorld, float ext)
        {
            Vector2 p = (Vector2)grid.CellToWorld(new Vector3Int(wx, cy, 0)) + (Vector2)grid.cellSize * 0.5f;
            return Mathf.Abs(p.x - anchorWorld.x) <= ext * 1.35f && Mathf.Abs(p.y - anchorWorld.y) <= ext * 1.35f;
        }

        private void PaintRiverCell(int wx, int wy)
        {
            Vector3Int c = new Vector3Int(wx, wy, 0);
            Vector2 center = (Vector2)grid.CellToWorld(c) + (Vector2)grid.cellSize * 0.5f;
            if (IsInsideAnyKingCityInterior(center, 0.7f))
                return;
            if (IsRiverBlockedNearKingCity(center))
                return;
            riverTilemap.SetTile(c, riverWaterTile);
        }

        private void BuildWildWallSegments()
        {
            if (wildWallTilemap == null || config == null || grid == null)
                return;

            Tile wildTile = GetOrCreateWildAccentWallTile();
            int n = Mathf.Max(0, config.wildWallSegmentCount);

            for (int i = 0; i < n; i++)
            {
                int pickSalt = config.worldSeed + i * 110437 + 5011;
                Vector2 anchor = PickWildFeatureAnchor(pickSalt);
                float ext = Mathf.Max(48f, config.wildFeatureExtentFromIslands);
                if (!TryPickRandomWildGridCellNearAnchor(pickSalt, anchor, ext, out int cx, out int cy))
                    continue;

                WildWallStrokeKind stroke = PickWildWallStrokeKindForSegment(i);
                int len = SampleWildWallLength(i, stroke);
                bool horizontal = Hash01(i, 37, config.worldSeed + 10111) < 0.5f;
                int dx = horizontal ? 1 : 0;
                int dy = horizontal ? 0 : 1;
                if (Hash01(i, 41, config.worldSeed + 10127) < 0.5f)
                {
                    dx = -dx;
                    dy = -dy;
                }

                for (int s = 0; s < len; s++)
                {
                    int tx = cx + dx * s;
                    int ty = cy + dy * s;
                    Vector2 wcenter = (Vector2)grid.CellToWorld(new Vector3Int(tx, ty, 0)) + (Vector2)grid.cellSize * 0.5f;
                    if (IsInsideAnyKingCityInterior(wcenter, 0.55f))
                        continue;
                    wildWallTilemap.SetTile(new Vector3Int(tx, ty, 0), wildTile);
                }
            }
        }

        private enum WildWallStrokeKind { Short, Long, Bastion }

        private WildWallStrokeKind PickWildWallStrokeKindForSegment(int index)
        {
            float r = Hash01(index, 777, config.worldSeed + 22103);
            if (r < 0.36f)
                return WildWallStrokeKind.Long;
            if (r < 0.56f)
                return WildWallStrokeKind.Bastion;
            return WildWallStrokeKind.Short;
        }

        private int SampleWildWallLength(int index, WildWallStrokeKind stroke)
        {
            float t = Hash01(index, 31, config.worldSeed + 10103);
            float lenF;
            switch (stroke)
            {
                case WildWallStrokeKind.Long:
                    lenF = Mathf.Lerp(config.wildWallMaxLenCells * 0.55f, config.wildWallMaxLenCells, t);
                    break;
                case WildWallStrokeKind.Bastion:
                    lenF = Mathf.Lerp(config.wildWallMinLenCells * 1.1f, config.wildWallMaxLenCells * 0.92f, t);
                    break;
                default:
                    lenF = Mathf.Lerp(config.wildWallMinLenCells, config.wildWallMaxLenCells * 0.55f, t);
                    break;
            }

            return Mathf.Max(2, Mathf.RoundToInt(lenF));
        }

        private void BuildWildMonsterSpawners()
        {
            if (spawnerRoot == null || config == null || grid == null)
                return;

            int n = Mathf.Max(0, config.wildMonsterSpawnerCount);

            for (int i = 0; i < n; i++)
            {
                for (int a = 0; a < 72; a++)
                {
                    if (!TryPickRandomWildGridCell(config.worldSeed + 230011 + i * 9973 + a, out int cx, out int cy))
                        break;

                    Vector2 world = (Vector2)grid.CellToWorld(new Vector3Int(cx, cy, 0)) + (Vector2)grid.cellSize * 0.5f;

                    if (IsFootprintBlockedForWildSpawner(world))
                        continue;

                    GameObject go = new GameObject($"WildMonsterSpawner_{i}");
                    go.transform.SetParent(spawnerRoot, false);
                    go.transform.position = world;

                    var cage = go.AddComponent<MonsterSpawnerCage>();
                    cage.Configure(
                        config.wildSpawnerHp,
                        config.wildSpawnerSpawnInterval,
                        config.wildSpawnerSpawnInnerRadius,
                        config.wildSpawnerSpawnOuterRadius);
                    break;
                }
            }
        }

        private void BuildWorldPortals()
        {
            if (grid == null || infiniteBackground == null)
                return;

            EnsurePortalRoot();
            MonsterWorldKind[] worlds =
            {
                MonsterWorldKind.Fire,
                MonsterWorldKind.Grass,
                MonsterWorldKind.Ice
            };
            float cell = Mathf.Max(0.2f, infiniteBackground.TileCellScale);
            float sideOffset = cell * 2.45f;
            float frontOffset = cell * 1.05f;
            float destinationForwardOffset = cell * 1.35f;

            for (int i = 0; i < worlds.Length; i++)
            {
                MonsterWorldKind source = worlds[i];
                Vector2 sourceGate = GetKingCitySouthGateOutside(source);

                int localIndex = 0;
                for (int j = 0; j < worlds.Length; j++)
                {
                    MonsterWorldKind target = worlds[j];
                    if (target == source)
                        continue;

                    float xSign = localIndex == 0 ? -1f : 1f;
                    localIndex++;

                    Vector2 spawn = sourceGate + Vector2.right * (sideOffset * xSign) + Vector2.down * frontOffset;
                    Vector2 destination = GetKingCitySouthGateOutside(target) + Vector2.down * destinationForwardOffset;

                    GameObject portalGo = new GameObject($"Portal_{source}_to_{target}");
                    portalGo.transform.SetParent(portalRoot, false);
                    portalGo.transform.position = new Vector3(spawn.x, spawn.y, 0f);
                    portalGo.transform.localScale = Vector3.one * (cell * 1.22f);

                    WorldPortal portal = portalGo.AddComponent<WorldPortal>();
                    portal.Configure(this, source, target, ColorForWorld(target));
                    portal.SetFixedDestination(destination);
                }
            }
        }

        private Vector2 GetKingCitySouthGateOutside(MonsterWorldKind world)
        {
            int idx = (int)world;
            Vector2 center = kingCityCentersWorld[idx];
            float cell = infiniteBackground != null ? Mathf.Max(0.01f, infiniteBackground.TileCellScale) : 1f;
            float extY = mazeH * cell * 0.5f;
            float outside = Mathf.Max(1.05f, 1.25f) * cell;
            return center + new Vector2(0f, -(extY + outside));
        }

        private void EnsurePortalRoot()
        {
            Transform parent = grid != null ? grid.transform : transform;
            Transform existing = parent.Find("RuntimeWorldPortals");
            if (existing != null)
                Destroy(existing.gameObject);

            GameObject root = new GameObject("RuntimeWorldPortals");
            root.transform.SetParent(parent, false);
            portalRoot = root.transform;
        }

        private Vector2 PickPortalPosition(MonsterWorldKind source, List<Vector2> taken, float minSpacing, int nonce)
        {
            return PickPortalPosition(source, taken, minSpacing, nonce, 0, 1);
        }

        private Vector2 PickPortalPosition(MonsterWorldKind source, List<Vector2> taken, float minSpacing, int nonce, int slotIndex, int slotCount)
        {
            float probeRadius = Mathf.Max(0.12f, infiniteBackground.TileCellScale * 0.48f);
            int blockedMask = LayerMask.GetMask("Wall", "Walls", "Obstacle", "Obstacles", "RuntimeKingCityWalls");

            int idx = (int)source;
            Vector2 center = kingCityCentersWorld[idx];
            float cell = Mathf.Max(0.01f, infiniteBackground.TileCellScale);
            float extX = mazeW * cell * 0.5f;
            float extY = mazeH * cell * 0.5f;
            float halfExtent = Mathf.Max(extX, extY);
            float innerRadius = halfExtent + Mathf.Max(2f, config != null ? config.spawnRingInnerCellOffset : 2f) * cell;
            float outerRadius = innerRadius + Mathf.Max(8f, config != null ? config.spawnRingThicknessCells : 8f) * cell;
            float thickness = Mathf.Max(cell * 2f, outerRadius - innerRadius);

            int safeSlotCount = Mathf.Max(1, slotCount);
            int safeSlotIndex = Mathf.Clamp(slotIndex, 0, safeSlotCount - 1);
            float angleStep = (Mathf.PI * 2f) / safeSlotCount;
            float terrainPhase = Hash01(idx * 19 + 7, safeSlotCount * 23 + 11, (config != null ? config.worldSeed : 0) + 4311) * Mathf.PI * 2f;

            // Strict sector partition: each slot owns one angular sector and gets one portal.
            float sectorStart = terrainPhase + safeSlotIndex * angleStep;
            float sectorEnd = sectorStart + angleStep;
            float sectorMid = (sectorStart + sectorEnd) * 0.5f;
            float anglePad = Mathf.Min(angleStep * 0.18f, 0.12f);

            int laneCount = Mathf.Clamp(Mathf.RoundToInt(thickness / Mathf.Max(cell * 1.1f, 0.001f)), 2, 8);
            int lane = safeSlotIndex % laneCount;

            float laneInner = innerRadius + (lane / (float)laneCount) * thickness;
            float laneOuter = innerRadius + ((lane + 1f) / laneCount) * thickness;
            float radialPad = Mathf.Min(cell * 0.4f, (laneOuter - laneInner) * 0.32f);
            laneInner = Mathf.Min(laneInner + radialPad, outerRadius);
            laneOuter = Mathf.Max(laneOuter - radialPad, innerRadius);
            if (laneOuter < laneInner)
            {
                float collapsed = Mathf.Clamp((laneInner + laneOuter) * 0.5f, innerRadius, outerRadius);
                laneInner = collapsed;
                laneOuter = collapsed;
            }

            // Pass 1: sample only inside the slot-owned sector and lane.
            for (int attempt = 0; attempt < 56; attempt++)
            {
                float tAng = Hash01(nonce + attempt * 17, idx * 41 + 3, (config != null ? config.worldSeed : 0) + 8123);
                float tRad = Hash01(idx * 73 + 7, nonce + attempt * 29, (config != null ? config.worldSeed : 0) + 9911);

                float ang = Mathf.Lerp(sectorStart + anglePad, sectorEnd - anglePad, tAng);
                float r = Mathf.Lerp(laneInner, laneOuter, tRad);
                Vector2 p = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;

                if (GetWorldAtWorldPosition(p) != source)
                    continue;
                if (IsInsideAnyKingCityInterior(p, 0.35f))
                    continue;
                if (blockedMask != 0 && Physics2D.OverlapCircle(p, probeRadius, blockedMask) != null)
                    continue;
                if (IsTooCloseToTaken(p, taken, minSpacing))
                    continue;

                return p;
            }

            // Pass 2: deterministic points on the same sector mid-line.
            for (int step = 0; step < 16; step++)
            {
                float t = (step + 0.5f) / 16f;
                float r = Mathf.Lerp(laneInner, laneOuter, t);
                Vector2 p = center + new Vector2(Mathf.Cos(sectorMid), Mathf.Sin(sectorMid)) * r;
                if (GetWorldAtWorldPosition(p) != source)
                    continue;
                if (IsInsideAnyKingCityInterior(p, 0.35f))
                    continue;
                if (blockedMask != 0 && Physics2D.OverlapCircle(p, probeRadius, blockedMask) != null)
                    continue;
                if (IsTooCloseToTaken(p, taken, minSpacing))
                    continue;
                return p;
            }

            // Final fallback stays in the same sector (no cross-sector stealing).
            float fallbackR = Mathf.Clamp((laneInner + laneOuter) * 0.5f, innerRadius, outerRadius);
            return center + new Vector2(Mathf.Cos(sectorMid), Mathf.Sin(sectorMid)) * fallbackR;
        }

        private static bool IsTooCloseToTaken(Vector2 position, List<Vector2> taken, float minSpacing)
        {
            float minSpacingSqr = minSpacing * minSpacing;
            for (int i = 0; i < taken.Count; i++)
            {
                if ((position - taken[i]).sqrMagnitude < minSpacingSqr)
                    return true;
            }

            return false;
        }

        private static Color ColorForWorld(MonsterWorldKind world)
        {
            switch (world)
            {
                case MonsterWorldKind.Grass:
                    return new Color(0.2f, 0.88f, 0.28f, 1f);
                case MonsterWorldKind.Ice:
                    return new Color(0.95f, 0.95f, 0.95f, 1f);
                default:
                    return new Color(0.92f, 0.2f, 0.17f, 1f);
            }
        }
    }
}

