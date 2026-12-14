
using UnityEngine;

public class RelicSpawner : MonoBehaviour
{
    public GameObject relicPrefab;
    public Transform player;

    public float minSpawnInterval = 15f;
    public float maxSpawnInterval = 25f;
    public float spawnAheadDistance = 40f;
    public float laneDistance = 3f;
    public float spawnHeight = 1f;

    public float obstacleStartZ = 30f;
    public float obstacleSpacing = 20f;

    private float spawnTimer;
    private GameObject activeRelic;
    private float activeRelicDistance;   // distance along the track (see TrackPath)

    void Start()
    {
        ResetTimer();
    }

    void Update()
    {
        if (player == null || relicPrefab == null)
            return;

        float playerDistance = TrackPath.GetTravelDistance(player);

        // Remove missed relics behind the player
        if (activeRelic != null)
        {
            if (activeRelicDistance < playerDistance - 10f)
            {
                Destroy(activeRelic);
                activeRelic = null;
            }
        }

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f && activeRelic == null)
        {
            SpawnRelic(playerDistance);
            ResetTimer();
        }
    }

    void SpawnRelic(float playerDistance)
    {
        int lane = Random.Range(-1, 2);

        float laneOffset = lane * laneDistance;

        float targetZ = playerDistance + spawnAheadDistance;

        // Spawn between obstacle rows
        float firstGap = obstacleStartZ + obstacleSpacing / 2f;

        float zPosition = firstGap +
            Mathf.Ceil((targetZ - firstGap) / obstacleSpacing)
            * obstacleSpacing;

        // Keep corners clear: move to the next gap after the corner
        TrackPath path = TrackPath.Instance;
        while (path.IsInTurnZone(zPosition))
            zPosition += obstacleSpacing;

        Vector3 spawnPosition =
            path.GetPoint(zPosition, laneOffset) + Vector3.up * spawnHeight;

        activeRelicDistance = zPosition;

        activeRelic = Instantiate(
            relicPrefab,
            spawnPosition,
            Quaternion.identity
        );
    }

    void ResetTimer()
    {
        spawnTimer = Random.Range(
            minSpawnInterval,
            maxSpawnInterval
        );
    }
}
