using UnityEngine;

namespace Vampire
{
    public static class DropCounterBoard
    {
        private const string LegacyPanelName = "DropCounterBoard";
        private const int BaseExpPerPlayerLevel = 20;
        private const int ExpPerLevelReductionStep = 5;
        private const int MaxExpPerLevelReductionPurchases = 3;
        private const int MinExpPerPlayerLevel = 5;
        private static int expCollected;
        private static int coinsCollected;
        private static int playerLevel = 1;
        private static int expPerLevelReductionPurchases;
        private static bool locked;

        public static int ExpCollected => expCollected;
        public static int CoinsCollected => coinsCollected;
        public static int PlayerLevel => playerLevel;
        public static int ExpPerLevelReductionPurchases => expPerLevelReductionPurchases;
        public static int MaxExpPerLevelReductionPurchasesCount => MaxExpPerLevelReductionPurchases;
        public static int CurrentExpPerPlayerLevel => Mathf.Max(MinExpPerPlayerLevel, BaseExpPerPlayerLevel - expPerLevelReductionPurchases * ExpPerLevelReductionStep);

        public static void ResetSessionCounters()
        {
            locked = false;
            expCollected = 0;
            coinsCollected = 0;
            playerLevel = 1;
            expPerLevelReductionPurchases = 0;
            PlayerSkillCooldownTuning.ResetSession();
            RemoveLegacyTopBoard();
            CoinHud.SetSessionExp(expCollected);
        }

        public static void SetLocked(bool isLocked)
        {
            locked = isLocked;
        }

        public static void AddExp(int amount)
        {
            if (amount <= 0)
                return;
            if (locked)
                return;

            expCollected += amount;
            if (expCollected >= CurrentExpPerPlayerLevel)
            {
                playerLevel = Mathf.Max(1, playerLevel + 1);
                expCollected = 0;
                ApplyPlayerLevelUpBenefits();
            }

            CoinHud.SetSessionExp(expCollected);
        }

        public static bool TryReduceExpPerLevelRequirement()
        {
            if (expPerLevelReductionPurchases >= MaxExpPerLevelReductionPurchases)
                return false;

            expPerLevelReductionPurchases++;
            if (expCollected >= CurrentExpPerPlayerLevel)
            {
                playerLevel = Mathf.Max(1, playerLevel + 1);
                expCollected = 0;
                ApplyPlayerLevelUpBenefits();
            }

            CoinHud.SetSessionExp(expCollected);
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0)
                return;
            if (locked)
                return;

            coinsCollected += amount;
        }

        private static void RemoveLegacyTopBoard()
        {
            GameObject legacyPanel = GameObject.Find(LegacyPanelName);
            if (legacyPanel != null)
                Object.Destroy(legacyPanel);
        }

        private static void ApplyPlayerLevelUpBenefits()
        {
            global::PlayerHealth playerHealth = Object.FindObjectOfType<global::PlayerHealth>();
            if (playerHealth != null)
                playerHealth.AddMaxHp(100, 100);

            global::PlayerAttack playerAttack = Object.FindObjectOfType<global::PlayerAttack>();
            if (playerAttack != null)
                playerAttack.ApplyOwnedWeaponLevelUpDamageBonus(1.1f);
        }
    }
}
