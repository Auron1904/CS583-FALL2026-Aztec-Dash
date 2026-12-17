using UnityEngine;

public static class HighScoreManager
{
    private const string BestDistanceKey = "BestDistance";

    /// <summary>Best distance ever reached, in whole meters.</summary>
    public static int BestDistance => PlayerPrefs.GetInt(BestDistanceKey, 0);

    /// <summary>
    /// Records a finished run. Returns true if it beat the old record.
    /// </summary>
    public static bool SubmitDistance(float distance)
    {
        int meters = Mathf.FloorToInt(distance);

        if (meters <= BestDistance)
            return false;

        PlayerPrefs.SetInt(BestDistanceKey, meters);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Clears the saved record (handy for testing / recording).</summary>
    public static void ResetBest()
    {
        PlayerPrefs.DeleteKey(BestDistanceKey);
        PlayerPrefs.Save();
    }
}
