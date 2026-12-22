using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sends switch and trigger messages from the keyboard.
/// Prefers BcpBridge (the active listener on port 5050); falls back to BcpServer if present.
/// Also writes directly to SwitchStateCache so local testing works without waiting for an MPF echo.
/// </summary>
public class KeyboardSwitchTrigger : MonoBehaviour
{
    // switch name, or null for events; bool = isToggle
    private readonly Dictionary<Key, (string switchName, string eventName, bool toggle)> _map = new()
    {
        { Key.Z, ("s_flipper_left", null, true) },
        { Key.X, ("s_flipper_right", null, false) },
        { Key.C, ("s_shooter_lane", null, false) },
        { Key.G, ("s_pop_bottom", null, false) },
        { Key.H, ("s_5bank_middle", null, false) },
        { Key.I, ("s_lr_standup", null, false) },
        { Key.W, ("s_right_slingshot", null, false) },
        { Key.E, ("s_shark_scoop", null, false) },
        { Key.V, ("s_ball_launch_button", null, false) },
        { Key.B, ("s_vuk_left", null, true) },
        { Key.S, ("s_start_btn", null, false) },
        { Key.Q, ("s_right_inlane", null, false) },
        { Key.Digit1, ("s_trough1", null, true) },
        { Key.Digit2, ("s_trough2", null, true) },
        { Key.Digit3, ("s_trough3", null, true) },
        { Key.Digit4, ("s_trough4", null, true) },
        { Key.Digit5, ("s_trough5", null, true) },
        { Key.P, ("s_plunger", null, true) },
        { Key.N, (null, "base_start", false) },
        { Key.M, (null, "base_stop", false) },
        { Key.L, (null, "mode_attract_started", false) },
    };

    private readonly Dictionary<string, bool> _toggleState = new();
    private const float PulseTime = 0.12f;

    private BcpBridge _bridge;

    private void Awake()
    {
        _bridge = FindObjectOfType<BcpBridge>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        foreach (var kv in _map)
        {
            if (!keyboard[kv.Key].wasPressedThisFrame) continue;

            var (sw, ev, toggle) = kv.Value;

            if (ev != null)
            {
                SendTrigger(ev);
                continue;
            }

            if (toggle)
            {
                bool next = !_toggleState.GetValueOrDefault(sw);
                _toggleState[sw] = next;
                SendSwitch(sw, next ? 1 : 0);
            }
            else
            {
                SendSwitch(sw, 1);
                StartCoroutine(Release(sw));
            }
        }

        if (keyboard.f1Key.wasPressedThisFrame)  SendTrigger("test_flipper_left");
        if (keyboard.f2Key.wasPressedThisFrame)  SendTrigger("test_flipper_right");
        if (keyboard.f3Key.wasPressedThisFrame)  SendTrigger("test_flipper_upper_right");
        if (keyboard.f4Key.wasPressedThisFrame)  SendTrigger("test_trough_upkicker");
        if (keyboard.f5Key.wasPressedThisFrame)  SendTrigger("test_3bank_reset");
        if (keyboard.f6Key.wasPressedThisFrame)  SendTrigger("test_gate_left_pulse");
        if (keyboard.f7Key.wasPressedThisFrame)  SendTrigger("test_gate_right_pulse");
        if (keyboard.f8Key.wasPressedThisFrame)  SendTrigger("test_vuk_left");
        if (keyboard.f9Key.wasPressedThisFrame)  SendTrigger("test_auto_launch");
        if (keyboard.f10Key.wasPressedThisFrame) SendTrigger("test_slingshot_right");
        if (keyboard.f11Key.wasPressedThisFrame) SendTrigger("test_slingshot_left");
        if (keyboard.f12Key.wasPressedThisFrame)
        {
            SendTrigger("test_pop_bottom");
            SendTrigger("test_pop_left");
            SendTrigger("test_pop_right");
        }
    }

    private void SendSwitch(string switchName, int state)
    {
        // Update the local cache immediately so video modes respond without waiting for MPF echo
        SwitchStateCache.Set(switchName, state == 1);

        string msg = $"switch?name={switchName}&state={state}";
        if (_bridge != null)
        {
            _bridge.Send(msg);
            return;
        }
        if (BcpServer.Instance != null && BcpServer.Instance.ClientConnected)
        {
            BcpServer.Instance.Send(BcpMessage.SwitchMessage(switchName, state));
        }
    }

    private void SendTrigger(string eventName)
    {
        string msg = $"trigger?name={eventName}";
        if (_bridge != null)
        {
            _bridge.Send(msg);
            return;
        }
        if (BcpServer.Instance != null && BcpServer.Instance.ClientConnected)
        {
            BcpServer.Instance.Send(BcpMessage.TriggerMessage(eventName));
        }
    }

    private IEnumerator Release(string sw)
    {
        yield return new WaitForSeconds(PulseTime);
        SendSwitch(sw, 0);
    }
}
