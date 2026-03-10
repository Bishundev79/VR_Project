using UnityEngine;
using System.Collections;

/// <summary>
/// DoorController — animates a door hinge to open and close smoothly.
/// Implements IInteractable so the InteractionSystem can trigger it.
///
/// SETUP:
///   1. Create an empty GameObject at the door's HINGE position — name it "DoorPivot".
///   2. Make the actual Door mesh a CHILD of DoorPivot.
///   3. Attach DoorController.cs to DoorPivot (NOT the mesh child).
///   4. Set Layer of DoorPivot's BoxCollider to "Interactable".
///   5. Adjust 'openAngle' to match which direction the door swings (positive = inward).
///
/// HOW THE HINGE WORKS:
///   The mesh is offset from DoorPivot's centre (placed at the hinge edge).
///   Rotating DoorPivot sweeps the door around the hinge correctly.
/// </summary>
public class DoorController : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    [Tooltip("Target Y-axis rotation angle when fully open (local space)")]
    public float openAngle = 90f;

    [Tooltip("Speed of the opening / closing animation")]
    public float animationSpeed = 2.5f;

    [Header("Locked")]
    [Tooltip("If true, the door cannot be opened")]
    public bool isLocked = false;

    [Tooltip("Message shown when trying to open a locked door")]
    public string lockedMessage = "Locked";

    [Header("Audio (Optional)")]
    public AudioClip openSound;
    public AudioClip closeSound;

    // ─── Private State ────────────────────────────────────────────────────────
    private bool          _isOpen     = false;
    private bool          _isAnimating = false;
    private AudioSource   _audio;
    private Quaternion    _closedRotation;
    private Quaternion    _openRotation;

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        _closedRotation = transform.localRotation;
        _openRotation   = Quaternion.Euler(0f, openAngle, 0f) * _closedRotation;

        _audio = GetComponent<AudioSource>();
        if (_audio == null && (openSound != null || closeSound != null))
            _audio = gameObject.AddComponent<AudioSource>();
    }

    // ─── IInteractable ────────────────────────────────────────────────────────
    public string GetInteractionPrompt()
    {
        if (isLocked) return lockedMessage;
        return _isOpen ? "Close Door" : "Open Door";
    }

    public void Interact()
    {
        if (isLocked || _isAnimating) return;
        ToggleDoor();
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void ToggleDoor()
    {
        _isOpen = !_isOpen;
        StartCoroutine(AnimateDoor(_isOpen ? _openRotation : _closedRotation));
        PlayDoorSound(_isOpen);
    }

    /// <summary>Smoothly rotate the door pivot to the target rotation.</summary>
    private IEnumerator AnimateDoor(Quaternion targetRotation)
    {
        _isAnimating = true;

        while (Quaternion.Angle(transform.localRotation, targetRotation) > 0.1f)
        {
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                targetRotation,
                animationSpeed * Time.deltaTime
            );
            yield return null;
        }

        // Snap to final value to avoid float drift
        transform.localRotation = targetRotation;
        _isAnimating = false;
    }

    private void PlayDoorSound(bool opening)
    {
        if (_audio == null) return;
        AudioClip clip = opening ? openSound : closeSound;
        if (clip != null) _audio.PlayOneShot(clip);
    }

    // ─── Public API ───────────────────────────────────────────────────────────
    public bool IsOpen   => _isOpen;
    public bool IsLocked
    {
        get => isLocked;
        set => isLocked = value;
    }
}
