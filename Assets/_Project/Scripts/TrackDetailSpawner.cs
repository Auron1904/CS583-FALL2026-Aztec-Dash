using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Scatters small decoration (pebbles, grass, leaves) on the track surface.
/// Visual only: colliders are removed so it can never trip or kill the player.
/// </summary>
public class TrackDetailSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Group
    {
        public string name;
        public GameObject[] prefabs;

        [Tooltip("How many per 20 m tile. Below 1 = a chance.")]
        public float perTile = 6f;

        [Tooltip("On = only along the two edges, outside the lanes. Off = anywhere on the track.")]
        public bool edgesOnly;

        public float minScale = 0.8f;
        public float maxScale = 1.2f;

        [Tooltip("How far to sink it into the ground, in metres.")]
        public float sink = 0.02f;
    }

    public Transform player;
    public Group[] groups;

    [Tooltip("Distance from the track centre where the edge strip starts. Lanes reach about 3.5.")]
    public float edgeStart = 3.6f;

    public float spawnAheadDistance = 100f;
    public float keepBehindDistance = 15f;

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
            Decorate(path, path.GetPiece(nextPiece));
            nextPiece++;
        }

        while (placed.Count > 0 && placed.Peek().distance < playerDistance - keepBehindDistance)
            Destroy(placed.Dequeue().obj);
    }

    void Decorate(TrackPath path, TrackPath.Piece piece)
    {
        foreach (Group group in groups)
        {
            if (group.prefabs == null || group.prefabs.Length == 0)
                continue;

            // At a corner the player runs across the edges, so leave them clear
            if (group.edgesOnly && piece.isCorner)
                continue;

            // Corner pieces are shorter, so they get fewer
            float share = (piece.endDistance - piece.startDistance) / path.tileLength;
            int count = Mathf.FloorToInt(group.perTile * share + Random.value);
            for (int i = 0; i < count; i++)
                Place(path, piece, group);
        }
    }

    void Place(TrackPath path, TrackPath.Piece piece, Group group)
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

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("Track detail prefab has no visible model: " + prefab.name, prefab);
            Destroy(obj);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Stay a little inside the tile so nothing pokes round a corner
        float margin = Mathf.Max(bounds.extents.x, bounds.extents.z);
        float distance = Random.Range(piece.startDistance + margin, piece.endDistance - margin);
        Vector3 right = path.GetSegmentAt(distance).right;
        float extent = Mathf.Abs(right.x) * bounds.extents.x + Mathf.Abs(right.z) * bounds.extents.z;
        float half = path.trackWidth / 2f;

        float lateral;
        if (group.edgesOnly)
        {
            // Inner side never crosses edgeStart; anything too wide hangs off the outside
            float room = Mathf.Max(0f, half - edgeStart - extent * 2f);
            lateral = edgeStart + extent + Random.Range(0f, room);
            if (Random.value < 0.5f)
                lateral = -lateral;
        }
        else
        {
            float max = Mathf.Max(0f, half - extent);
            lateral = Random.Range(-max, max);
        }

        // Put the model's centre (not its pivot) on the spot, resting on the track at height 0
        Vector3 position = path.GetPoint(distance, lateral);
        obj.transform.position += new Vector3(
            position.x - bounds.center.x,
            -group.sink - (bounds.center.y - bounds.extents.y),
            position.z - bounds.center.z);

        foreach (Collider c in obj.GetComponentsInChildren<Collider>())
            Destroy(c);

        placed.Enqueue(new Placed { obj = obj, distance = piece.endDistance });
    }
}