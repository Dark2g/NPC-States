using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Single-player player controller. Handles movement, rotation, jumping and animator sync.
/// Requires a Rigidbody and an Animator on the same GameObject.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerControllerSP : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed     = 5f;
    [SerializeField] private float rotationSpeed = 720f;

    [Header("Jump")]
    [SerializeField] private float     jumpForce           = 5f;
    [SerializeField] private LayerMask groundLayer         = ~0;
    [SerializeField] private float     groundCheckDistance = 0.15f;

    private static readonly int AnimVelocity = Animator.StringToHash("Velocity");
    private static readonly int AnimJump     = Animator.StringToHash("Jump");

    private Rigidbody _rigidbody;
    private Animator  _animator;
    private Vector2   _moveInput;
    private bool      _jumpRequested;
    private bool      _isGrounded;

    // ──────────────────────────────────────────────
    // Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _animator  = GetComponent<Animator>();
        _rigidbody.freezeRotation = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    private void Start()
    {
        // Register this player as the camera target
        CameraFollow cam = Camera.main?.GetComponent<CameraFollow>();
        cam?.SetTarget(transform);
    }

    // ──────────────────────────────────────────────
    // Input (SendMessages from PlayerInput)
    // ──────────────────────────────────────────────

    /// <summary>Receives Move input from the Input System.</summary>
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    /// <summary>Receives Jump input from the Input System.</summary>
    public void OnJump(InputValue value)
    {
        if (value.isPressed && _isGrounded)
            _jumpRequested = true;
    }

    // ──────────────────────────────────────────────
    // Update / FixedUpdate
    // ──────────────────────────────────────────────

    private void Update()
    {
        CheckGrounded();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        Move();

        if (_jumpRequested)
        {
            ApplyJump();
            _jumpRequested = false;
        }
    }

    // ──────────────────────────────────────────────
    // Movement
    // ──────────────────────────────────────────────

    private void Move()
    {
        Vector3 direction = BuildCameraRelativeDirection();

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            _rigidbody.rotation = Quaternion.RotateTowards(
                _rigidbody.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            );
        }

        Vector3 velocity = direction * moveSpeed;
        velocity.y = _rigidbody.velocity.y;
        _rigidbody.velocity = velocity;
    }

    /// <summary>Projects WASD onto the camera's flat XZ axes so movement is always camera-relative.</summary>
    private Vector3 BuildCameraRelativeDirection()
    {
        CameraFollow cam = Camera.main?.GetComponent<CameraFollow>();
        if (cam != null)
            return cam.FlatForward * _moveInput.y + cam.FlatRight * _moveInput.x;

        return new Vector3(_moveInput.x, 0f, _moveInput.y);
    }

    private void ApplyJump()
    {
        _rigidbody.velocity = new Vector3(_rigidbody.velocity.x, 0f, _rigidbody.velocity.z);
        _rigidbody.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        _animator.SetTrigger(AnimJump);
    }

    private void CheckGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        _isGrounded = Physics.Raycast(origin, Vector3.down, groundCheckDistance + 0.1f, groundLayer);
    }

    private void UpdateAnimator()
    {
        float speed = new Vector3(_rigidbody.velocity.x, 0f, _rigidbody.velocity.z).magnitude;
        _animator.SetFloat(AnimVelocity, speed);
    }
}
