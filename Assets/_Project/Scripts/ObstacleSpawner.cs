
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    // Prefabs: 0 = StonePillar, 1 = RockObstacle,
    // 2 = SlideBarrier
    public GameObject[] obstaclePrefabs;

    public float spawnDistance = 20f;
    public float spawnAheadDistance = 60f;
    public Transform player;

    // Distance along the track (see TrackPath) of the next obstacle row
    private float nextSpawnZ = 30f;
    private float gameTime = 0f;

    void Update()
    {
        if (player == null || obstaclePrefabs == null ||
            obstaclePrefabs.Length < 3)
            return;

        // Increase difficulty as time passes
        gameTime += Time.deltaTime;

        float playerDistance = TrackPath.GetTravelDistance(player);

        while (playerDistance + spawnAheadDistance > nextSpawnZ)
        {
            // Keep corners clear so the player can turn
            if (!TrackPath.Instance.IsInTurnZone(nextSpawnZ))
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

        // Left = -3, Middle = 0, Right = 3 (sideways from the track centre)
        float laneOffset = (lane - 1) * 3f;

        // Point on the track for this row and lane
        Vector3 spawnPosition = TrackPath.Instance.GetPoint(nextSpawnZ, laneOffset);

        // Keep each prefab's correct height
        spawnPosition.y = prefab.transform.position.y;

        // Face along the track so obstacles line up after turns
        Quaternion spawnRotation =
            TrackPath.Instance.GetRotation(nextSpawnZ) * prefab.transform.rotation;

        GameObject newObstacle = Instantiate(
            prefab,
            spawnPosition,
            spawnRotation
        );

        // Remove old obstacles automatically
        Destroy(newObstacle, 30f);
    }
}
