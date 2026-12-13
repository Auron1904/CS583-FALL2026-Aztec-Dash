
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    // Prefabs: 0 = StonePillar, 1 = RockObstacle,
    // 2 = SlideBarrier
    public GameObject[] obstaclePrefabs;

    public float spawnDistance = 20f;
    public float spawnAheadDistance = 60f;
    public Transform player;

    private float nextSpawnZ = 30f;
    private float gameTime = 0f;

    void Update()
    {
        if (player == null || obstaclePrefabs == null ||
            obstaclePrefabs.Length < 3)
            return;

        // Increase difficulty as time passes
        gameTime += Time.deltaTime;

        while (player.position.z + spawnAheadDistance > nextSpawnZ)
        {
            SpawnObstaclePattern();
            nextSpawnZ += spawnDistance;
        }
    }

    void SpawnObstaclePattern()
    {
        int pattern;

        if (gameTime < 30f)
        {
            // Easy: single obstacles
            pattern = 0;
        }
        else if (gameTime < 60f)
        {
            // Medium: single or double
            pattern = Random.Range(0, 2);
        }
        else if (gameTime < 90f)
        {
            // Hard: all three patterns
            pattern = Random.Range(0, 3);
        }
        else
        {
            // Very hard: more double and triple patterns
            pattern = Random.Range(1, 3);
        }

        int safeLane = Random.Range(0, 3);

        if (pattern == 0)
        {
            // One obstacle
            int lane = Random.Range(0, 3);
            SpawnObstacle(lane);
        }
        else if (pattern == 1)
        {
            // Two obstacles, one empty lane
            for (int lane = 0; lane < 3; lane++)
            {
                if (lane != safeLane)
                    SpawnObstacle(lane);
            }
        }
        else
        {
            // Three obstacles:
            // Two StonePillars and one jumpable Rock
            // OR two StonePillars and one SlideBarrier

            int actionLane = Random.Range(0, 3);
            int actionObstacle = Random.Range(1, 3);

            for (int lane = 0; lane < 3; lane++)
            {
                if (lane == actionLane)
                {
                    // Rock = jump, SlideBarrier = slide
                    SpawnObstacle(lane, actionObstacle);
                }
                else
                {
                    // Other two lanes have StonePillars
                    SpawnObstacle(lane, 0);
                }
            }
        }
    }

    void SpawnObstacle(int lane, int obstacleType = -1)
    {
        if (obstacleType == -1)
            obstacleType = Random.Range(0, obstaclePrefabs.Length);

        GameObject prefab = obstaclePrefabs[obstacleType];

        if (prefab == null)
            return;

        // Left = -3, Middle = 0, Right = 3
        float xPosition = (lane - 1) * 3f;

        // Keep each prefab's correct height
        float yPosition = prefab.transform.position.y;

        Vector3 spawnPosition = new Vector3(
            xPosition,
            yPosition,
            nextSpawnZ
        );

        GameObject newObstacle = Instantiate(
            prefab,
            spawnPosition,
            prefab.transform.rotation
        );

        // Remove old obstacles automatically
        Destroy(newObstacle, 30f);
    }
}
