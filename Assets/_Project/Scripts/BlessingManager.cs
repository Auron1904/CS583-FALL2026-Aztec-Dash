using UnityEngine;
using UnityEngine.InputSystem;
public class BlessingManager : MonoBehaviour
{
    public static BlessingManager Instance { get; private set; }

    public enum BlessingType
    {
        EternalBlessing,
        DivineBlessing,
        GoldenMagnet,
        GoldenFortune
    }

    [Header("Golden Magnet Settings")]
    public float goldenMagnetDuration = 30f;
    public float magnetRadius = 8f;
    public float magnetSpeed = 20f;

    [Header("Golden Fortune Settings")]
    public float goldenFortuneDuration = 30f;

    [Header("Eternal Blessing Settings")]
    public float eternalBlessingDuration = 60f;
    public Key eternalBlessingKey = Key.Q;

    [Header("Divine Blessing Settings")]
    public float divineBlessingDuration = 60f;
    public Key divineBlessingKey = Key.E;

    private float magnetRemainingTime = 0f;
    private float fortuneRemainingTime = 0f;
    private float eternalRemainingTime = 0f;
    private float divineRemainingTime = 0f;

    // Golden Magnet
    public bool IsGoldenMagnetActive =>
        magnetRemainingTime > 0f;

    public float MagnetRemainingTime =>
        magnetRemainingTime;

    // Golden Fortune
    public bool IsGoldenFortuneActive =>
        fortuneRemainingTime > 0f;

    public float FortuneRemainingTime =>
        fortuneRemainingTime;

    // Eternal Blessing
    public bool IsEternalBlessingActive =>
        eternalRemainingTime > 0f;

    public float EternalRemainingTime =>
        eternalRemainingTime;

    public bool IsEternalBlessingReady =>
        IsPurchased(BlessingType.EternalBlessing) &&
        !IsEternalBlessingActive;

    // Divine Blessing
    public bool IsDivineBlessingActive =>
        divineRemainingTime > 0f;

    public float DivineRemainingTime =>
        divineRemainingTime;

    public bool IsDivineBlessingReady =>
        IsPurchased(BlessingType.DivineBlessing) &&
        !IsDivineBlessingActive;

    private PlayerController player;

    [Header("Blessing Audio")]
    [SerializeField] private AudioClip[] eternalClips;
    [SerializeField] private AudioClip[] divineClips;
    [SerializeField, Range(0f, 1f)] private float blessingVolume = 0.8f;
    private AudioSource sfxSource;

    public PlayerController Player => player;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

    }

    void Start()
    {
        player = FindFirstObjectByType<PlayerController>();

        // Automatically activate Golden Magnet
        if (IsPurchased(BlessingType.GoldenMagnet))
        {
            magnetRemainingTime = goldenMagnetDuration;

            ConsumeBlessing(BlessingType.GoldenMagnet);

            Debug.Log("GOLDEN MAGNET ACTIVATED!");
        }

        // Automatically activate Golden Fortune
        if (IsPurchased(BlessingType.GoldenFortune))
        {
            fortuneRemainingTime = goldenFortuneDuration;

            ConsumeBlessing(BlessingType.GoldenFortune);

            Debug.Log("GOLDEN FORTUNE ACTIVATED!");
        }

        // Eternal Blessing waits for Q
        if (IsEternalBlessingReady)
        {
            Debug.Log("ETERNAL BLESSING READY! Press Q.");
        }

        // Divine Blessing waits for E
        if (IsDivineBlessingReady)
        {
            Debug.Log("DIVINE BLESSING READY! Press E.");
        }
    }

    void Update()
    {
        // Prevent activation while dead or paused
        if (player == null ||
            player.IsDead ||
            Time.timeScale <= 0f)
        {
            return;
        }

        // Golden Magnet countdown
        UpdateTimer(
            ref magnetRemainingTime,
            "Golden Magnet"
        );

        // Golden Fortune countdown
        UpdateTimer(
            ref fortuneRemainingTime,
            "Golden Fortune"
        );

        // Eternal Blessing countdown
        UpdateTimer(
            ref eternalRemainingTime,
            "Eternal Blessing"
        );

        // Divine Blessing countdown
        UpdateTimer(
            ref divineRemainingTime,
            "Divine Blessing"
        );

        // Check if a keyboard is available
        if (Keyboard.current == null)
            return;

        // Manually activate Eternal Blessing
        if (Keyboard.current[eternalBlessingKey].wasPressedThisFrame)
        {
            ActivateEternalBlessing();
        }

        // Manually activate Divine Blessing
        if (Keyboard.current[divineBlessingKey].wasPressedThisFrame)
        {
            ActivateDivineBlessing();
        }
    }

    private void PlayRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        sfxSource.PlayOneShot(clips[Random.Range(0, clips.Length)], blessingVolume);
    }

    private void ActivateEternalBlessing()
    {
        if (!IsEternalBlessingReady)
            return;

        eternalRemainingTime = eternalBlessingDuration;

        ConsumeBlessing(BlessingType.EternalBlessing);

        PlayRandom(eternalClips);

        Debug.Log("ETERNAL BLESSING ACTIVATED!");
    }

    private void ActivateDivineBlessing()
    {
        if (!IsDivineBlessingReady)
            return;

        divineRemainingTime = divineBlessingDuration;

        ConsumeBlessing(BlessingType.DivineBlessing);

        PlayRandom(divineClips);

        Debug.Log("DIVINE BLESSING ACTIVATED!");
    }

    private void UpdateTimer(
        ref float remainingTime,
        string blessingName)
    {
        if (remainingTime <= 0f)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;

            Debug.Log(blessingName + " Expired!");
        }
    }

    public int GetPrice(BlessingType blessing)
    {
        switch (blessing)
        {
            case BlessingType.EternalBlessing:
                return 200;

            case BlessingType.DivineBlessing:
                return 250;

            case BlessingType.GoldenMagnet:
                return 100;

            case BlessingType.GoldenFortune:
                return 200;

            default:
                return 0;
        }
    }

    private string GetSaveKey(BlessingType blessing)
    {
        return "Purchased_" + blessing.ToString();
    }

    public bool IsPurchased(BlessingType blessing)
    {
        return PlayerPrefs.GetInt(
            GetSaveKey(blessing), 0
        ) == 1;
    }

    public bool PurchaseBlessing(BlessingType blessing)
    {
        if (IsPurchased(blessing))
        {
            Debug.Log("Blessing already purchased!");
            return false;
        }

        CoinManager coins = CoinManager.Instance;

        if (coins == null)
            return false;

        int price = GetPrice(blessing);

        if (!coins.SpendCoins(price))
        {
            Debug.Log("Not enough gold!");
            return false;
        }

        PlayerPrefs.SetInt(GetSaveKey(blessing), 1);
        PlayerPrefs.Save();

        Debug.Log(
            blessing + " purchased for " +
            price + " coins!"
        );

        return true;
    }

    public void ConsumeBlessing(BlessingType blessing)
    {
        PlayerPrefs.DeleteKey(GetSaveKey(blessing));
        PlayerPrefs.Save();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}