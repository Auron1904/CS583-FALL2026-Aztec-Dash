using UnityEngine;
using TMPro;

public class DistanceUI : MonoBehaviour
{
    [Header("References")]
    public PlayerController player;
    public TMP_Text distanceText;

    void Update()
    {
        if (player == null || distanceText == null)
            return;

        if (player.IsDead)
            return;

        float distance =
            TrackPath.GetTravelDistance(player.transform);

        distanceText.text =
            Mathf.FloorToInt(distance) + " m";
    }
}