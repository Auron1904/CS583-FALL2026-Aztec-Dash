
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
    public float Distance => Mathf.Max(0f, transform.position.z - startZ);

    private float startZ;

    private CharacterController controller;
    private int currentLane = 1;
    private float verticalVelocity;

    private bool isSliding = false;
    private float slideTimer = 0f;
    private bool isGameOver = false;

    // Input buffering / ground forgiveness
    private float jumpBufferTimer;
    private float slideBufferTimer;
    private float coyoteTimer;
    private bool slideOnLanding;

    // Animator on the BruteModel child (optional, null-safe)
    private Animator animator;

    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int SlideHash = Animator.StringToHash("Slide");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int RunSpeedHash = Animator.StringToHash("RunSpeed");

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        startZ = transform.position.z;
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

        // Lane movement
        float targetX = (currentLane - 1) * laneDistance;
        float horizontalMovement =
            Mathf.MoveTowards(transform.position.x, targetX, laneChangeSpeed * dt)
            - transform.position.x;

        Vector3 movement = new Vector3(
            horizontalMovement,
            verticalVelocity * dt,
            forwardSpeed * speedMultiplier * dt
        );

        controller.Move(movement);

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
        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            currentLane--;

        if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            currentLane++;

        currentLane = Mathf.Clamp(currentLane, 0, 2);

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

    /// <summary>
    /// Kills the player: stops movement, blocks input, plays the death
    /// animation and fires OnPlayerDied. Safe to call more than once.
    /// </summary>
    public void Die()
    {
        if (isGameOver)
            return;

        isGameOver = true;      // Update() stops reading input from here on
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
}
