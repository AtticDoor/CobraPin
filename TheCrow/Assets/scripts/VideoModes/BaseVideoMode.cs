using UnityEngine;
using UnityEngine.InputSystem;
using System;

/// <summary>
/// Base for pinball video modes.
/// The mode GameObject is the parent of all its assets.
/// Enabling/disabling the GameObject is the single on/off switch.
/// ModeStateCache drives that SetActive.
/// </summary>
public class BaseVideoMode : MonoBehaviour
{
    [Header("Mode Binding")]
    [Tooltip("MPF mode name that controls this video mode")]
    public string boundModeName = "spittoon";

    [Header("State")]
    public bool isActive { get; private set; }

    public bool leftFlipperDown { get; private set; }
    public bool rightFlipperDown { get; private set; }

    protected virtual void Start()
    {
        // Start disabled; ModeStateCache will turn us on when the mode begins
        if (!string.IsNullOrEmpty(boundModeName) && !ModeStateCache.IsActive(boundModeName))
            gameObject.SetActive(false);
    }

    protected virtual void OnEnable()
    {
        isActive = true;
        leftFlipperDown = false;
        rightFlipperDown = false;
        OnModeStarted();
        Debug.Log($"[VideoMode] Enabled '{boundModeName}'");
    }

    protected virtual void OnDisable()
    {
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
        OnModeEnded();
        Debug.Log($"[VideoMode] Disabled '{boundModeName}'");
    }

    protected virtual void Update()
    {
        // Drive the GameObject active state from the cache.
        // Children are automatically shown/hidden with it.
        if (!string.IsNullOrEmpty(boundModeName))
        {
            bool shouldBeActive = ModeStateCache.IsActive(boundModeName);
            if (shouldBeActive != gameObject.activeSelf)
            {
                gameObject.SetActive(shouldBeActive);
                return; // OnEnable/OnDisable will run
            }
        }

        if (!isActive) return;

        bool left  = SwitchStateCache.LeftFlipper;
        bool right = SwitchStateCache.RightFlipper;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed)  left  = true;
            if (kb.rightArrowKey.isPressed) right = true;
        }

        leftFlipperDown  = left;
        rightFlipperDown = right;
    }

    public void StartMode()
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    public void EndMode()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    protected virtual void OnModeStarted() { }
    protected virtual void OnModeEnded() { }
}
