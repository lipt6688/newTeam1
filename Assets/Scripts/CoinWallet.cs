using UnityEngine;

/// <summary>
/// 局内金币与花费管理。
/// </summary>
public class CoinWallet : MonoBehaviour
{
    public static CoinWallet Instance { get; private set; }

    private int _coins;
    private bool _locked;

    public int Coins => _coins;
    public bool Locked => _locked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetLocked(bool locked)
    {
        _locked = locked;
    }

    public void SetShopOpen(bool open)
    {
    }

    public void AdvanceMilestone()
    {
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;
        if (_locked)
            return;
        _coins += amount;
        CoinHud.Refresh(_coins);
        GameplayHintOverlay.NotifyCoinCount(_coins);
    }

    public bool TrySpend(int amount)
    {
        if (_locked)
            return false;
        if (amount > _coins || amount < 0)
            return false;
        _coins -= amount;
        CoinHud.Refresh(_coins);
        return true;
    }
}
