
using UnityEngine;
using System.Collections.Generic;

public class CoinSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject coinPrefab;
    public Transform player;

    [Header("Coin Spawning")]
    public float firstSpawnDistance = 40f;
    public float spawnAheadDistance = 60f;
    public int coinsPerGroup = 5;
    public float coinSpacing = 2f;
    public float groupSpacing = 40f;
    public float laneDistance = 3f;
    public float spawnHeight = 1.2f;

    [Header("Obstacle Avoidance")]
    public float obstacleStartZ = 30f;
    public float obstacleSpacing = 20f;
    public float obstacleClearance = 4f;

    [Header("Cleanup")]
    public float cleanupDistance = 20f;

    private float nextSpawnDistance;

    private class ActiveCoin
    {
        public GameObject coin;
        public float distance;
    }

    private List<ActiveCoin> activeCoins =
        new List<ActiveCoin>();

    void Start()
    {
        nextSpawnDistance = firstSpawnDistance;
    }

    void Update()
    {
        if (player == null || coinPrefab == null)
            return;

        float playerDistance =
            TrackPath.GetTravelDistance(player);

        while (playerDistance + spawnAheadDistance
               > nextSpawnDistance)
        {
            SpawnCoinGroup(nextSpawnDistance);

            nextSpawnDistance +=
                Mathf.Max(1f, groupSpacing);
        }

        CleanupCoins(playerDistance);
    }

    void SpawnCoinGroup(float centerDistance)
    {
        TrackPath path = TrackPath.Instance;

        int lane = Random.Range(-1, 2);
        float laneOffset = lane * laneDistance;

        float startDistance = centerDistance -
            (coinsPerGroup - 1) * coinSpacing / 2f;

        // Check the entire group before spawning.
        for (int i = 0; i < coinsPerGroup; i++)
        {
            float distance =
                startDistance + i * coinSpacing;

            if (path.IsInTurnZone(distance) ||
                IsNearObstacleRow(distance))
            {
                return;
            }
        }

        for (int i = 0; i < coinsPerGroup; i++)
        {
            float distance =
                startDistance + i * coinSpacing;

            Vector3 spawnPosition =
                path.GetPoint(distance, laneOffset);

            spawnPosition.y = spawnHeight;

            Quaternion spawnRotation =
                path.GetRotation(distance) *
                coinPrefab.transform.rotation;

            GameObject newCoin = Instantiate(
                coinPrefab,
                spawnPosition,
                spawnRotation
            );

            activeCoins.Add(new ActiveCoin
            {
                coin = newCoin,
                distance = distance
            });
        }
    }

    bool IsNearObstacleRow(float distance)
    {
        if (obstacleSpacing <= 0f)
            return false;

        float rowIndex = Mathf.Max(0f, Mathf.Round(
            (distance - obstacleStartZ) /
            obstacleSpacing
        ));

        float nearestRow =
            obstacleStartZ +
            rowIndex * obstacleSpacing;

        return Mathf.Abs(distance - nearestRow)
            < obstacleClearance;
    }

    void CleanupCoins(float playerDistance)
    {
        for (int i = activeCoins.Count - 1; i >= 0; i--)
        {
            ActiveCoin entry = activeCoins[i];

            if (entry.coin == null)
            {
                activeCoins.RemoveAt(i);
                continue;
            }

            if (entry.distance <
                playerDistance - cleanupDistance)
            {
                Destroy(entry.coin);
                activeCoins.RemoveAt(i);
            }
        }
    }
}
