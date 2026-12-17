
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Running Speed")]
    public float forwardSpeed = 6f;
    public float maxForwardSpeed = 15f;
    public float speedIncreaseRate = 0.1f;
    public float speedMultiplier = 1f;

    [Header("Lane Movement")]
    public float laneDistance = 3f;
    public float laneChangeSpeed = 16f;

    [Header("Jumping and Sliding")]
    public float jumpHeight = 2f;
    public float gravity = -20f;
    public float slideDuration = 1f;

    [Header("Control Feel")]
    [Tooltip("Extra gravity while falling (1 = same as rising). Higher = snappier, less floaty jumps.")]
    public float fallGravityMultiplier = 1.5f;

    [Tooltip("Downward speed when slide is pressed in the air (fast-fall).")]
    public float fastFallSpeed = 25f;

    [Tooltip("How long (seconds) a jump/slide press is remembered if it can't happen yet.")]
    public float inputBufferTime = 0.15f;

    [Tooltip("How long (seconds) after losing ground contact a jump is still allowed.")]
    public float coyoteTime = 0.1f;

    [Header("Animation")]
    [Tooltip("Forward speed at which the run animation plays at normal speed.")]
    public float runAnimationBaseSpeed = 6f;
    public float minRunAnimationSpeed = 1f;
    public float maxRunAnimationSpeed = 1.6f;

    [Header("Turning")]
    [Tooltip("How far (m) before a corner's centre a turn press (A/D) is accepted.")]
    public float turnWindowBefore = 6f;

    [Header("Death Audio")]
    [SerializeField] private AudioClip[] impactClips;
    [SerializeField] private AudioClip[] screamClips;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.8f;
    [SerializeField] private int echoCount = 3;
    [SerializeField] private float echoDelay = 0.35f;
    [SerializeField, Range(0f, 1f)] private float echoFade = 0.5f;
    private AudioSource deathSource;

    [Tooltip("How far (m) past a corner's centre a turn press is still accepted.")]
    public float turnWindowAfter = 3.5f;

    [Tooltip("Sideways speed used to settle into a lane right after a turn.")]
    public float turnSnapSpeed = 30f;

    [Tooltip("How fast (degrees/second) the player rotates to face the new direction.")]
    public float turnRotationSpeed = 720f;

    [Tooltip("Falling below this height (e.g. after missing a turn) kills the player.")]
    public float fallDeathHeight = -4f;

    private const float StandingHeight = 2f;
    private const float SlidingHeight = 1f;
    private static readonly Vector3 StandingCenter = Vector3.zero;
    private static readonly Vector3 SlidingCenter = new Vector3(0f, -0.5f, 0f);

    // ---- Public API for other systems (UI, menus, camera) ----

    /// <summary>Fired once, the moment the player dies.</summary>
    public event System.Action OnPlayerDied;

    /// <summary>True after the player has died.</summary>
    public bool IsDead => isGameOver;

    /// <summary>Meters traveled forward since the run started.</summary>
    public float Distance => odometer;

    /// <summary>Position along the track (see TrackPath) — used by the spawners.</summary>
    public float PathDistance => pathDistance;

    /// <summary>Direction the track runs where the player is.</summary>
    public Vector3 PathForward => CurrentSegment != null ? CurrentSegment.direction : Vector3.forward;

    /// <summary>The track's right-hand direction where the player is.</summary>
    public Vector3 PathRight => CurrentSegment != null ? CurrentSegment.right : Vector3.right;

    /// <summary>Point on the track's centre line level with the player.</summary>
    public Vector3 PathCenter => CurrentSegment != null
        ? CurrentSegment.GetPoint(pathDistance, 0f)
        : new Vector3(0f, 0f, transform.position.z);

    /// <summary>Sideways offset from the track centre (negative = left).</summary>
    public float LateralOffset => lateral;

    private TrackPath track;
    private int segmentIndex;
    private float pathDistance;
    private float lateral;
    private float odometer;
    private bool turnSnap;

    private TrackPath.Segment CurrentSegment => track != null ? track.GetSegment(segmentIndex) : null;

    private CharacterController controller;
    private int currentLane = 1;
    private float verticalVelocity;

    private bool isSliding = false;
    private float slideTimer = 0f;
    private bool isGameOver = false;
    private float speedBeforeDeath;

    // Input buffering / ground forgiveness
    private float jumpBufferTimer;
    private float slideBufferTimer;
    private float coyoteTimer;
    private bool slideOnLanding;

    // Animator on the BruteModel child (optional, null-safe)
    private Animator animator;

    [Header("Audio")]
    [SerializeField] private AudioClip[] movementClips;
    [SerializeField, Range(0f, 1f)] private float movementVolume = 0.7f;
    private AudioSource sfxSource;

    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int SlideHash = Animator.StringToHash("Slide");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int RunSpeedHash = Animator.StringToHash("RunSpeed");

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        // Place the player on the track: distance along it + sideways offset
        track = TrackPath.Instance;
        TrackPath.Segment seg = track.GetSegmentAt(transform.position.z);
        Vector3 rel = transform.position - seg.start;
        rel.y = 0f;

        segmentIndex = seg.index;
        pathDistance = seg.startDistance + Vector3.Dot(rel, seg.direction);
        lateral = Vector3.Dot(rel, seg.right);
        currentLane = Mathf.Clamp(Mathf.RoundToInt(lateral / laneDistance) + 1, 0, 2);
        transform.rotation = seg.Rotation;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        deathSource = gameObject.AddComponent<AudioSource>();
        deathSource.playOnAwake = false;
    }

    void PlayMovementSound()
    {
        if (movementClips == null || movementClips.Length == 0) return;
    sfxSource.PlayOneShot(movementClips[Random.Range(0, movementClips.Length)], movementVolume);    
    }

    void Update()
    {
        if (isGameOver)
        {
            // Keep falling after death so the body never freezes mid-air
            ApplyGravity(controller.isGrounded);
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        float dt = Time.deltaTime;

        // Gradually increase running speed
        forwardSpeed = Mathf.Min(forwardSpeed + speedIncreaseRate * dt, maxForwardSpeed);

        ReadInput(keyboard, dt);

        // Ground check with a short grace period (coyote time) so a jump
        // pressed during a one-frame ground flicker isn't swallowed
        bool grounded = controller.isGrounded;
        coyoteTimer = grounded ? coyoteTime : coyoteTimer - dt;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            // Jump (also cancels a slide)
            StartJump();
            grounded = false;
        }
        else if (slideBufferTimer > 0f && !isSliding)
        {
            if (grounded)
            {
                StartSlide();
            }
            else
            {
                // Fast-fall: slam down, then slide on landing
                verticalVelocity = Mathf.Min(verticalVelocity, -fastFallSpeed);
                slideOnLanding = true;
            }
            slideBufferTimer = 0f;
        }

        // Slide timer
        if (isSliding)
        {
            slideTimer -= dt;
            if (slideTimer <= 0f)
                StopSlide();
        }

        ApplyGravity(grounded);

        // Forward along the track
        float forwardStep = forwardSpeed * speedMultiplier * dt;
        pathDistance += forwardStep;
        odometer += forwardStep;

        // Lane movement (sideways from the track centre); faster right after a turn
        float targetLateral = (currentLane - 1) * laneDistance;
        float lateralSpeed = turnSnap ? Mathf.Max(laneChangeSpeed, turnSnapSpeed) : laneChangeSpeed;
        lateral = Mathf.MoveTowards(lateral, targetLateral, lateralSpeed * dt);
        if (Mathf.Approximately(lateral, targetLateral))
            turnSnap = false;

        TrackPath.Segment seg = CurrentSegment;

        // Move toward where the track says we should be; vertical comes from jumping/gravity
        Vector3 movement = seg.GetPoint(pathDistance, lateral) - transform.position;
        movement.y = verticalVelocity * dt;

        controller.Move(movement);

        // Face along the track (smoothly swings round after a turn)
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, seg.Rotation, turnRotationSpeed * dt);

        // Missed a turn and ran off the edge
        if (transform.position.y < fallDeathHeight)
        {
            Die(true);
            return;
        }

        // Finish a fast-fall: start the queued slide on the exact frame we land,
        // so the Animator goes straight from Jump into Slide
        if (slideOnLanding && controller.isGrounded)
        {
            slideOnLanding = false;
            if (!isSliding)
                StartSlide();
        }

        UpdateAnimator();
    }

    void ReadInput(Keyboard keyboard, float dt)
    {
        // A/D: turn at a corner if one is in range, otherwise change lanes
        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            HandleSideInput(-1);

        if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            HandleSideInput(1);

        // Buffered presses: remembered for inputBufferTime seconds
        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            jumpBufferTimer = inputBufferTime;
        else
            jumpBufferTimer -= dt;

        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            slideBufferTimer = inputBufferTime;
        else
            slideBufferTimer -= dt;
    }

    void HandleSideInput(int direction)
    {
        if (TryTurn(direction))
        {
            PlayMovementSound();
            return;
        }

        int newLane = Mathf.Clamp(currentLane + direction, 0, 2);
        if (newLane == currentLane) return; // already at the edge, so no sound

        currentLane = newLane;
        PlayMovementSound();
    }

    /// <summary>Turns onto the next segment if a corner in this direction is within reach.</summary>
    bool TryTurn(int direction)
    {
        if (track == null)
            return false;

        TrackPath.Segment next = track.GetSegment(segmentIndex + 1);
        if (next.turnSign == 0 || next.turnSign != direction)
            return false;

        // Distance from the corner's centre (negative = before it)
        float fromCorner = pathDistance - next.startDistance;
        if (fromCorner < -turnWindowBefore || fromCorner > turnWindowAfter)
            return false;

        // Re-express our position relative to the new segment
        Vector3 rel = transform.position - next.start;
        rel.y = 0f;

        segmentIndex = next.index;
        pathDistance = next.startDistance + Vector3.Dot(rel, next.direction);
        lateral = Vector3.Dot(rel, next.right);

        // Stay in the same lane (left stays left); turnSnap slides us into it
        // quickly, which reads as swinging round the corner
        turnSnap = true;

        return true;
    }

    void ApplyGravity(bool grounded)
    {
        float g = gravity;

        // Fall faster than we rise for a snappier jump arc
        if (!grounded && verticalVelocity < 0f)
            g *= fallGravityMultiplier;

        verticalVelocity += g * Time.deltaTime;
    }

    void StartJump()
    {
        PlayMovementSound();

        if (isSliding)
            StopSlide();

        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        jumpBufferTimer = 0f;
        slideBufferTimer = 0f;
        coyoteTimer = 0f;
        slideOnLanding = false;

        if (animator != null)
        {
            animator.ResetTrigger(SlideHash);
            animator.SetTrigger(JumpHash);
        }
    }

    void StartSlide()
    {
        PlayMovementSound();

        isSliding = true;
        slideTimer = slideDuration;

        controller.height = SlidingHeight;
        controller.center = SlidingCenter;

        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(SlideHash);
        }
    }

    void StopSlide()
    {
        // Restore normal collision height
        controller.height = StandingHeight;
        controller.center = StandingCenter;

        isSliding = false;
    }

    void UpdateAnimator()
    {
        if (animator == null)
            return;

        animator.SetBool(IsGroundedHash, controller.isGrounded);

        // Speed the run cycle up as the player gets faster so feet don't skate
        float speed = forwardSpeed * speedMultiplier;
        float runAnimSpeed = runAnimationBaseSpeed > 0f ? speed / runAnimationBaseSpeed : 1f;
        animator.SetFloat(RunSpeedHash,
            Mathf.Clamp(runAnimSpeed, minRunAnimationSpeed, maxRunAnimationSpeed));
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isGameOver)
            return;

        Obstacle obstacle = hit.gameObject.GetComponentInParent<Obstacle>();

        if (obstacle != null)
        {
            PlayerEffects effects = GetComponent<PlayerEffects>();

            // Check whether the shield protects the player
            if (effects != null && effects.TryAbsorbHit())
            {
                // Disable the obstacle immediately
                obstacle.gameObject.SetActive(false);

                Destroy(obstacle.gameObject);

                return;
            }

            Die();
        }
    }

    AudioClip RandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    void PlayDeathClip(AudioClip clip, float volume)
    {
        if (clip != null) deathSource.PlayOneShot(clip, volume);
    }

    System.Collections.IEnumerator PlayEcho(AudioClip clip)
    {
        float volume = deathVolume;

        for (int i = 0; i <= echoCount; i++) // original + echoes
        {
            PlayDeathClip(clip, volume);
            volume *= echoFade;
            yield return new WaitForSecondsRealtime(echoDelay);
        }
    }

    /// <summary>
    /// Kills the player: stops movement, blocks input, plays the death
    /// animation and fires OnPlayerDied. Safe to call more than once.
    /// </summary>
    public void Die(bool fell = false)
    {
        if (isGameOver)
            return;

        if (fell)
        {
            StartCoroutine(PlayEcho(RandomClip(screamClips)));
        }
        else
        {
            PlayDeathClip(RandomClip(impactClips), deathVolume);
            PlayDeathClip(RandomClip(screamClips), deathVolume);
        }
        if (isGameOver)
            return;

        speedBeforeDeath = forwardSpeed;

        isGameOver = true;
        forwardSpeed = 0f;      // stop running forward

        jumpBufferTimer = 0f;
        slideBufferTimer = 0f;
        slideOnLanding = false;

        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.ResetTrigger(SlideHash);
            animator.SetTrigger(DieHash);
        }

        OnPlayerDied?.Invoke();
    }

    public bool TryRevive()
    {
        if (!isGameOver || track == null || controller == null)
            return false;

        TrackPath.Segment seg = CurrentSegment;

        if (seg == null)
            return false;

        // Find a safe position near where the player died.
        float safeDistance;
        int safeLane;
        Vector3 safePosition;

        if (!FindSafeRevivalPosition(
            seg,
            out safeDistance,
            out safeLane,
            out safePosition))
        {
            Debug.LogWarning("No safe revival position found.");
            return false;
        }

        // Clear existing blessings and curses.
        PlayerEffects effects = GetComponent<PlayerEffects>();

        if (effects != null)
            effects.ClearEffect();

        // Reset movement and input.
        verticalVelocity = -2f;
        jumpBufferTimer = 0f;
        slideBufferTimer = 0f;
        coyoteTimer = 0f;

        slideOnLanding = false;
        isSliding = false;
        slideTimer = 0f;
        turnSnap = false;

        // Restore the player's position and collider.
        controller.enabled = false;

        controller.height = StandingHeight;
        controller.center = StandingCenter;

        pathDistance = safeDistance;
        currentLane = safeLane;
        lateral = (safeLane - 1) * laneDistance;

        transform.position = safePosition;
        transform.rotation = seg.Rotation;

        controller.enabled = true;

        // Restore running speed.
        forwardSpeed = speedBeforeDeath;

        // Reset the death animation.
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);

            animator.ResetTrigger(DieHash);
            animator.ResetTrigger(JumpHash);
            animator.ResetTrigger(SlideHash);

            animator.SetBool(IsGroundedHash, true);
        }

        isGameOver = false;

        Debug.Log("Player successfully revived!");

        return true;
    }

    private bool FindSafeRevivalPosition(
        TrackPath.Segment seg,
        out float safeDistance,
        out int safeLane,
        out Vector3 safePosition)
    {
        safeDistance = 0f;
        safeLane = 1;
        safePosition = Vector3.zero;

        float minDistance =
            seg.startDistance + seg.straightStartOffset + 2f;

        float maxDistance =
            seg.EndDistance - 8f;

        if (maxDistance < minDistance)
            return false;

        float startDistance = Mathf.Clamp(
            pathDistance - 2f,
            minDistance,
            maxDistance
        );

        Physics.SyncTransforms();

        // Search backwards for a safe position.
        for (float distance = startDistance;
             distance >= minDistance &&
             distance >= startDistance - 20f;
             distance -= 1f)
        {
            // Try the current lane first, then other lanes.
            for (int i = 0; i < 3; i++)
            {
                int lane = (currentLane + i) % 3;

                float offset = (lane - 1) * laneDistance;

                Vector3 point = seg.GetPoint(distance, offset);

                // Confirm that ground exists beneath the player.
                RaycastHit[] groundHits = Physics.RaycastAll(
                    point + Vector3.up * 5f,
                    Vector3.down,
                    6f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );

                bool hasGround = false;

                foreach (RaycastHit hit in groundHits)
                {
                    if (hit.collider.transform.IsChildOf(transform))
                        continue;

                    if (hit.collider.GetComponentInParent<Obstacle>() != null)
                        continue;

                    if (Mathf.Abs(hit.point.y) < 0.2f &&
                        hit.normal.y > 0.7f)
                    {
                        hasGround = true;
                        break;
                    }
                }

                if (!hasGround)
                    continue;

                Vector3 position = point + Vector3.up * 1.1f;

                // Check for obstacles at and ahead of the position.
                Collider[] nearbyColliders = Physics.OverlapBox(
                    position + seg.direction * 2f,
                    new Vector3(0.7f, 1.1f, 3f),
                    seg.Rotation,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );

                bool blocked = false;

                foreach (Collider nearby in nearbyColliders)
                {
                    if (nearby.GetComponentInParent<Obstacle>() != null)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (blocked)
                    continue;

                safeDistance = distance;
                safeLane = lane;
                safePosition = position;

                return true;
            }
        }

        return false;
    }
}
