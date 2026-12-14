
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

    void Start()
    {
        ResetTimer();
    }

    void Update()
    {
        if (player == null || relicPrefab == null)
            return;

        // Remove missed relics behind the player
        if (activeRelic != null)
        {
            if (activeRelic.transform.position.z <
                player.position.z - 10f)
            {
                Destroy(activeRelic);
                activeRelic = null;
            }
        }

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f && activeRelic == null)
        {
            SpawnRelic();
            ResetTimer();
        }
    }

    void SpawnRelic()
    {
        int lane = Random.Range(-1, 2);

        float xPosition = lane * laneDistance;

        float targetZ = player.position.z + spawnAheadDistance;

        // Spawn between obstacle rows
        float firstGap = obstacleStartZ + obstacleSpacing / 2f;

        float zPosition = firstGap +
            Mathf.Ceil((targetZ - firstGap) / obstacleSpacing)
            * obstacleSpacing;

        Vector3 spawnPosition = new Vector3(
            xPosition,
            spawnHeight,
            zPosition
        );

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
