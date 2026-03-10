using UnityEngine;

/// <summary>
/// MouseLook — controls first-person camera rotation via mouse input.
///
/// SETUP:
///   1. Attach this script to the Player (root) GameObject.
///   2. Assign the 'playerCamera' field to the Camera child object.
///   3. The Player body rotates on the Y axis (horizontal); the Camera rotates on the X axis (vertical).
///   4. Call LockCursor() at game start and UnlockCursor() in a pause menu.
///
/// HOW IT WORKS:
///   Mouse.X delta → rotate Player around world Y axis (left/right look)
///   Mouse.Y delta → rotate Camera around local X axis (up/down look), clamped to avoid flipping
/// </summary>
public class MouseLook : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Camera child object that tilts up and down")]
    public Transform playerCamera;

    [Header("Sensitivity")]
    [Tooltip("Mouse sensitivity. Increase for faster turning.")]
    [Range(10f, 500f)]
    public float mouseSensitivity = 150f;

    [Header("Vertical Clamp")]
    [Tooltip("Maximum degrees the player can look upward")]
    [Range(45f, 90f)]
    public float lookUpLimit = 80f;

    [Tooltip("Maximum degrees the player can look downward")]
    [Range(45f, 90f)]
    public float lookDownLimit = 80f;

    // ─── Private State ────────────────────────────────────────────────────────
    private float _xRotation = 0f;   // Current vertical tilt (Camera)
    private bool  _cursorLocked = true;

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        LockCursor();

        if (playerCamera == null)
        {
            Debug.LogWarning("[MouseLook] playerCamera is not assigned. Looking for Camera in children.");
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) playerCamera = cam.transform;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        HandleCursorToggle();

        if (_cursorLocked)
            ApplyMouseLook();
    }

    /// <summary>Read mouse delta and rotate Player (Y) + Camera (X).</summary>
    private void ApplyMouseLook()
    {
        // Raw mouse movement this frame
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Accumulate and clamp vertical rotation
        _xRotation -= mouseY;
        _xRotation  = Mathf.Clamp(_xRotation, -lookUpLimit, lookDownLimit);

        // Apply vertical tilt to Camera only
        if (playerCamera != null)
            playerCamera.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);

        // Rotate entire Player body horizontally
        transform.Rotate(Vector3.up * mouseX);
    }

    /// <summary>Toggle cursor lock with Escape key.</summary>
    private void HandleCursorToggle()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_cursorLocked) UnlockCursor();
            else               LockCursor();
        }
    }

    // ─── Public Helpers ───────────────────────────────────────────────────────
    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
        _cursorLocked    = true;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
        _cursorLocked    = false;
    }

    public bool IsCursorLocked => _cursorLocked;
}
