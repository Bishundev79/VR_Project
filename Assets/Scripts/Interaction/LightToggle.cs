using UnityEngine;

/// <summary>
/// LightToggle — toggles a Light component on and off via player interaction.
/// Implements IInteractable so the InteractionSystem can trigger it.
///
/// SETUP:
///   1. Attach to the GameObject that represents the light switch or lamp.
///   2. Assign 'controlledLight' to the Point/Spot Light in the scene.
///      (Can be the same object or a separate Light GameObject.)
///   3. Optionally assign 'emissiveMaterial' to animate the lamp shade's glow.
///   4. Set the object's Layer to "Interactable".
///   5. Add a BoxCollider to this object and set it to the "Interactable" layer.
///
/// HOW EMISSION TOGGLE WORKS:
///   Unity materials have an _EmissionColor property. When the light is on,
///   emission is set to the emissive colour at full intensity. When off,
///   emission is set to black (no glow). This requires the material to have
///   the "Enable Emission" checkbox ticked in the Material inspector.
/// </summary>
public class LightToggle : MonoBehaviour, IInteractable
{
    [Header("References")]
    [Tooltip("The Light component to toggle on/off")]
    public Light controlledLight;

    [Tooltip("Optional: material with emission for the lamp shade / bulb")]
    public Renderer emissiveRenderer;

    [Tooltip("The emission colour when the light is ON")]
    public Color emissionColorOn  = new Color(1f, 0.95f, 0.8f) * 2f;

    [Header("State")]
    [Tooltip("Whether the light starts in the ON state")]
    public bool startLightOn = true;

    [Header("Audio (Optional)")]
    public AudioClip switchClickSound;

    // ─── Private State ────────────────────────────────────────────────────────
    private bool        _isOn;
    private AudioSource _audio;
    private Material    _emissiveMat;   // Instance copy to avoid shared material mutation

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        _isOn = startLightOn;
        ApplyLightState();

        // Cache instanced material reference
        if (emissiveRenderer != null)
            _emissiveMat = emissiveRenderer.material;

        _audio = GetComponent<AudioSource>();
        if (_audio == null && switchClickSound != null)
            _audio = gameObject.AddComponent<AudioSource>();
    }

    // ─── IInteractable ────────────────────────────────────────────────────────
    public string GetInteractionPrompt()
    {
        return _isOn ? "Turn Off Light" : "Turn On Light";
    }

    public void Interact()
    {
        _isOn = !_isOn;
        ApplyLightState();
        PlayClickSound();
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void ApplyLightState()
    {
        // Toggle the Unity Light component
        if (controlledLight != null)
            controlledLight.enabled = _isOn;

        // Toggle material emission
        if (_emissiveMat != null)
        {
            if (_isOn)
            {
                _emissiveMat.SetColor("_EmissionColor", emissionColorOn);
                DynamicGI.SetEmissive(emissiveRenderer, emissionColorOn);
            }
            else
            {
                _emissiveMat.SetColor("_EmissionColor", Color.black);
                DynamicGI.SetEmissive(emissiveRenderer, Color.black);
            }
        }
    }

    private void PlayClickSound()
    {
        if (_audio != null && switchClickSound != null)
            _audio.PlayOneShot(switchClickSound);
    }

    // ─── Public API ───────────────────────────────────────────────────────────
    public bool IsOn => _isOn;

    /// <summary>Force-set the light state from external code (e.g. day/night cycle).</summary>
    public void SetLightState(bool state)
    {
        _isOn = state;
        ApplyLightState();
    }
}
