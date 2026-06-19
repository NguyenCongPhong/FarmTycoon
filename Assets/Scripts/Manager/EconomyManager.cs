using UnityEngine;
using System;

/// <summary>
/// Quản lý tiền tệ toàn cục, hỗ trợ số lớn qua BigNumber (xem BigNumber.cs).
/// Mọi nơi cộng/trừ tiền (Plant, Customer, ManagerUpgrade) đều đi qua đây.
/// </summary>
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [SerializeField] private double startingCoins = 0;

    private BigNumber coins;

    public event Action<BigNumber> OnCoinsChanged;

    public BigNumber Coins => coins;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadCoins();
    }

    public void AddCoins(float amount) => AddCoins(new BigNumber(amount));

    public void AddCoins(BigNumber amount)
    {
        if (amount.Mantissa <= 0) return;
        coins = coins + amount;
        OnCoinsChanged?.Invoke(coins);
        SaveCoins();
    }

    public bool HasEnoughCoins(float amount) => coins >= new BigNumber(amount);
    public bool HasEnoughCoins(BigNumber amount) => coins >= amount;

    public bool SpendCoins(float amount) => SpendCoins(new BigNumber(amount));

    public bool SpendCoins(BigNumber amount)
    {
        if (coins < amount) return false;
        coins = coins - amount;
        OnCoinsChanged?.Invoke(coins);
        SaveCoins();
        return true;
    }

    private const string SAVE_KEY = "farm_coins";

    private void SaveCoins()
    {
        PlayerPrefs.SetString(SAVE_KEY, coins.Serialize());
        PlayerPrefs.Save();
    }

    private void LoadCoins()
    {
        coins = PlayerPrefs.HasKey(SAVE_KEY)
            ? BigNumber.Deserialize(PlayerPrefs.GetString(SAVE_KEY))
            : new BigNumber(startingCoins);
    }
}