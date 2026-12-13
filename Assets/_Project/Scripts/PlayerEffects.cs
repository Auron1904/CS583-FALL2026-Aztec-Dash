
using UnityEngine;
using TMPro;

[RequireComponent(typeof(PlayerController))]
public class PlayerEffects : MonoBehaviour
{
    private PlayerController player;

    [Header("Time Slow")]
    public float slowMultiplier = 0.7f;
    public float slowDuration = 8f;

    [Header("Speed Curse")]
    public float fastMultiplier = 1.4f;
    public float fastDuration = 8f;

    [Header("Shield")]
    public float shieldDuration = 10f;
    public GameObject shieldVisual;

    [Header("Darkness Curse")]
    public float darknessDuration = 6f;
    public GameObject darknessOverlay;

    [Header("Effect UI")]
    public TMP_Text effectNameText;
    public TMP_Text effectTimerText;

    public Color blessingColor = new Color32(0, 255, 102, 255);
    public Color curseColor = new Color32(255, 68, 68, 255);

    private bool shieldActive = false;
    private bool effectActive = false;
    private float remainingTime = 0f;

    void Awake()
    {
        player = GetComponent<PlayerController>();

        ClearEffect();
    }

    void Update()
    {
        if (!effectActive)
            return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            Debug.Log("Effect Ended!");

            ClearEffect();
            return;
        }

        if (effectTimerText != null)
        {
            effectTimerText.text =
                remainingTime.ToString("F1") + "s";
        }
    }

    public void ApplyRandomEffect()
    {
        ClearEffect();

        int effect = Random.Range(0, 4);

        switch (effect)
        {
            case 0:
                TimeSlow();
                break;

            case 1:
                Shield();
                break;

            case 2:
                Darkness();
                break;

            case 3:
                SpeedCurse();
                break;
        }
    }

    void TimeSlow()
    {
        Debug.Log("BLESSING: Time Slow!");

        player.speedMultiplier = slowMultiplier;

        ShowEffect(
            "TIME SLOW",
            slowDuration,
            blessingColor
        );
    }

    void SpeedCurse()
    {
        Debug.Log("CURSE: Speed Increase!");

        player.speedMultiplier = fastMultiplier;

        ShowEffect(
            "SPEED INCREASE",
            fastDuration,
            curseColor
        );
    }

    void Shield()
    {
        Debug.Log("BLESSING: Shield Activated!");

        shieldActive = true;

        if (shieldVisual != null)
            shieldVisual.SetActive(true);

        ShowEffect(
            "SHIELD",
            shieldDuration,
            blessingColor
        );
    }

    void Darkness()
    {
        Debug.Log("CURSE: Darkness Activated!");

        if (darknessOverlay != null)
            darknessOverlay.SetActive(true);

        ShowEffect(
            "DARKNESS",
            darknessDuration,
            curseColor
        );
    }

    void ShowEffect(string effectName, float duration, Color color)
    {
        effectActive = true;
        remainingTime = duration;

        if (effectNameText != null)
        {
            effectNameText.text = effectName;
            effectNameText.color = color;
            effectNameText.gameObject.SetActive(true);
        }

        if (effectTimerText != null)
        {
            effectTimerText.text =
                remainingTime.ToString("F1") + "s";

            effectTimerText.color = Color.white;
            effectTimerText.gameObject.SetActive(true);
        }
    }

    void ClearEffect()
    {
        effectActive = false;
        remainingTime = 0f;

        player.speedMultiplier = 1f;
        shieldActive = false;

        if (shieldVisual != null)
            shieldVisual.SetActive(false);

        if (darknessOverlay != null)
            darknessOverlay.SetActive(false);

        if (effectNameText != null)
            effectNameText.gameObject.SetActive(false);

        if (effectTimerText != null)
            effectTimerText.gameObject.SetActive(false);
    }

    public bool TryAbsorbHit()
    {
        if (!shieldActive)
            return false;

        ClearEffect();

        Debug.Log("Shield Protected the Player!");

        return true;
    }
}
