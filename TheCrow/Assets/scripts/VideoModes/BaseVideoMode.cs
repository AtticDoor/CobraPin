using UnityEngine;
using System;

/// <summary>
/// Universal base for pinball video modes.
/// Only left and right flippers control the mode.
/// Start and end are driven by events (BCP or local).
/// </summary>
public class BaseVideoMode : MonoBehaviour
{
    [Header("Events")]
    public string startEvent = "video_mode_start";
    public string endEvent = "video_mode_end";

    [Header("State")]
    public bool isActive { get; private set; }

    // Standardized flipper state (true while held)
    public bool leftFlipperDown { get; private set; }
    public bool rightFlipperDown { get; private set; }

    // Optional local keyboard testing
    [Header("Debug Input (Editor)")]
    public KeyCode leftKey = KeyCode.LeftArrow;
    public KeyCode rightKey = KeyCode.RightArrow;

    protected virtual void Start()
    {
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
    }

    protected virtual void Update()
    {
        if (!isActive) return;
        leftFlipperDown  = SwitchStateCache.LeftFlipper  || Input.GetKey(leftKey);
        rightFlipperDown = SwitchStateCache.RightFlipper || Input.GetKey(rightKey);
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
    }

    public void EndMode()
    {
        if (!isActive) return;
        isActive = false;
        leftFlipperDown = false;
        rightFlipperDown = false;
        OnModeEnded();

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