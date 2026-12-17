using UnityEngine;

/// <summary>
/// Makes a Light "breathe" by pulsing its intensity around the value set in
/// the Inspector. Used on the Mystery Relic's RelicGlow point light.
/// </summary>
[RequireComponent(typeof(Light))]
public class LightPulse : MonoBehaviour
{
    [Tooltip("How much the intensity swings, as a fraction of the base intensity (0.3 = ±30%).")]
    [Range(0f, 1f)] public float pulseAmount = 0.3f;

    [Tooltip("How fast the light pulses.")]
    public float pulseSpeed = 3f;

    private Light glow;
    private float baseIntensity;
    private float phase;

    void Awake()
    {
        glow = GetComponent<Light>();
        baseIntensity = glow.intensity;

        // Random start so relics on screen together don't pulse in sync
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        glow.intensity = baseIntensity *
            (1f + pulseAmount * Mathf.Sin(Time.time * pulseSpeed + phase));
    }
}
