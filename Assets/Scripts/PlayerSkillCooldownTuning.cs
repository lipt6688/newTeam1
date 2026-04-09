using UnityEngine;

public static class PlayerSkillCooldownTuning
{
    private const float BaseCooldownSeconds = 35f;
    private const float CooldownReductionStepSeconds = 5f;
    private const int MaxUpgradeCount = 3;
    private const float MinCooldownSeconds = 5f;

    private static int upgradeCount;

    public static int UpgradeCount => upgradeCount;
    public static int UpgradeMaxCount => MaxUpgradeCount;

    public static float CurrentCooldownSeconds
    {
        get
        {
            float reduced = BaseCooldownSeconds - upgradeCount * CooldownReductionStepSeconds;
            return Mathf.Max(MinCooldownSeconds, reduced);
        }
    }

    public static bool TryPurchaseUpgrade(out float oldCooldownSeconds, out float newCooldownSeconds)
    {
        oldCooldownSeconds = CurrentCooldownSeconds;
        if (upgradeCount >= MaxUpgradeCount)
        {
            newCooldownSeconds = oldCooldownSeconds;
            return false;
        }

        upgradeCount++;
        newCooldownSeconds = CurrentCooldownSeconds;
        return true;
    }

    public static void ResetSession()
    {
        upgradeCount = 0;
    }
}
