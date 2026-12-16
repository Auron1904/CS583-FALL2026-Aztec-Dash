
using UnityEngine;
using System.Collections.Generic;

public class TrackSpawner : MonoBehaviour
{
    public GameObject groundPrefab;
    public Transform player;
    public Material cornerMaterial;

    public float tileLength = 20f;
    public int tilesOnScreen = 6;

    // Ground tiles sit half a metre down so their top surface is at y = 0
    private const float TileHeightOffset = -0.5f;

    // How far behind the player tiles are kept before being removed
    private const float KeepBehindDistance = 20f;

    private TrackPath path;
    private int nextPieceIndex = 0;

    private struct ActiveTile
    {
        public GameObject tile;
        public float endDistance;
    }

    private Queue<ActiveTile> activeTiles =
        new Queue<ActiveTile>();

    void Awake()
    {
        path = FindAnyObjectByType<TrackPath>();
        if (path == null)
            path = gameObject.AddComponent<TrackPath>();

        // Track width comes from the ground tile prefab (its X scale)
        float width = groundPrefab != null ? groundPrefab.transform.localScale.x : 9f;
        path.Configure(tileLength, width);
    }

    void Start()
    {
        // Build the track out to the same distance as before
        SpawnTilesUpTo(tilesOnScreen * tileLength);
    }

    void Update()
    {
        if (player == null || groundPrefab == null)
            return;

        float playerDistance = TrackPath.GetTravelDistance(player);

        // Keep the track built ahead of the player
        SpawnTilesUpTo(playerDistance + (tilesOnScreen - 1) * tileLength);

        // Remove tiles that are well behind the player
        while (activeTiles.Count > 0 &&
               activeTiles.Peek().endDistance < playerDistance - KeepBehindDistance)
        {
            Destroy(activeTiles.Dequeue().tile);
        }
    }

    void SpawnTilesUpTo(float distance)
    {
        if (groundPrefab == null)
            return;

        while (path.GetPiece(nextPieceIndex).startDistance < distance)
        {
            SpawnTile(path.GetPiece(nextPieceIndex));
            nextPieceIndex++;
        }
    }

    void SpawnTile(TrackPath.Piece piece)
    {
        Vector3 spawnPosition = piece.center + Vector3.up * TileHeightOffset;

        GameObject newTile = Instantiate(
            groundPrefab,
            spawnPosition,
            piece.rotation
        );

        // Corner squares reuse the ground tile, shortened to the track width
        if (!Mathf.Approximately(piece.length, tileLength))
        {
            Vector3 scale = groundPrefab.transform.localScale;
            scale.z *= piece.length / tileLength;
            newTile.transform.localScale = scale;
 
            if(cornerMaterial != null)
            {
                newTile.GetComponent<Renderer>().sharedMaterial = cornerMaterial;
            }

        }

        activeTiles.Enqueue(new ActiveTile
        {
            tile = newTile,
            endDistance = piece.endDistance
        });
    }
}
