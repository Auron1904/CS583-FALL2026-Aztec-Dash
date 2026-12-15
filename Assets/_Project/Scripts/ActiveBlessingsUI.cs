using UnityEngine;
using TMPro;

public class ActiveBlessingsUI : MonoBehaviour
{
    [Header("Panel Reference")]
    public GameObject activeBlessingsPanel;

    [Header("Blessing Texts")]
    public TMP_Text goldenMagnetText;
    public TMP_Text goldenFortuneText;
    public TMP_Text eternalBlessingText;
    public TMP_Text divineBlessingText;

    [Header("Blessing Colors")]
    public Color readyColor = new Color32(255, 215, 0, 255);
    public Color activeColor = new Color32(102, 255, 153, 255);

    void LateUpdate()
    {
        BlessingManager blessings = BlessingManager.Instance;

        if (blessings == null)
        {
            activeBlessingsPanel.SetActive(false);
            return;
        }

        bool magnet = blessings.IsGoldenMagnetActive;
        bool fortune = blessings.IsGoldenFortuneActive;

        bool eternal = blessings.IsEternalBlessingActive;
        bool eternalReady = blessings.IsEternalBlessingReady;

        bool divine = blessings.IsDivineBlessingActive;
        bool divineReady = blessings.IsDivineBlessingReady;

        // Show panel when any blessing is active or ready
        activeBlessingsPanel.SetActive(
            magnet || fortune ||
            eternal || eternalReady ||
            divine || divineReady
        );

        // Golden Magnet
        goldenMagnetText.gameObject.SetActive(magnet);

        if (magnet)
        {
            goldenMagnetText.color = Color.white;

            goldenMagnetText.text =
                "Golden Magnet: " +
                FormatTime(blessings.MagnetRemainingTime);
        }

        // Golden Fortune
        goldenFortuneText.gameObject.SetActive(fortune);

        if (fortune)
        {
            goldenFortuneText.color = Color.white;

            goldenFortuneText.text =
                "Golden Fortune: " +
                FormatTime(blessings.FortuneRemainingTime);
        }

        // Eternal Blessing
        eternalBlessingText.gameObject.SetActive(
            eternal || eternalReady
        );

        if (eternal)
        {
            eternalBlessingText.color = activeColor;

            eternalBlessingText.text =
                "Eternal Blessing: " +
                FormatTime(blessings.EternalRemainingTime);
        }
        else if (eternalReady)
        {
            eternalBlessingText.color = readyColor;

            eternalBlessingText.text =
                "[" + blessings.eternalBlessingKey +
                "] Eternal Blessing: Ready";
        }

        // Divine Blessing
        divineBlessingText.gameObject.SetActive(
            divine || divineReady
        );

        if (divine)
        {
            divineBlessingText.color = activeColor;

            divineBlessingText.text =
                "Divine Blessing: " +
                FormatTime(blessings.DivineRemainingTime);
        }
        else if (divineReady)
        {
            divineBlessingText.color = readyColor;

            divineBlessingText.text =
                "[" + blessings.divineBlessingKey +
                "] Divine Blessing: Ready";
        }
    }

    private string FormatTime(float time)
    {
        int totalSeconds = Mathf.Max(
            0, Mathf.CeilToInt(time)
        );

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        if (minutes > 0)
        {
            return minutes + "m " +
                seconds.ToString("00") + "s";
        }

        return seconds + "s";
    }
}