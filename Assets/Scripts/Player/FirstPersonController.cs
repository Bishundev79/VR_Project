using UnityEngine;

/// <summary>
/// FirstPersonController — handles WASD movement and gravity for a first-person player.
/// 
/// SETUP:
///   1. Attach this script to the Player GameObject.
///   2. Ensure the Player has a CharacterController component (radius 0.4, height 1.8).
///   3. Assign the 'playerCamera' field in the Inspector to the Camera child object.
///   4. Set the Player's Tag to "Player".
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Walking speed in metres per second")]
    public float walkSpeed = 4.0f;

    [Tooltip("Sprint speed multiplier (hold Left Shift to sprint)")]
    public float sprintMultiplier = 1.7f;

    [Tooltip("Gravity strength applied to the player")]
    public float gravity = -9.81f;

    [Tooltip("How fast the player snaps to the ground surface")]
    public float groundSnapDistance = 0.4f;

    [Header("Ground Detection")]
    [Tooltip("Transform at the bottom of the player capsule for ground checks")]
    public Transform groundCheck;

    [Tooltip("Radius of the sphere cast for ground detection")]
    public float groundCheckRadius = 0.3f;

    [Tooltip("Layer mask that counts as 'ground'")]
    public LayerMask groundMask;

    // ─── Private State ────────────────────────────────────────────────────────
    private CharacterController _controller;
    private Vector3 _velocity;          // Current vertical velocity (for gravity)
    private bool _isGrounded;

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        _controller = GetComponent<CharacterController>();

        // Auto-create a ground check point if not assigned
        if (groundCheck == null)
        {
            GameObject gc = new GameObject("GroundCheck");
            gc.transform.SetParent(transform);
            gc.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            groundCheck = gc.transform;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        HandleGroundCheck();
        HandleMovement();
        HandleGravity();
    }

    /// <summary>Sphere-cast downward to detect whether the player is standing on ground.</summary>
    private void HandleGroundCheck()
    {
        _isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundMask
        );

        // Reset downward velocity when grounded
        if (_isGrounded && _velocity.y < 0f)
        {
            _velocity.y = -2f;   // Small downward snap keeps CharacterController grounded
        }
    }

    /// <summary>Read axis input and move the character in the XZ plane (horizontal).</summary>
    private void HandleMovement()
    {
        // Unity Input Manager axes (set in Project Settings → Input Manager)
        float horizontal = Input.GetAxis("Horizontal");  // A / D
        float vertical   = Input.GetAxis("Vertical");    // W / S

        // Build a movement vector relative to the player's facing direction
        Vector3 moveDir = transform.right * horizontal + transform.forward * vertical;

        // Clamp diagonal movement so it does not exceed max speed
        if (moveDir.magnitude > 1f)
            moveDir.Normalize();

        // Sprint
        float currentSpeed = walkSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
            currentSpeed *= sprintMultiplier;

        // Apply horizontal movement via CharacterController (collision-safe)
        _controller.Move(moveDir * currentSpeed * Time.deltaTime);
    }

    /// <summary>Apply constant downward gravity acceleration.</summary>
    private void HandleGravity()
    {
        _velocity.y += gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }

    // ─── Gizmos for Editor Debugging ─────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = _isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
