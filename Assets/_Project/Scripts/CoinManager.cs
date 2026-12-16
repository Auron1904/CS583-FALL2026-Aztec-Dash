using UnityEngine;
using TMPro;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    public TMP_Text coinCounterText;

    private const string CoinSaveKey = "TotalGoldCoins";

    private int coins = 0;
    private int runCoins = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Load previously saved coins
        coins = PlayerPrefs.GetInt(CoinSaveKey, 0);
        runCoins = 0;
    }

    void Start()
    {
        UpdateCoinUI();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        // Double coins while Golden Fortune is active
        if (BlessingManager.Instance != null &&
            BlessingManager.Instance.IsGoldenFortuneActive)
        {
            amount *= 2;
        }

        coins += amount;
        runCoins += amount;

        SaveCoins();
        UpdateCoinUI();
    }

    public int GetCoins()
    {
        return coins;
    }

    public int GetRunCoins()
    {
        return runCoins;
    }

    public bool CanAfford(int amount)
    {
        return amount > 0 && coins >= amount;
    }

    public bool SpendCoins(int amount)
    {
        if (!CanAfford(amount))
            return false;

        coins -= amount;

        SaveCoins();
        UpdateCoinUI();

        return true;
    }

    public void ResetRunCoins()
    {
        runCoins = 0;
    }

    private void SaveCoins()
    {
        PlayerPrefs.SetInt(CoinSaveKey, coins);
        PlayerPrefs.Save();
    }

    void UpdateCoinUI()
    {
        if (coinCounterText != null)
        {
            coinCounterText.text = "Coins: " + coins;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}