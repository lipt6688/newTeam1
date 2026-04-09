using UnityEngine;

namespace Vampire
{
    [CreateAssetMenu(fileName = "WorldMap", menuName = "Vampire/World Map Config", order = 2)]
    public class WorldMapConfig : ScriptableObject
    {
        [Header("Determinism")]
        public int worldSeed = 424242;

        [Header("Islands (world space)")]
        public Vector2 fireIslandCenter = new Vector2(0f, 0f);
        public Vector2 grassIslandCenter = new Vector2(200f, 0f);
        public Vector2 iceIslandCenter = new Vector2(100f, 173f);

        [Tooltip("Distance scaling for island ownership comparisons (world units).")]
        public float islandInfluenceScale = 140f;

        [Tooltip("Edge jitter magnitude in world units (stable hash).")]
        public float islandEdgeNoise = 14f;

        [Header("King city maze (odd sizes, >= 11)")]
        public int mazeWidthCells = 31;
        public int mazeHeightCells = 31;

        [Tooltip("Offset king city from island center (world units).")]
        public float kingCityOffsetFromIsland = 18f;

        [Header("Monster spawn ring (around maze outer wall)")]
        public float spawnRingInnerCellOffset = 3f;
        public float spawnRingThicknessCells = 12f;

        [Header("Wall (gameplay)")]
        public int wallDisplayHp = 999999;

        [Header("Wild rivers (thin long streams; log bridges span entire width)")]
        [Tooltip("Number of long river polylines (each one is one continuous strip).")]
        public int wildRiverBandCount = 14;
        [Min(24)] public int wildRiverMinRunCells = 110;
        [Min(24)] public int wildRiverMaxRunCells = 260;
        [Range(0, 2)] public int wildRiverHalfWidthCells = 1;
        [Tooltip("Roughly one land bridge (1 cell along the river) every this many steps along the flow.")]
        [Min(8)] public int wildRiverBridgeSpacingCells = 32;
        [Tooltip("Radius around each island anchor where wild features are sampled.")]
        public float wildFeatureExtentFromIslands = 320f;

        [Header("Wild wall segments (reuse king wall tiles / collision)")]
        public int wildWallSegmentCount = 140;
        [Min(2)] public int wildWallMinLenCells = 22;
        [Min(2)] public int wildWallMaxLenCells = 72;

        [Header("Wild monster spawner cages")]
        public int wildMonsterSpawnerCount = 36;
        [Min(10f)] public float wildSpawnerHp = 240f;
        [Min(0.5f)] public float wildSpawnerSpawnInterval = 3.25f;
        [Min(0.2f)] public float wildSpawnerSpawnInnerRadius = 1.05f;
        [Min(0.5f)] public float wildSpawnerSpawnOuterRadius = 3.4f;

        /// <summary>
        /// Clamps wild terrain to supported ranges so old assets/scenes cannot resurrect fat square rivers.
        /// Called from <see cref="WorldMapCoordinator.Rebuild"/>; does not replace values that are already in range.
        /// </summary>
        public void SanitizeWildGenerationFields()
        {
            wildRiverHalfWidthCells = Mathf.Clamp(wildRiverHalfWidthCells, 0, 2);
            wildRiverBandCount = Mathf.Clamp(wildRiverBandCount, 4, 48);
            wildRiverMinRunCells = Mathf.Max(24, wildRiverMinRunCells);
            wildRiverMaxRunCells = Mathf.Max(wildRiverMinRunCells + 4, wildRiverMaxRunCells);
            wildRiverBridgeSpacingCells = Mathf.Max(8, wildRiverBridgeSpacingCells);
            wildFeatureExtentFromIslands = Mathf.Max(80f, wildFeatureExtentFromIslands);
            wildWallSegmentCount = Mathf.Clamp(wildWallSegmentCount, 0, 220);
            wildWallMinLenCells = Mathf.Max(2, wildWallMinLenCells);
            wildWallMaxLenCells = Mathf.Max(wildWallMinLenCells, wildWallMaxLenCells);
            wildMonsterSpawnerCount = Mathf.Clamp(wildMonsterSpawnerCount, 0, 80);
        }

        /// <summary>If a serialized asset still has legacy “fat patch river” tuning, copy current shipped defaults.</summary>
        public void UpgradeLegacyWildTerrainIfNeeded()
        {
            bool legacyFatRiver = wildRiverHalfWidthCells > 2 || wildRiverBandCount > 24 || wildRiverMinRunCells < 90;
            if (!legacyFatRiver)
                return;

            wildRiverBandCount = 14;
            wildRiverMinRunCells = 110;
            wildRiverMaxRunCells = 260;
            wildRiverHalfWidthCells = 1;
            wildRiverBridgeSpacingCells = 32;
            wildFeatureExtentFromIslands = 320f;
            wildWallSegmentCount = 140;
            wildWallMinLenCells = 22;
            wildWallMaxLenCells = 72;
            wildMonsterSpawnerCount = 36;
            wildSpawnerHp = 240f;
            wildSpawnerSpawnInterval = 3.25f;
            wildSpawnerSpawnInnerRadius = 1.05f;
            wildSpawnerSpawnOuterRadius = 3.4f;
        }
    }
}
