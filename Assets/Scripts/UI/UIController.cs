using UnityEngine;
using TMPro;

/// <summary>
/// UIController — manages all HUD elements:
///   • Crosshair (always visible)
///   • Interaction prompt (fed by InteractionSystem via InteractionSystem.promptText)
///   • Controls panel (toggle with H key)
///   • Room name display (called by RoomTrigger)
///
/// SETUP:
///   1. Attach to the HUDCanvas GameObject (Canvas component).
///   2. Assign all TextMeshProUGUI references in the Inspector.
///   3. For room labels, create invisible trigger colliders at room entrances and
///      attach a RoomTrigger component referencing this UIController.
/// </summary>
public class UIController : MonoBehaviour
{
    [Header("Controls Panel")]
    [Tooltip("The parent Panel containing the controls info")]
    public GameObject controlsPanel;

    [Tooltip("Toggle controls panel with this key")]
    public KeyCode toggleControlsKey = KeyCode.H;

    [Header("Room Name Display")]
    [Tooltip("TextMeshPro element that shows the current room name")]
    public TextMeshProUGUI roomNameText;

    [Tooltip("How long the room name stays on screen (seconds)")]
    public float roomNameDisplayDuration = 3.0f;

    [Header("Crosshair")]
    [Tooltip("Crosshair image or UI element")]
    public GameObject crosshair;

    // ─── Private State ────────────────────────────────────────────────────────
    private bool  _controlsPanelVisible = true;
    private float _roomNameTimer        = 0f;

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        // Ensure initial states
        if (controlsPanel != null) controlsPanel.SetActive(_controlsPanelVisible);
        if (roomNameText  != null) roomNameText.gameObject.SetActive(false);
        if (crosshair     != null) crosshair.SetActive(true);
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        HandleControlsPanelToggle();
        HandleRoomNameTimer();
    }

    /// <summary>Show/hide the controls info panel on key press.</summary>
    private void HandleControlsPanelToggle()
    {
        if (Input.GetKeyDown(toggleControlsKey))
        {
            _controlsPanelVisible = !_controlsPanelVisible;
            if (controlsPanel != null)
                controlsPanel.SetActive(_controlsPanelVisible);
        }
    }

    /// <summary>Count down the room name display timer and hide it when done.</summary>
    private void HandleRoomNameTimer()
    {
        if (_roomNameTimer > 0f)
        {
            _roomNameTimer -= Time.deltaTime;
            if (_roomNameTimer <= 0f)
                HideRoomName();
        }
    }

    // ─── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Called by RoomTrigger when the player enters a room.
    /// Displays the room name for a short duration.
    /// </summary>
    public void ShowRoomName(string roomName)
    {
        if (roomNameText == null) return;

        roomNameText.text = roomName;
        roomNameText.gameObject.SetActive(true);
        _roomNameTimer = roomNameDisplayDuration;
    }

    private void HideRoomName()
    {
        if (roomNameText != null)
            roomNameText.gameObject.SetActive(false);
    }

    /// <summary>Show or hide the crosshair based on cursor lock state.</summary>
    public void SetCrosshairVisible(bool visible)
    {
        if (crosshair != null) crosshair.SetActive(visible);
    }
}

// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// RoomTrigger — place an invisible trigger collider at each room entrance.
/// When the player enters, it notifies UIController to display the room name.
///
/// SETUP:
///   1. Create an empty GameObject at the room doorway.
///   2. Add a BoxCollider → enable "Is Trigger".
///   3. Scale the trigger to cover the doorway width and player height.
///   4. Attach this script and assign 'uiController' and 'roomName'.
/// </summary>
public class RoomTrigger : MonoBehaviour
{
    [Tooltip("Reference to the UIController on the HUDCanvas")]
    public UIController uiController;

    [Tooltip("The display name for this room, e.g. 'Living Room'")]
    public string roomName = "Room";

    private void OnTriggerEnter(Collider other)
    {
        // Only trigger on the Player
        if (!other.CompareTag("Player")) return;

        if (uiController != null)
            uiController.ShowRoomName(roomName);
    }
}
