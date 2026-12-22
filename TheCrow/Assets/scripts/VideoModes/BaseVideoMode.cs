using UnityEngine;
using UnityEngine.InputSystem;
using System;

/// <summary>
/// Universal base for pinball video modes.
/// Only left and right flippers control the mode.
/// Start and end are driven by ModeStateCache (or explicit calls).
/// </summary>
public class BaseVideoMode : MonoBehaviour
{
    [Header("Events")]
    public string startEvent = "video_mode_start";
    public string endEvent = "video_mode_end";

    [Header("Mode Binding")]
    [Tooltip("MPF mode name that controls this video mode's active state")]
    public string boundModeName = "spittoon";

    [Header("State")]
    public bool isActive { get; private set; }

    // Standardized flipper state (true while held)
    public bool leftFlipperDown { get; private set; }
    public bool rightFlipperDown { get; private set; }

    // Optional local keyboard testing (new Input System)
    [Header("Debug Input")]
    public Key leftKey = Key.LeftArrow;
    public Key rightKey = Key.RightArrow;

    protected virtual void Start()
    {
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
    }

    protected virtual void Update()
    {
        // Self-activate / deactivate from the mode cache.
        // This removes the need for external code to find and call StartMode().
        if (!string.IsNullOrEmpty(boundModeName))
        {
            bool shouldBeActive = ModeStateCache.IsActive(boundModeName);
            if (shouldBeActive && !isActive)
                StartMode();
            else if (!shouldBeActive && isActive)
                EndMode();
        }

        if (!isActive) return;

        // Flippers from the live switch cache
        bool left  = SwitchStateCache.LeftFlipper;
        bool right = SwitchStateCache.RightFlipper;

        // Keyboard fallback via the new Input System (old Input.GetKey is usually disabled)
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb[leftKey].isPressed)  left  = true;
            if (kb[rightKey].isPressed) right = true;
        }

        leftFlipperDown  = left;
        rightFlipperDown = right;
    }

    // Call these from your BCP message handler
    public void OnBcpTrigger(string eventName)
    {
        if (eventName == startEvent)
            StartMode();
        else if (eventName == endEvent)
            EndMode();
    }

    // Flipper button commands (call from BCP switch events or input system)
    public void LeftFlipperDown()  { if (isActive) leftFlipperDown = true; }
    public void LeftFlipperUp()    { leftFlipperDown = false; }
    public void RightFlipperDown() { if (isActive) rightFlipperDown = true; }
    public void RightFlipperUp()   { rightFlipperDown = false; }

    public void StartMode()
    {
        if (isActive) return;
        isActive = true;
        leftFlipperDown = false;
        rightFlipperDown = false;
        OnModeStarted();
        Debug.Log($"[VideoMode] Started (bound to '{boundModeName}')");
    }

    public void EndMode()
    {
        if (!isActive) return;
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
        OnModeEnded();
        Debug.Log($"[VideoMode] Ended (bound to '{boundModeName}')");

        // Optionally notify MPF
        if (BcpServer.Instance != null && BcpServer.Instance.ClientConnected)
        {
            var msg = new BcpMessage("trigger", "name", endEvent);
            BcpServer.Instance.Send(msg);
        }
    }

    // Override these in your specific modes
    protected virtual void OnModeStarted() { }
    protected virtual void OnModeEnded() { }
}
