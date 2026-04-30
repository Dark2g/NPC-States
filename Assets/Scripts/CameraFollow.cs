using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Smooth third-person camera. Orbits freely with the mouse.
/// SetTarget() must be called by the local player on spawn (NetworkBehaviour.OnNetworkSpawn).
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Orbit")]
    [SerializeField] private float mouseSensitivity = 0.2f;
    [SerializeField] private float minPitch         = -20f;
    [SerializeField] private float maxPitch         =  60f;

    [Header("Distance")]
    [SerializeField] private float distance     = 8f;
    [SerializeField] private float heightOffset = 1.5f;

    [Header("Smoothing")]
    [SerializeField] private float positionSmoothTime = 0.12f;

    // Flat (XZ) camera axes consumed by PlayerController for camera-relative movement
    public Vector3 FlatForward { get; private set; }
    public Vector3 FlatRight   { get; private set; }

    private Transform _target;
    private float     _yaw;
    private float     _pitch;
    private Vector3   _positionVelocity;

    private void Awake()
    {
        _yaw   = transform.eulerAngles.y;
        _pitch = transform.eulerAngles.x;
        UpdateFlatDirections();
    }

    /// <summary>
    /// Called by the local player's PlayerController on NetworkSpawn to register itself
    /// as the camera target and lock the cursor.
    /// </summary>
    public void SetTarget(Transform target)
    {
        _target = target;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    private void LateUpdate()
    {
        if (_target == null) return;

        ReadMouseOrbit();
        ApplyOrbit();
    }

    private void ReadMouseOrbit()
    {
        Vector2 delta = Mouse.current.delta.ReadValue();
        _yaw   += delta.x * mouseSensitivity;
        _pitch  = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
    }

    private void ApplyOrbit()
    {
        Quaternion rotation   = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3    pivotPoint = _target.position + Vector3.up * heightOffset;
        Vector3    desiredPos = pivotPoint - rotation * Vector3.forward * distance;

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPos, ref _positionVelocity, positionSmoothTime);

        transform.LookAt(pivotPoint);
        UpdateFlatDirections();
    }

    private void UpdateFlatDirections()
    {
        FlatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        FlatRight   = Vector3.ProjectOnPlane(transform.right,   Vector3.up).normalized;
    }
}
