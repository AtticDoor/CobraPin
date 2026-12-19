using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KeyboardSwitchTrigger : MonoBehaviour
{
    // switch name, or null for events; bool = isToggle
    private readonly Dictionary<KeyCode, (string switchName, string eventName, bool toggle)> _map = new()
    {
        { KeyCode.Z, ("s_flipper_left", null, false) },
        { KeyCode.X, ("s_flipper_right", null, false) },
        { KeyCode.C, ("s_shooter_lane", null, false) },
        { KeyCode.G, ("s_pop_bottom", null, false) },
        { KeyCode.H, ("s_5bank_middle", null, false) },
        { KeyCode.I, ("s_lr_standup", null, false) },
        { KeyCode.W, ("s_right_slingshot", null, false) },
        { KeyCode.E, ("s_shark_scoop", null, false) },
        { KeyCode.V, ("s_ball_launch_button", null, false) },
        { KeyCode.S, ("s_start_btn", null, false) },
        { KeyCode.Q, ("s_right_inlane", null, false) },
        { KeyCode.Alpha1, ("s_trough1", null, true) },
        { KeyCode.Alpha2, ("s_trough2", null, true) },
        { KeyCode.Alpha3, ("s_trough3", null, true) },
        { KeyCode.Alpha4, ("s_trough4", null, true) },
        { KeyCode.Alpha5, ("s_trough5", null, true) },
        { KeyCode.P, ("s_plunger", null, true) },
        { KeyCode.N, (null, "base_start", false) },
        { KeyCode.M, (null, "base_stop", false) },
        { KeyCode.L, (null, "mode_attract_started", false) },
    };

    private readonly Dictionary<string, bool> _toggleState = new();
    private const float PulseTime = 0.12f;

    private void Update()
    {
        if (BcpServer.Instance == null) return;

        foreach (var kv in _map)
        {
            if (!Input.GetKeyDown(kv.Key)) continue;

            var (sw, ev, toggle) = kv.Value;

            if (ev != null)
            {
                BcpServer.Instance.Send(BcpMessage.TriggerMessage(ev));
                continue;
            }

            if (toggle)
            {
                bool next = !_toggleState.GetValueOrDefault(sw);
                _toggleState[sw] = next;
                BcpServer.Instance.Send(BcpMessage.SwitchMessage(sw, next ? 1 : 0));
            }
            else
            {
                BcpServer.Instance.Send(BcpMessage.SwitchMessage(sw, 1));
                StartCoroutine(Release(sw));
            }
        }
if (Input.GetKeyDown(KeyCode.F1))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_flipper_left"));
if (Input.GetKeyDown(KeyCode.F2))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_flipper_right"));
if (Input.GetKeyDown(KeyCode.F3))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_flipper_upper_right"));
if (Input.GetKeyDown(KeyCode.F4))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_trough_upkicker"));
if (Input.GetKeyDown(KeyCode.F5))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_3bank_reset"));
if (Input.GetKeyDown(KeyCode.F6))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_gate_left_pulse"));
if (Input.GetKeyDown(KeyCode.F7))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_gate_right_pulse"));
if (Input.GetKeyDown(KeyCode.F8))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_vuk_left"));
if (Input.GetKeyDown(KeyCode.F9))  BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_auto_launch"));
if (Input.GetKeyDown(KeyCode.F10)) BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_slingshot_right"));
if (Input.GetKeyDown(KeyCode.F11)) BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_slingshot_left"));
if (Input.GetKeyDown(KeyCode.F12))
{
    BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_pop_bottom"));
    BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_pop_left"));
    BcpServer.Instance.Send(BcpMessage.TriggerMessage("test_pop_right"));
}
    }

    private IEnumerator Release(string sw)
    {
        yield return new WaitForSeconds(PulseTime);
        BcpServer.Instance.Send(BcpMessage.SwitchMessage(sw, 0));
    }
}