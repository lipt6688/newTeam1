using UnityEngine;

namespace Vampire
{
    public static class WorldLevelRuntime
    {
        private const float BaseWorldLevel = 1f;
        private const float SecondsPerStep = 12f;
        private const float WorldLevelStep = 0.12f;

        /// <summary>Multiplies enemy outgoing damage (projectiles, melee contact, hazards scaled through this path).</summary>
        private const float EnemyDamageMultiplier = 1.7f;

        /// <summary>Multiplies monster max HP from blueprint + buffs.</summary>
        private const float MonsterHealthMultiplier = 1.15f;

        private static float elapsedLevelTime;

        public static float CurrentLevel { get; private set; } = BaseWorldLevel;

        public static void Reset()
        {
            elapsedLevelTime = 0f;
            CurrentLevel = BaseWorldLevel;
        }

        public static void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            elapsedLevelTime += deltaTime;
            int steps = Mathf.FloorToInt(elapsedLevelTime / SecondsPerStep);
            CurrentLevel = BaseWorldLevel + steps * WorldLevelStep;
        }

        public static float ScaleDamage(float rawDamage)
        {
            float damage = Mathf.Max(1f, rawDamage);
            return damage * Mathf.Max(BaseWorldLevel, CurrentLevel) * EnemyDamageMultiplier;
        }

        public static int ScaleDamageToInt(float rawDamage)
        {
            return Mathf.Max(1, Mathf.RoundToInt(ScaleDamage(rawDamage)));
        }

        public static float ScaleHealth(float rawHealth)
        {
            float health = Mathf.Max(1f, rawHealth);
            return health * Mathf.Max(BaseWorldLevel, CurrentLevel) * MonsterHealthMultiplier;
        }
    }
}