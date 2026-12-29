using UnityEngine;
using UnityEngine.InputSystem;
using System;

/// <summary>
/// Base for pinball video modes.
/// The mode GameObject is the parent of all its assets.
/// Enabling/disabling the GameObject is the single on/off switch.
/// ModeStateCache drives that SetActive.
/// Unity owns the end of the mode and posts the stop event back to MPF.
/// </summary>
public class BaseVideoMode : MonoBehaviour
{
    [Header("Mode Binding")]
    [Tooltip("MPF mode name that controls this video mode")]
    public string boundModeName = "spittoon";

    [Header("Timer")]
    [Tooltip("Seconds before Unity ends the mode. 0 = infinite (no time-based end).")]
    public float modeDuration = 10f;

    [Header("State")]
    public bool isActive { get; private set; }

    public bool leftFlipperDown { get; private set; }
    public bool rightFlipperDown { get; private set; }

    protected float modeTimer;
    protected bool ending;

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
        ending = false;
        modeTimer = modeDuration;
        OnModeStarted();
        Debug.Log($"[VideoMode] Enabled '{boundModeName}' (duration={modeDuration})");
    }

    protected virtual void OnDisable()
    {
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
        ending = false;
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

        if (!isActive || ending) return;

        // Time-based end (0 = infinite)
        if (modeDuration > 0f)
        {
            modeTimer -= Time.deltaTime;
            if (modeTimer <= 0f)
            {
                EndModeFromUnity();
                return;
            }
        }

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

    /// <summary>
    /// Unity decides the mode is over and tells MPF to stop it.
    /// Default posts "{boundModeName}_mode_ended".
    /// Override to post a different event or add extra logic.
    /// </summary>
    public virtual void EndModeFromUnity()
    {
        if (ending) return;
        ending = true;

        string eventName = GetStopEventName();
        var bridge = FindObjectOfType<BcpBridge>();
        if (bridge != null && !string.IsNullOrEmpty(eventName))
        {
            bridge.Send($"trigger?name={eventName}");
            Debug.Log($"[VideoMode] Unity posted {eventName}");
        }
        else
        {
            Debug.LogWarning($"[VideoMode] No BcpBridge or event name; ending '{boundModeName}' locally only");
            EndMode();
        }
    }

    /// <summary>
    /// Event name Unity posts to end the MPF mode.
    /// Override if a mode uses a different stop event.
    /// </summary>
    protected virtual string GetStopEventName()
    {
        return string.IsNullOrEmpty(boundModeName) ? null : boundModeName + "_mode_ended";
    }

    protected virtual void OnModeStarted() { }
    protected virtual void OnModeEnded() { }
}
