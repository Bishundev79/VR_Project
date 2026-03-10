using UnityEngine;
using TMPro;

/// <summary>
/// InteractionSystem — casts a ray from the centre of the camera and detects objects
/// that implement the IInteractable interface. Pressing E triggers the interaction.
///
/// SETUP:
///   1. Attach to the Player GameObject.
///   2. Assign 'interactionCamera' to the Camera child in the Inspector.
///   3. Assign 'promptText' to a TextMeshProUGUI element in the HUD Canvas.
///   4. Ensure interactable objects (doors, light switches) implement IInteractable.
///   5. Set the Layer of interactable objects and add that layer to 'interactableMask'.
///
/// HOW RAYCASTING WORKS:
///   Each frame, Physics.Raycast is called from the camera's position along its forward
///   direction for 'interactionRange' metres. If a RaycastHit occurs on an IInteractable
///   object, the prompt text is shown. On E keypress, Interact() is invoked.
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The camera used as the ray origin")]
    public Transform interactionCamera;

    [Tooltip("UI text element that shows the interaction hint")]
    public TextMeshProUGUI promptText;

    [Header("Settings")]
    [Tooltip("Maximum reach distance for interactions (metres)")]
    public float interactionRange = 2.5f;

    [Tooltip("Layer mask — only objects on these layers are detectable")]
    public LayerMask interactableMask;

    // ─── Private State ────────────────────────────────────────────────────────
    private IInteractable _currentTarget;   // The interactable found this frame
    private RaycastHit    _hitInfo;

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        if (interactionCamera == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) interactionCamera = cam.transform;
            else Debug.LogError("[InteractionSystem] No camera found. Assign interactionCamera.");
        }

        SetPrompt("");
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        ScanForInteractable();
        HandleInteractInput();
    }

    /// <summary>
    /// Casts a ray from the camera centre. If an IInteractable is hit,
    /// store it as the current target and display its prompt text.
    /// </summary>
    private void ScanForInteractable()
    {
        Ray ray = new Ray(interactionCamera.position, interactionCamera.forward);

        bool hit = Physics.Raycast(ray, out _hitInfo, interactionRange, interactableMask);

        if (hit)
        {
            IInteractable interactable = _hitInfo.collider.GetComponent<IInteractable>();

            if (interactable != null)
            {
                _currentTarget = interactable;
                SetPrompt($"[E] {_currentTarget.GetInteractionPrompt()}");
                return;
            }
        }

        // No valid target
        _currentTarget = null;
        SetPrompt("");
    }

    /// <summary>Trigger interaction on E key press.</summary>
    private void HandleInteractInput()
    {
        if (_currentTarget != null && Input.GetKeyDown(KeyCode.E))
        {
            _currentTarget.Interact();
        }
    }

    /// <summary>Update the on-screen prompt text.</summary>
    private void SetPrompt(string message)
    {
        if (promptText != null)
            promptText.text = message;
    }

    // ─── Editor Visualisation ─────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (interactionCamera == null) return;

        Gizmos.color = (_currentTarget != null) ? Color.yellow : Color.cyan;
        Gizmos.DrawRay(interactionCamera.position,
                       interactionCamera.forward * interactionRange);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
/// <summary>
/// IInteractable — any object the player can interact with must implement this interface.
/// </summary>
public interface IInteractable
{
    /// <summary>Returns the verb/label shown in the interaction prompt, e.g. "Open Door"</summary>
    string GetInteractionPrompt();

    /// <summary>Called when the player presses E while looking at this object.</summary>
    void Interact();
}
