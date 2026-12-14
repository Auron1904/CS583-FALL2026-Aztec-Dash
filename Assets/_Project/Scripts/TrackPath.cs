
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lays out the endless track as straight segments joined by 90-degree corners.
/// Spawners, the player and the camera ask the path where things go
/// ("distance along the track" + "sideways offset") instead of assuming +Z.
///
/// Distances are measured along the track's centre line. The first segment
/// starts at the world origin heading +Z, so the opening of the run is the
/// same straight track as before turns existed.
/// </summary>
public class TrackPath : MonoBehaviour
{
    public class Segment
    {
        public int index;
        public Vector3 start;              // corner centre (origin for the first segment), y = 0
        public Vector3 direction;          // flat unit vector
        public Vector3 right;
        public float startDistance;        // path distance at 'start'
        public float length;               // up to the next corner centre
        public float straightStartOffset;  // straight tiles begin here (after the corner square)
        public int tileCount;
        public int turnSign;               // turn INTO this segment: -1 left, +1 right, 0 none

        public float EndDistance => startDistance + length;
        public Quaternion Rotation => Quaternion.LookRotation(direction, Vector3.up);

        /// <summary>World point at a path distance and sideways offset (extends past the segment ends).</summary>
        public Vector3 GetPoint(float distance, float lateral)
        {
            return start + direction * (distance - startDistance) + right * lateral;
        }
    }

    public class Piece
    {
        public Vector3 center;
        public Quaternion rotation;
        public float length;               // along the track
        public bool isCorner;
        public float startDistance;
        public float endDistance;
    }

    [Header("Layout")]
    [Tooltip("Turn this off for the original straight track.")]
    public bool enableTurns = true;
    public float tileLength = 20f;
    public float trackWidth = 9f;
    public int firstTurnAfterTiles = 6;
    public int minTilesBetweenTurns = 4;
    public int maxTilesBetweenTurns = 7;

    [Header("Keep Clear Around Corners")]
    [Tooltip("Metres before a corner where obstacles/relics are not spawned.")]
    public float turnZoneBefore = 12f;
    [Tooltip("Metres after a corner where obstacles/relics are not spawned.")]
    public float turnZoneAfter = 10f;

    // With turns off, the straight track is built from chunks of this many tiles
    private const int StraightChunkTiles = 50;

    private readonly List<Segment> segments = new List<Segment>();
    private readonly List<Piece> pieces = new List<Piece>();
    private int piecesBuiltForSegment = -1;

    private static TrackPath instance;

