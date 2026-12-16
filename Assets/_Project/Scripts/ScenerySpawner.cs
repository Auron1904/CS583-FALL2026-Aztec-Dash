using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Places decoration (trees, ruins, pyramids) beside the track and removes it
/// once the player has passed. Uses TrackPath, so scenery follows the turns.
/// Decoration only: colliders are removed so it can never block the player.
/// </summary>
public class ScenerySpawner : MonoBehaviour
{
    [System.Serializable]
    public class Group
    {
        public string name;
        public GameObject[] prefabs;

        [Tooltip("How many to try to place on each side of each 20 m tile. Below 1 = a chance (0.1 = one in ten).")]
        public float perSide = 2f;

        [Tooltip("Gap between the edge of the track and the nearest side of the object, in metres.")]
        public float minDistance = 3f;
        public float maxDistance = 15f;

        [Tooltip("World height of the object's base. The track surface is at 0.")]
        public float height = -6f;

        public float minScale = 0.9f;
        public float maxScale = 1.2f;

        [Tooltip("Keep this far from corners so it doesn't block the camera.")]
        public float cornerClearance = 15f;
    }

    public Transform player;
    public Group[] groups;

    [Tooltip("Optional big plane under the track. Follows the player. Use a plain colour, not a texture.")]
    public Transform groundPlane;

    public float spawnAheadDistance = 120f;
    public float keepBehindDistance = 30f;

    private struct Placed
    {
        public GameObject obj;
        public float distance;
    }

    private readonly Queue<Placed> placed = new Queue<Placed>();
    private int nextPiece;

    void Update()
    {
        if (player == null || groups == null)
            return;

        TrackPath path = TrackPath.Instance;
        float playerDistance = TrackPath.GetTravelDistance(player);

        while (path.GetPiece(nextPiece).startDistance < playerDistance + spawnAheadDistance)
        {
            TrackPath.Piece piece = path.GetPiece(nextPiece);
            if (!piece.isCorner)
                Decorate(path, piece);
            nextPiece++;
        }

        while (placed.Count > 0 && placed.Peek().distance < playerDistance - keepBehindDistance)
            Destroy(placed.Dequeue().obj);

        if (groundPlane != null)
        {
    
            Renderer floor = groundPlane.GetComponent<Renderer>();
            Vector2 tiling = floor.sharedMaterial.mainTextureScale;
            float stepX = floor.bounds.size.x / Mathf.Max(1f, Mathf.Abs(tiling.x));
            float stepZ = floor.bounds.size.z / Mathf.Max(1f, Mathf.Abs(tiling.y));

            groundPlane.position = new Vector3(
                Mathf.Round(player.position.x / stepX) * stepX,
                groundPlane.position.y,
                Mathf.Round(player.position.z / stepZ) * stepZ);
        }
    }

    void Decorate(TrackPath path, TrackPath.Piece piece)
    {
        foreach (Group group in groups)
        {
            if (group.prefabs == null || group.prefabs.Length == 0)
                continue;

            for (int side = -1; side <= 1; side += 2)
            {
                // 2.3 means 2, plus a 30% chance of a third
                int count = Mathf.FloorToInt(group.perSide + Random.value);
                for (int i = 0; i < count; i++)
                    TryPlace(path, piece, group, side);
            }
        }
    }

    void TryPlace(TrackPath path, TrackPath.Piece piece, Group group, int side)
    {
        GameObject prefab = group.prefabs[Random.Range(0, group.prefabs.Length)];
        if (prefab == null)
            return;

        float scale = Random.Range(group.minScale, group.maxScale);
        if (scale <= 0f)
            scale = 1f;

        Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * prefab.transform.rotation;
        GameObject obj = Instantiate(prefab, Vector3.zero, rotation, transform);
        obj.transform.localScale = prefab.transform.localScale * scale;

        // Measure the real model, so off-centre pivots and wide branches don't matter
        if (!TryGetBounds(obj, out Bounds bounds))
        {
            Debug.LogWarning("Scenery prefab has no visible model: " + prefab.name, prefab);
            Destroy(obj);
            return;
        }

        float distance = Random.Range(piece.startDistance, piece.endDistance);
        TrackPath.Segment segment = path.GetSegmentAt(distance);
        float lateral = side * (path.trackWidth / 2f
            + ExtentAlong(bounds, segment.right)
            + Random.Range(group.minDistance, group.maxDistance));
        Vector3 position = path.GetPoint(distance, lateral);

        if (!IsClear(path, segment.index, position, bounds, group.cornerClearance))
        {
            Destroy(obj);
            return;
        }

        // Put the model's centre (not its pivot) on the spot, with its base at 'height'
        obj.transform.position += new Vector3(
            position.x - bounds.center.x,
            group.height - (bounds.center.y - bounds.extents.y),
            position.z - bounds.center.z);

        foreach (Collider c in obj.GetComponentsInChildren<Collider>())
            Destroy(c);

        placed.Enqueue(new Placed { obj = obj, distance = piece.endDistance });
    }

    static bool TryGetBounds(GameObject obj, out Bounds bounds)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        bounds = new Bounds();
        if (renderers.Length == 0)
            return false;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    /// <summary>Half the size of the bounds along a horizontal track direction.</summary>
    static float ExtentAlong(Bounds bounds, Vector3 direction)
    {
        return Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.z) * bounds.extents.z;
    }

    /// <summary>False if the object would overlap the track (including nearby stretches after a turn) or crowd a corner.</summary>
    static bool IsClear(TrackPath path, int segment, Vector3 position, Bounds bounds, float cornerClearance)
    {
        float half = path.trackWidth / 2f;

        for (int i = Mathf.Max(0, segment - 2); i <= segment + 2; i++)
        {
            TrackPath.Segment s = path.GetSegment(i);
            Vector3 rel = position - s.start;

            if (s.turnSign != 0 && rel.magnitude < cornerClearance)
                return false;

            float along = Vector3.Dot(rel, s.direction);
            float gapAlong = Mathf.Max(-half - along, along - s.length - half) - ExtentAlong(bounds, s.direction);
            float gapSide = Mathf.Abs(Vector3.Dot(rel, s.right)) - half - ExtentAlong(bounds, s.right);

            if (gapAlong < 0f && gapSide < 0f)
                return false;
        }

        return true;
    }
}