
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;

    public Vector3 offset = new Vector3(0, 4, -8);

    public float smoothSpeed = 5f;

    [Header("Lane Follow")]
    [Tooltip("How much the camera follows the player's sideways position (0 = stay centered, 1 = follow fully).")]
    [Range(0f, 1f)]
    public float laneFollowAmount = 0.5f;

    [Tooltip("If on, the camera stays locked to the player's forward position (no trailing at high speed).")]
    public bool lockForwardFollow = true;

    [Header("Turns")]
    [Tooltip("How quickly the camera swings round to face the new direction after a turn.")]
    public float turnSmoothSpeed = 5f;

    [Tooltip("The camera stops following the player down below this height (e.g. falling off the track).")]
    public float minFollowHeight = -1f;

    [Header("Death Shake")]
    public float shakeDuration = 0.4f;
    public float shakeMagnitude = 0.3f;

    private PlayerController playerController;
    private Vector3 basePosition;   // follow position before shake is added
    private float shakeTimer;
    private float activeShakeDuration;
    private float activeShakeMagnitude;

    // Follow state, measured along the track the player is on
    private bool initialized;
    private float pitch;            // camera tilt from the scene setup
    private Quaternion yaw;         // smoothed facing (swings round at turns)
    private float camLateral;       // sideways offset of the follow point from the track centre
    private float camForward;       // forward offset of the follow point (eases out after a turn)
    private Vector3 lastAnchor;
    private Vector3 lastCenter;
    private Vector3 lastForward;

    void Awake()
    {
        basePosition = transform.position;
        pitch = transform.eulerAngles.x;
    }

    void OnEnable()
    {
        if (player != null)
            playerController = player.GetComponent<PlayerController>();

        if (playerController != null)
            playerController.OnPlayerDied += HandlePlayerDied;
    }

    void OnDisable()
    {
        if (playerController != null)
            playerController.OnPlayerDied -= HandlePlayerDied;
    }

    void LateUpdate()
    {
        if (player == null)
            return;

        // Smoothing factors that behave the same at any frame rate
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        float tTurn = 1f - Mathf.Exp(-turnSmoothSpeed * Time.deltaTime);

        // Where the track is and which way it runs at the player
        Vector3 forward, right, center;
        float lateral;
        if (playerController != null)
        {
            forward = playerController.PathForward;
            right = playerController.PathRight;
            center = playerController.PathCenter;
            lateral = playerController.LateralOffset;
        }
        else
        {
            forward = Vector3.forward;
            right = Vector3.right;
            center = new Vector3(0f, 0f, player.position.z);
            lateral = player.position.x;
        }

        if (!initialized)
        {
            yaw = Quaternion.LookRotation(forward);
            camLateral = lateral * laneFollowAmount;
            camForward = 0f;
            initialized = true;
        }
        else if (Vector3.Dot(forward, lastForward) < 0.99f)
        {
            // The player just turned: re-measure last frame's follow point
            // against the new direction so the camera doesn't jump
            Vector3 rel = lastAnchor - center;
            rel.y = 0f;
            camLateral = Vector3.Dot(rel, right);
            camForward = Vector3.Dot(rel, forward);
        }
        else if (!lockForwardFollow)
        {
            // Let the follow point trail behind as the player runs ahead
            camForward -= Vector3.Dot(center - lastCenter, forward);
        }

        // Ease toward the player's lane, and toward zero forward offset
        camLateral = Mathf.Lerp(camLateral, lateral * laneFollowAmount, t);
        camForward = Mathf.Lerp(camForward, 0f, lockForwardFollow ? tTurn : t);

        Vector3 anchor = center + right * camLateral + forward * camForward;

        // Swing round smoothly to face along the track
        yaw = Quaternion.Slerp(yaw, Quaternion.LookRotation(forward), tTurn);

        Vector3 target = anchor + yaw * new Vector3(offset.x, 0f, offset.z);
        target.y = Mathf.Max(player.position.y, minFollowHeight) + offset.y;

        basePosition.x = target.x;
        basePosition.z = target.z;
        basePosition.y = Mathf.Lerp(basePosition.y, target.y, t);

        transform.position = basePosition + GetShakeOffset();
        transform.rotation = yaw * Quaternion.Euler(pitch, 0f, 0f);

        lastAnchor = anchor;
        lastCenter = center;
        lastForward = forward;
    }

    Vector3 GetShakeOffset()
    {
        if (shakeTimer <= 0f)
            return Vector3.zero;

        shakeTimer -= Time.deltaTime;

        // Strongest at the start, fades out to zero
        float strength = activeShakeMagnitude * Mathf.Clamp01(shakeTimer / activeShakeDuration);
        return Random.insideUnitSphere * strength;
    }

    void HandlePlayerDied()
    {
        Shake(shakeDuration, shakeMagnitude);
    }

    /// <summary>Starts a camera shake. Can also be called by other scripts.</summary>
    public void Shake(float duration, float magnitude)
    {
        activeShakeDuration = Mathf.Max(0.01f, duration);
        activeShakeMagnitude = magnitude;
        shakeTimer = activeShakeDuration;
    }
}