    /// <summary>The scene's TrackPath (created automatically if the scene has none).</summary>
    public static TrackPath Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<TrackPath>();
                if (instance == null)
                    instance = new GameObject("TrackPath").AddComponent<TrackPath>();
            }
            return instance;
        }
    }

    void Awake()
    {
        if (instance == null)
            instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>Set tile size before the layout is generated (called by TrackSpawner).</summary>
    public void Configure(float newTileLength, float newTrackWidth)
    {
        if (segments.Count > 0)
            return;

        tileLength = newTileLength;
        trackWidth = newTrackWidth;
    }

    // ---------------------------------------------------------------- queries

    public Segment GetSegment(int index)
    {
        if (index < 0)
            return null;

        while (segments.Count <= index)
            AddSegment();

        return segments[index];
    }

    public Segment GetSegmentAt(float distance)
    {
        if (distance < 0f)
            return GetSegment(0);

        int i = 0;
        while (GetSegment(i).EndDistance <= distance)
            i++;

        return segments[i];
    }

    public Vector3 GetPoint(float distance, float lateral)
    {
        return GetSegmentAt(distance).GetPoint(distance, lateral);
    }

    public Quaternion GetRotation(float distance)
    {
        return GetSegmentAt(distance).Rotation;
    }

    /// <summary>True near a corner, where obstacles and relics should not spawn.</summary>
    public bool IsInTurnZone(float distance)
    {
        Segment seg = GetSegmentAt(distance);

        // Corner at the start of this segment
        if (seg.turnSign != 0 && distance < seg.startDistance + turnZoneAfter)
            return true;

        // Corner at the end of this segment
        Segment next = GetSegment(seg.index + 1);
        if (next.turnSign != 0 && distance > next.startDistance - turnZoneBefore)
            return true;

        return false;
    }

    /// <summary>Ground pieces in order: corners and straight tiles.</summary>
    public Piece GetPiece(int index)
    {
        while (pieces.Count <= index)
            BuildPiecesForSegment(piecesBuiltForSegment + 1);

        return pieces[index];
    }

    /// <summary>
    /// How far along the track the given player is.
    /// Uses PlayerController.PathDistance, or plain Z if there is no PlayerController.
    /// </summary>
    public static float GetTravelDistance(Transform player)
    {
        if (player == null)
            return 0f;

        PlayerController pc = player.GetComponent<PlayerController>();
        return pc != null ? pc.PathDistance : player.position.z;
    }

    // ---------------------------------------------------------------- layout

    void AddSegment()
    {
        Segment prev = segments.Count > 0 ? segments[segments.Count - 1] : null;
        Segment seg = new Segment { index = segments.Count };

        if (prev == null)
        {
            seg.start = Vector3.zero;
            seg.direction = Vector3.forward;
            seg.startDistance = 0f;
            seg.turnSign = 0;
            seg.straightStartOffset = 0f;
            seg.tileCount = enableTurns ? Mathf.Max(1, firstTurnAfterTiles) : StraightChunkTiles;
        }
        else
        {
            seg.start = prev.GetPoint(prev.EndDistance, 0f);
            seg.startDistance = prev.EndDistance;

            if (enableTurns)
            {
                seg.turnSign = ChooseTurn(prev.direction);
                seg.direction = (Quaternion.Euler(0f, 90f * seg.turnSign, 0f) * prev.direction).normalized;
                seg.straightStartOffset = trackWidth / 2f;
                seg.tileCount = Random.Range(
                    Mathf.Max(1, minTilesBetweenTurns),
                    Mathf.Max(minTilesBetweenTurns, maxTilesBetweenTurns) + 1);
            }
            else
            {
                seg.turnSign = 0;
                seg.direction = prev.direction;
                seg.straightStartOffset = 0f;
                seg.tileCount = StraightChunkTiles;
            }
        }

        seg.right = Vector3.Cross(Vector3.up, seg.direction).normalized;

        float cornerHalf = enableTurns ? trackWidth / 2f : 0f;
        seg.length = seg.straightStartOffset + seg.tileCount * tileLength + cornerHalf;

        segments.Add(seg);
    }

    int ChooseTurn(Vector3 heading)
    {
        // Heading forward (+Z): turn either way.
        // Heading sideways: always turn back toward +Z, so the track never
        // doubles back and can never cross itself.
        if (Vector3.Dot(heading, Vector3.forward) > 0.5f)
            return Random.value < 0.5f ? -1 : 1;

        return Vector3.Cross(heading, Vector3.forward).y > 0f ? 1 : -1;
    }

    void BuildPiecesForSegment(int segIndex)
    {
        Segment seg = GetSegment(segIndex);
        piecesBuiltForSegment = segIndex;

        if (seg.turnSign != 0)
        {
            pieces.Add(new Piece
            {
                center = seg.start,
                rotation = seg.Rotation,
                length = trackWidth,
                isCorner = true,
                startDistance = seg.startDistance - trackWidth / 2f,
                endDistance = seg.startDistance + trackWidth / 2f
            });
        }

        for (int i = 0; i < seg.tileCount; i++)
        {
            float tileStart = seg.startDistance + seg.straightStartOffset + i * tileLength;
            pieces.Add(new Piece
            {
                center = seg.GetPoint(tileStart + tileLength / 2f, 0f),
                rotation = seg.Rotation,
                length = tileLength,
                isCorner = false,
                startDistance = tileStart,
                endDistance = tileStart + tileLength
            });
        }
    }
}
