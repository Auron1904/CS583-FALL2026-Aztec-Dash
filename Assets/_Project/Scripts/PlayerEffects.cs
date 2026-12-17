
using UnityEngine;
using TMPro;

[RequireComponent(typeof(PlayerController))]
public class PlayerEffects : MonoBehaviour
{
    private PlayerController player;

    [Header("Time Slow")]
    [SerializeField] private AudioClip timeSlowActivateSoundClip;
    public float slowMultiplier = 0.7f;
    public float slowDuration = 8f;

    [Header("Speed Curse")]
    [SerializeField] private AudioClip speedCurseActivateSoundClip;
    public float fastMultiplier = 1.4f;
    public float fastDuration = 8f;

    [Header("Shield")]
    [SerializeField] private AudioClip shieldActivateSoundClip;
    [SerializeField] private AudioClip shieldBreakSoundClip;
    public float shieldDuration = 10f;
    public GameObject shieldVisual;

    [Header("Darkness Curse")]
    [SerializeField] private AudioClip darknessCurseActivateSoundClip;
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

        int effect;

        // Only allow positive effects while
        // Divine Blessing is active
        if (BlessingManager.Instance != null &&
            BlessingManager.Instance.IsDivineBlessingActive)
        {
            effect = Random.Range(0, 2);

            Debug.Log("Divine Blessing: Only positive effects!");
        }
        else
        {
            effect = Random.Range(0, 4);
        }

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

        SoundFXManager.instance.PlaySoundFXClip(timeSlowActivateSoundClip, transform, .5f);

        float duration = slowDuration;

        if (BlessingManager.Instance != null &&
            BlessingManager.Instance.IsEternalBlessingActive)
        {
            duration *= 2f;
        }

        ShowEffect(
            "TIME SLOW",
            duration,
            blessingColor
        );
    }

    void SpeedCurse()
    {
        Debug.Log("CURSE: Speed Increase!");

        player.speedMultiplier = fastMultiplier;

        SoundFXManager.instance.PlaySoundFXClip(speedCurseActivateSoundClip, transform, .5f);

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

        SoundFXManager.instance.PlaySoundFXClip(shieldActivateSoundClip, transform, .5f);

        if (shieldVisual != null)
            shieldVisual.SetActive(true);

        float duration = shieldDuration;

        if (BlessingManager.Instance != null &&
            BlessingManager.Instance.IsEternalBlessingActive)
        {
            duration *= 2f;
        }

        ShowEffect(
            "SHIELD",
            duration,
            blessingColor
        );
    }

    void Darkness()
    {
        Debug.Log("CURSE: Darkness Activated!");

        SoundFXManager.instance.PlaySoundFXClip(darknessCurseActivateSoundClip, transform, .25f);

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

    public void ClearEffect()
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

        SoundFXManager.instance.PlaySoundFXClip(shieldBreakSoundClip, transform, .5f);    

        ClearEffect();

        Debug.Log("Shield Protected the Player!");

        return true;
    }
}
