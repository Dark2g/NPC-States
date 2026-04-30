using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerController : NetworkBehaviour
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

    // Animator state synced from owner → all remote clients (no RPCs needed)
    private readonly NetworkVariable<float> _netVelocity = new(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<int> _netJumpCount = new(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private Rigidbody _rigidbody;
    private Animator  _animator;
    private Vector2   _moveInput;
    private bool      _jumpRequested;
    private bool      _isGrounded;

    // Stored to unsubscribe properly on despawn
    private NetworkVariable<float>.OnValueChangedDelegate _onVelocityChanged;
    private NetworkVariable<int>.OnValueChangedDelegate   _onJumpCountChanged;

    // ──────────────────────────────────────────────
    // Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _animator  = GetComponent<Animator>();
        _rigidbody.freezeRotation = true;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            // Remote instance: disable input, let ClientNetworkTransform drive position
            PlayerInput playerInput = GetComponent<PlayerInput>();
            if (playerInput != null) playerInput.enabled = false;
            _rigidbody.isKinematic = true;

            // Mirror animator state from the owner's NetworkVariables
            _onVelocityChanged  = (_, v)     => _animator.SetFloat(AnimVelocity, v);
            _onJumpCountChanged = (prev, cur) => { if (cur != prev) _animator.SetTrigger(AnimJump); };
            _netVelocity.OnValueChanged  += _onVelocityChanged;
            _netJumpCount.OnValueChanged += _onJumpCountChanged;
            return;
        }

        // Local owner: configure camera and lock cursor
        Camera.main?.GetComponent<CameraFollow>()?.SetTarget(transform);
    }

    public override void OnNetworkDespawn()
    {
        if (_onVelocityChanged  != null) _netVelocity.OnValueChanged  -= _onVelocityChanged;
        if (_onJumpCountChanged != null) _netJumpCount.OnValueChanged -= _onJumpCountChanged;
    }

    // ──────────────────────────────────────────────
    // Input (SendMessages from PlayerInput)
    // ──────────────────────────────────────────────

    /// <summary>Receives Move input from the Input System.</summary>
    public void OnMove(InputValue value)
    {
        if (!IsOwner) return;
        _moveInput = value.Get<Vector2>();
    }

    /// <summary>Receives Jump input from the Input System.</summary>
    public void OnJump(InputValue value)
    {
        if (!IsOwner) return;
        if (value.isPressed && _isGrounded)
            _jumpRequested = true;
    }

    // ──────────────────────────────────────────────
    // Update / FixedUpdate
    // ──────────────────────────────────────────────

    private void Update()
    {
        if (!IsOwner) return;
        CheckGrounded();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;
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
        _netJumpCount.Value++;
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
        _netVelocity.Value = speed;
    }
}
