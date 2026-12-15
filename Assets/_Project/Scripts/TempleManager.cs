using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TempleManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject templePanel;
    public GameObject gameOverPanel;

    [Header("Temple UI")]
    public TMP_Text templeBalanceText;
    public Button templeBackButton;

    [Header("Purchase Buttons")]
    public Button buyEternalBlessingButton;
    public Button buyDivineBlessingButton;
    public Button buyGoldenMagnetButton;
    public Button buyGoldenFortuneButton;

    [Header("Purchase Button Texts")]
    public TMP_Text buyEternalBlessingText;
    public TMP_Text buyDivineBlessingText;
    public TMP_Text buyGoldenMagnetText;
    public TMP_Text buyGoldenFortuneText;

    void Start()
    {
        if (templePanel != null)
            templePanel.SetActive(false);

        if (templeBackButton != null)
            templeBackButton.onClick.AddListener(CloseTemple);

        buyEternalBlessingButton.onClick.AddListener(
            () => BuyBlessing(
                BlessingManager.BlessingType.EternalBlessing));

        buyDivineBlessingButton.onClick.AddListener(
            () => BuyBlessing(
                BlessingManager.BlessingType.DivineBlessing));

        buyGoldenMagnetButton.onClick.AddListener(
            () => BuyBlessing(
                BlessingManager.BlessingType.GoldenMagnet));

        buyGoldenFortuneButton.onClick.AddListener(
            () => BuyBlessing(
                BlessingManager.BlessingType.GoldenFortune));
    }

    public void OpenTemple()
    {
        Time.timeScale = 0f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (templePanel != null)
            templePanel.SetActive(true);

        RefreshShop();
    }

    public void CloseTemple()
    {
        if (templePanel != null)
            templePanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        Time.timeScale = 0f;

        GameOverManager gameOverManager =
            FindFirstObjectByType<GameOverManager>();

        if (gameOverManager != null)
            gameOverManager.UpdateGameOverUI();
    }

    public void UpdateBalance()
    {
        if (CoinManager.Instance != null &&
            templeBalanceText != null)
        {
            templeBalanceText.text =
                "Available Gold: " +
                CoinManager.Instance.GetCoins();
        }
    }

    void BuyBlessing(BlessingManager.BlessingType blessing)
    {
        if (BlessingManager.Instance == null)
            return;

        BlessingManager.Instance.PurchaseBlessing(blessing);

        RefreshShop();
    }

    void RefreshShop()
    {
        UpdateBalance();

        UpdatePurchaseButton(
            BlessingManager.BlessingType.EternalBlessing,
            buyEternalBlessingButton,
            buyEternalBlessingText
        );

        UpdatePurchaseButton(
            BlessingManager.BlessingType.DivineBlessing,
            buyDivineBlessingButton,
            buyDivineBlessingText
        );

        UpdatePurchaseButton(
            BlessingManager.BlessingType.GoldenMagnet,
            buyGoldenMagnetButton,
            buyGoldenMagnetText
        );

        UpdatePurchaseButton(
            BlessingManager.BlessingType.GoldenFortune,
            buyGoldenFortuneButton,
            buyGoldenFortuneText
        );
    }

    void UpdatePurchaseButton(
        BlessingManager.BlessingType blessing,
        Button button,
        TMP_Text buttonText)
    {
        if (BlessingManager.Instance == null ||
            CoinManager.Instance == null ||
            button == null ||
            buttonText == null)
            return;

        bool purchased =
            BlessingManager.Instance.IsPurchased(blessing);

        int price =
            BlessingManager.Instance.GetPrice(blessing);

        if (purchased)
        {
            buttonText.text = "PURCHASED";
            button.interactable = false;
        }
        else
        {
            buttonText.text = "BUY — " + price + " Coins";

            button.interactable =
                CoinManager.Instance.CanAfford(price);
        }
    }

    void OnDestroy()
    {
        if (templeBackButton != null)
            templeBackButton.onClick.RemoveListener(CloseTemple);
    }
}