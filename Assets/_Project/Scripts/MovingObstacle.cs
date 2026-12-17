using UnityEngine;

/// <summary>
/// Slides an obstacle side to side across the track and kills the player on
/// contact from any side (the shield blessing breaks it instead).
/// </summary>
public class MovingObstacle : MonoBehaviour
{
    [Tooltip("How far (m) the obstacle slides each way from where it spawned. 3 = one lane.")]
    public float moveDistance = 3f;

    [Tooltip("How fast the obstacle sweeps back and forth.")]
    public float moveSpeed = 1.5f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        // transform.right (not Vector3.right): the spawner rotates obstacles to
        // face along the track, so this stays "across the track" after turns
        transform.position = startPosition +
            transform.right * Mathf.Sin(Time.time * moveSpeed) * moveDistance;
    }

    // PlayerController only sees obstacles it runs into (OnControllerColliderHit),
    // which misses this one sliding into the player from the side
    void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null || player.IsDead)
            return;

        PlayerEffects effects = player.GetComponent<PlayerEffects>();

        if (effects != null && effects.TryAbsorbHit())
        {
            // Disable right away so the solid collider can't also hit the
            // player this frame (Destroy only happens at the end of the frame)
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        player.Die();
    }
}
