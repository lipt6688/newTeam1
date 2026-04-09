using UnityEngine;
using Vampire;

public class CheatCodeController : MonoBehaviour
{
    private const string InfCoinCode = "inf coin";
    private const string KillAllCode = "kill all";
    private const string KillBossCode = "kill boss";
    private const int MaxBufferLength = 64;

    private string inputBuffer = string.Empty;

    private void Update()
    {
        if (UIManager.instance != null && UIManager.instance.IsGameOver)
            return;

        string typed = Input.inputString;
        if (string.IsNullOrEmpty(typed))
            return;

        for (int i = 0; i < typed.Length; i++)
        {
            char c = char.ToLowerInvariant(typed[i]);
            if (char.IsControl(c))
                continue;

            inputBuffer += c;
            if (inputBuffer.Length > MaxBufferLength)
                inputBuffer = inputBuffer.Substring(inputBuffer.Length - MaxBufferLength);
        }

        if (TryConsumeCode(InfCoinCode))
        {
            if (CoinWallet.Instance != null)
            {
                CoinWallet.Instance.AddCoins(9999);
                GameplayHintOverlay.ShowHint("Cheat: +9999 Coins", 2.6f);
            }
            return;
        }

        if (TryConsumeCode(KillAllCode))
        {
            EntityManager entityManager = FindObjectOfType<EntityManager>();
            if (entityManager != null)
            {
                entityManager.KillAllMonsters();
                GameplayHintOverlay.ShowHint("Cheat: Killed all non-boss monsters", 2.6f);
            }
            return;
        }

        if (TryConsumeCode(KillBossCode))
        {
            if (UIManager.instance != null)
            {
                UIManager.instance.ShowVictory("Cheat Victory!");
            }
        }
    }

    private bool TryConsumeCode(string code)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(inputBuffer))
            return false;

        if (!inputBuffer.EndsWith(code))
            return false;

        inputBuffer = string.Empty;
        return true;
    }
}
