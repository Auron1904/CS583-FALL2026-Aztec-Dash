using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    [Header("Player Reference")]
    public PlayerController player;

    // NEW: Temple Manager reference
    [Header("Temple Reference")]
    public TempleManager templeManager;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TMP_Text runCoinsText;
    public TMP_Text totalCoinsText;

    [Header("Buttons")]
    public Button continueRunButton;
    public Button startNewRunButton;
    public Button templeOfBlessingsButton;

    [Header("Revival Settings")]
    public int revivalCost = 150;

    [Header("Game Over Settings")]
    public float gameOverDelay = 1.5f;

    private bool revivalUsed = false;
    private bool gameOverActive = false;

    void Start()
    {
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (player != null)
            player.OnPlayerDied += HandlePlayerDeath;

        if (continueRunButton != null)
            continueRunButton.onClick.AddListener(ContinueRun);

        if (startNewRunButton != null)
            startNewRunButton.onClick.AddListener(StartNewRun);

        if (templeOfBlessingsButton != null)
            templeOfBlessingsButton.onClick.AddListener(OpenTemple);
    }

    void HandlePlayerDeath()
    {
        if (gameOverActive)
            return;

        gameOverActive = true;

        Invoke(nameof(ShowGameOver), gameOverDelay);
    }

    void ShowGameOver()
    {
        Time.timeScale = 0f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        UpdateGameOverUI();
    }

    public void UpdateGameOverUI()
    {
        CoinManager coins = CoinManager.Instance;

        if (coins == null)
        {
            if (continueRunButton != null)
                continueRunButton.interactable = false;

            return;
        }

        if (runCoinsText != null)
        {
            runCoinsText.text =
                "Coins Collected: " + coins.GetRunCoins();
        }

        if (totalCoinsText != null)
        {
            totalCoinsText.text =
                "Total Balance: " + coins.GetCoins();
        }

        if (continueRunButton != null)
        {
            continueRunButton.interactable =
                !revivalUsed &&
                coins.CanAfford(revivalCost);
        }
    }

    public void ContinueRun()
    {
        if (!gameOverActive || revivalUsed)
            return;

        if (player == null || !player.IsDead)
            return;

        CoinManager coins = CoinManager.Instance;

        if (coins == null)
            return;

        if (!coins.CanAfford(revivalCost))
        {
            Debug.Log("Not enough coins to revive!");
            return;
        }

        // Only charge the player if revival succeeds.
        if (!player.TryRevive())
        {
            Debug.LogWarning("Revival failed. No coins were spent.");
            return;
        }

        coins.SpendCoins(revivalCost);

        // Prevent another revival during this run.
        revivalUsed = true;
        gameOverActive = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Resume gameplay.
        Time.timeScale = 1f;

        Debug.Log(
            "Run continued! " +
            revivalCost +
            " coins spent."
        );
    }

    public void StartNewRun()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // UPDATED: Open the Temple of Blessings
    public void OpenTemple()
    {
        if (templeManager != null)
            templeManager.OpenTemple();
    }

    void OnDestroy()
    {
        if (player != null)
            player.OnPlayerDied -= HandlePlayerDeath;

        if (continueRunButton != null)
            continueRunButton.onClick.RemoveListener(ContinueRun);

        if (startNewRunButton != null)
            startNewRunButton.onClick.RemoveListener(StartNewRun);

        if (templeOfBlessingsButton != null)
            templeOfBlessingsButton.onClick.RemoveListener(OpenTemple);
    }
}